"""Assemble MW5 dropships from external UE Viewer exports and their resolved blueprint component trees.

`~/Models/MW5Mercenaries/extract-dropships.py` writes `dropships.json`: each dropship's component tree (hull,
bay doors and landing gear with their attachment sockets and relative transforms), its door animations as
per-frame bone transforms, and the texture parameters of every material. This module evaluates a tree into
one GLB. Each door rig is split by bone into rigid nodes that keep the rig's hierarchy, so the manifest's door
tracks can drive them; identical door meshes are written once and shared. Paint is baked once per source
material into textures beside the GLB, in the vehicles' olive palette.
"""
import hashlib
import json
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageStat

from mech_asset_tools import Asset, Glb, NORMAL_MAP, NOT_NORMAL_MAP
from prepare_mw5_vehicle import (MACHINERY, METRES_PER_UNIT, OLIVE, SKIP_MESH, STEEL, UNREAL_TO_GAME, apply, bake, bone_matrices,
                                 det3, fit, gltf_point, identity, inverse, matrix_quaternion, mul, normal_map, quaternion_matrix,
                                 rigid, unreal_transform, write_import)

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "Assets/Models/Dropships"
SOURCE = Path.home() / "Models/MW5Mercenaries"
KEYS = 32  # samples kept per door track

LEOPARD = "/Game/Objects/Dropships/Leopard/Models/Materials/"
TRIM = (LEOPARD + "Textures/Leopard_EXT_Trim_dirt", LEOPARD + "Textures/Leopard_EXT_Trim_NRM")
# Materials whose maps live on their base material: (paint colour, detail map, normal map). The hull trim sheet is
# painted olive and shaded by its detail map; its two-tone pattern needs a second UV set and is left out.
SHADED = {
    "Leopard_EXT_Trim_MTI": (OLIVE, *TRIM),
    "HeatshiledTiles_MTI": (MACHINERY, LEOPARD + "BaseMaterials/HeatshieldTiles/Leopard_HeatshieldTiles_CLR",
                            LEOPARD + "BaseMaterials/HeatshieldTiles/Leopard_HeatshieldTiles_NRM"),
    "FabricInsulation_MTI": (MACHINERY, LEOPARD + "BaseMaterials/FabricInsulation/Leopard_FabricInsulation_CLR",
                             LEOPARD + "BaseMaterials/FabricInsulation/Leopard_FabricInsulation_NRM"),
    "Leopard_InteriorWall_MTI": (STEEL, None, LEOPARD + "Textures/Leopard_TileSquare_NRM"),
}
# Materials that bake to the same textures as another.
SAME_AS = {"Leopard_SideDoor_Trim_MTI": "Leopard_EXT_Trim_MTI", "FabricInsulation_SideDoor_MTI": "FabricInsulation_MTI"}
INTERIOR = "OpaqueBlend_Interior_MTI"  # bay and door machinery: steel shaded by its detail map
GLASS = {"Glass_Dirty_MTI", "Glass_Transparent01_Blue_Leopard_MTI"}
INVISIBLE = {"Leopard_EXT_Decals_MTL", "Leopard_EXT_FactionLogo_MTI"}  # alpha-blended decal cards
FLAT = {"Emissive_Cyan_MTI": ("#3fb8c4", 0, .5)}
NAMES = {"ChildActor11": "LandingGear", "Leopard_RearDoor_STM": "RearDoor", "Leopard_ProxyInterior_STM": "ProxyInterior"}


class Source:
    """dropships.json and the exported meshes and textures, recording every file read."""

    def __init__(self, root=SOURCE):
        self.root = Path(root).expanduser()
        data = json.loads((self.root / "dropships.json").read_text())
        self.dropships = {d["dropship"]: d for d in data["dropships"]}
        self.materials = data["materials"]
        self.assets = {}
        self.inputs = set()

    def file(self, package, suffix):
        path = self.root / "Game" / (package.split(".")[0][len("/Game/"):] + suffix)
        self.inputs.add(path)
        return path

    def asset(self, package):
        if package not in self.assets:
            self.assets[package] = Asset(self.file(package, ".gltf"))
        asset = self.assets[package]
        self.inputs.add(asset.path)
        self.inputs.update(asset.path.parent / b["uri"] for b in asset.g["buffers"])
        return asset


# ---- Assembly ----------------------------------------------------------------------------------------------

def assemble(source, tree):
    """Nodes (name, parent, Unreal world frame) and mesh pieces of a dropship.

    A child actor's root takes its component's world transform times its own template transform; other
    components compose parent world, attachment socket (a static mesh socket or a skeletal mesh bone) and
    relative transform. Child actors become pivot nodes; a door rig hangs its bones under its pivot."""
    nodes, pieces = [], []

    def actor(tree, world, pivot):
        components = {c["name"]: c for c in tree["components"]}
        worlds = {}

        def resolve(name):
            if name not in worlds:
                c = components[name]
                relative = unreal_transform(c["location"], c["rotation"], c["scale"])
                if c["parent"] not in components:
                    worlds[name] = mul(world, relative)
                else:
                    base = resolve(c["parent"])
                    socket = (components[c["parent"]].get("sockets") or {}).get(c.get("socket"))
                    if socket:
                        base = mul(base, unreal_transform(socket["location"], socket["rotation"], socket["scale"]))
                    worlds[name] = mul(base, relative)
            return worlds[name]

        for c in tree["components"]:
            frame = resolve(c["name"])
            name = NAMES.get(c["name"], c["name"])
            if c["mesh"] and not c["hidden"] and not SKIP_MESH.search(c["mesh"]):
                skeletal = c["class"].endswith("SkeletalMeshComponent")
                if not skeletal:
                    name = f"{pivot}_{name}" if pivot else name
                    nodes.append((name, pivot, frame))
                pieces.append({"node": pivot if skeletal else name, "frame": frame, "mesh": c["mesh"], "skeletal": skeletal})
            if c.get("child_actor"):
                nodes.append((name, pivot, frame))
                actor(c["child_actor"], frame, name)

    actor(tree, identity(), None)
    return nodes, pieces


def bone_parents(asset):
    """Parent bone name of every bone node in a glTF skeleton (None for the mesh's own root node)."""
    return {n.get("name"): asset.g["nodes"][asset.parents[i]].get("name") if i in asset.parents else None
            for i, n in enumerate(asset.g["nodes"])}


def animated_bones(asset, animation, frame):
    """Component-space matrices of every bone at one frame of a door animation (bind pose for unanimated bones)."""
    bind = bone_matrices(asset)
    parents = bone_parents(asset)
    out = {}

    def world(bone):
        if bone not in out:
            track = animation["bones"].get(bone)
            if track is None:
                out[bone] = bind[bone]
            else:
                x, y, z, qx, qy, qz, qw = track[frame]
                local = quaternion_matrix((qx, qy, qz, qw), (x, y, z))
                parent = parents[bone]
                out[bone] = mul(world(parent), local) if parent else local
        return out[bone]
    for bone in bind:
        world(bone)
    return out


# ---- Materials ---------------------------------------------------------------------------------------------

def shade(detail):
    """A source detail map as paint shading that keeps its grime and panel lines without darkening the paint overall."""
    detail = fit(detail.convert("L"))
    mean = ImageStat.Stat(detail).mean[0] or 1
    shading = detail.point(lambda v: int(255 * min(1, .6 + .4 * v / mean)))
    return Image.merge("RGB", (shading, shading, shading))


def bake_dropship(source, name):
    """(paint, normal or None) images for a dropship material, or None for a flat one."""
    m = source.materials.get(name, {"textures": {}, "parents": []})
    t = {k: v for k, v in m["textures"].items() if isinstance(v, str) and v.startswith("/Game/")}
    image = lambda path: Image.open(source.file(path, ".png"))  # noqa: E731
    if name in SHADED:
        colour, detail, normal = SHADED[name]
        shading = shade(image(detail)) if detail else None
        size = shading.size if shading else (256, 256)
        albedo = Image.new("RGB", size, colour)
        if shading:
            albedo = ImageChops.multiply(albedo, shading)
        return albedo, normal_map(fit(image(normal))) if normal else None
    if "1_CLR" in t and any(p.endswith(INTERIOR) for p in m.get("parents", [])):
        shading = shade(image(t["1_CLR"]))
        albedo = ImageChops.multiply(Image.new("RGB", shading.size, STEEL), shading)
        return albedo, normal_map(fit(image(t["1_NRM"]))) if "1_NRM" in t else None
    return bake(source, name)  # vehicle paint and wear masks


class Materials:
    """Baked textures beside the GLBs and the GLB material entries that reference them."""

    def __init__(self, source, output=OUTPUT):
        self.source, self.output = source, output
        self.baked, self.inputs = {}, {}

    def files(self, name):
        if name not in self.baked:
            before, self.source.inputs = self.source.inputs, set()
            result = bake_dropship(self.source, name)
            self.inputs[name], self.source.inputs = self.source.inputs, before
            files = None
            if result:
                files = []
                for suffix, image, flag in (("Paint", result[0], NOT_NORMAL_MAP), ("Normal", result[1], NORMAL_MAP)):
                    if image is None:
                        continue
                    path = self.output / "Textures" / f"{name}_{suffix}.png"
                    path.parent.mkdir(parents=True, exist_ok=True)
                    image.save(path, optimize=True)
                    write_import(path, flag)
                    files.append((suffix, path))
            self.baked[name] = files
        return self.baked[name]

    def add(self, glb, name, cache):
        """Index of the GLB material for source material `name` (None: skip the primitive)."""
        if name in INVISIBLE:
            return None
        name = SAME_AS.get(name, name)
        if name in cache:
            return cache[name]
        entry = {"name": "Dropship_" + name}
        if name in GLASS:
            entry["pbrMetallicRoughness"] = {"baseColorFactor": [.93, .58, .12, 1], "metallicFactor": .35, "roughnessFactor": .25}
        else:
            files = None if name in FLAT else self.files(name)
            self.source.inputs.update(self.inputs.get(name, ()))
            if files:
                entry["pbrMetallicRoughness"] = {"metallicFactor": .28, "roughnessFactor": .78}
                for suffix, path in files:
                    index = len(glb.g["images"])
                    glb.g["images"].append({"uri": "Textures/" + path.name})
                    glb.g["textures"].append({"source": index, "sampler": 0})
                    if suffix == "Paint":
                        entry["pbrMetallicRoughness"]["baseColorTexture"] = {"index": index}
                    else:
                        entry["normalTexture"] = {"index": index, "scale": .7}
            else:
                colour, metal, rough = FLAT.get(name, (MACHINERY, .3, .7))
                rgb = [int(colour[i:i + 2], 16) / 255 for i in (1, 3, 5)]
                entry["pbrMetallicRoughness"] = {"baseColorFactor": [c ** 2.2 for c in rgb] + [1], "metallicFactor": metal, "roughnessFactor": rough}
        glb.g["materials"].append(entry)
        cache[name] = len(glb.g["materials"]) - 1
        return cache[name]


# ---- Output ------------------------------------------------------------------------------------------------

def prepare(source, materials, entry, metres_per_source_metre, output=OUTPUT):
    """Write `<output>/<Id>.glb` and its manifest for one dropship; return the manifest."""
    dropship = source.dropships[entry["blueprint"]]
    source.inputs = {source.root / "dropships.json"}
    nodes, pieces = assemble(source, dropship["assembly"])
    scale = metres_per_source_metre / 100 / METRES_PER_UNIT  # Unreal centimetres -> authored units

    def game_point(p):
        return (p[1] * scale, p[2] * scale, -p[0] * scale)

    def game_direction(p):
        n = math.sqrt(p[0] ** 2 + p[1] ** 2 + p[2] ** 2) or 1
        return (p[1] / n, p[2] / n, -p[0] / n)

    def game_rotation(frame):
        return matrix_quaternion(mul(mul(UNREAL_TO_GAME, frame), [[0, 0, -1, 0], [1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 0, 1]]))

    def local(parent_frame, frame):
        m = frame if parent_frame is None else mul(inverse(parent_frame), frame)
        return list(game_point([m[0][3], m[1][3], m[2][3]])), [round(v, 7) for v in game_rotation(m)]

    parents, frames, geometry, rigs = {}, {}, [], []
    for name, parent, frame in nodes:
        assert name not in frames, "duplicate node " + name
        parents[name], frames[name] = parent, rigid(frame)
    for piece in pieces:
        asset = source.asset(piece["mesh"])
        if not piece["skeletal"]:
            geometry.append((piece["node"], piece["frame"], asset, None, list(asset.primitives())))
            continue
        # A door rig: each triangle goes to its dominant bone; bones with geometry, and their ancestors, become nodes.
        bones, bone_parent = bone_matrices(asset), bone_parents(asset)
        skin = asset.g["skins"][0]["joints"]
        groups = {}
        for primitive, attributes, indices in asset.primitives():
            joints, weights = attributes["JOINTS_0"], attributes["WEIGHTS_0"]
            for start in range(0, len(indices), 3):
                triangle = indices[start:start + 3]
                votes = {}
                for i in triangle:
                    bone = asset.g["nodes"][skin[joints[i][max(range(4), key=lambda k: weights[i][k])]]]["name"]
                    votes[bone] = votes.get(bone, 0) + 1
                group = groups.setdefault(max(votes, key=votes.get), {})
                group.setdefault(id(primitive), (primitive, attributes, []))[2].extend(triangle)
        kept = set()
        for bone in groups:
            while bone and bone_parent.get(bone) is not None:
                kept.add(bone)
                bone = bone_parent[bone]
        order = [n.get("name") for n in asset.g["nodes"] if n.get("name") in kept]
        rig = {"pivot": piece["node"], "mesh": piece["mesh"].split(".")[0], "bones": {}}
        for bone in order:
            name = f"{piece['node']}_{bone}"
            up = bone_parent[bone]
            parents[name] = f"{piece['node']}_{up}" if up in kept else piece["node"]
            frames[name] = rigid(mul(piece["frame"], bones[bone]))
            rig["bones"][bone] = name
            if bone in groups:
                geometry.append((name, piece["frame"], asset, bone, list(groups[bone].values())))
        rigs.append((rig, piece, asset))

    glb = Glb(f"Dropship {entry['name']} preparation")
    material_cache, shared = {}, {}
    emitted, extent, counts = [], [[math.inf, -math.inf] for _ in range(3)], {}
    for name, mesh_world, asset, bone, primitives in geometry:
        local_matrix = mul(inverse(frames[name]), mesh_world)
        key = (str(asset.path), bone, tuple(round(v, 3) for row in local_matrix[:3] for v in row))
        out = shared.get(key)
        if out is None:
            mirrored = det3(local_matrix) < 0
            normal_matrix = inverse(local_matrix)
            out = []
            for primitive, attributes, indices in primitives:
                material_name = asset.g["materials"][primitive["material"]]["name"] if "material" in primitive else ""
                material = materials.add(glb, material_name, material_cache)
                if material is None:
                    continue
                used = sorted(set(indices))
                remap = {old: new for new, old in enumerate(used)}
                points = [apply(local_matrix, gltf_point(attributes["POSITION"][i])) for i in used]
                normals = []
                for i in used:
                    n = gltf_point(attributes["NORMAL"][i])
                    normals.append(game_direction(tuple(sum(normal_matrix[k][j] * n[k] for k in range(3)) for j in range(3))))
                triangles = [tuple(remap[i] for i in indices[s:s + 3]) for s in range(0, len(indices), 3)]
                if mirrored:
                    triangles = [(a, c, b) for a, b, c in triangles]
                out.append((points, normals, [attributes["TEXCOORD_0"][i] for i in used], triangles, material))
            shared[key] = out
        for points, *_ in out:
            for p in points:
                g = game_point(apply(frames[name], p))
                for k in range(3):
                    extent[k] = [min(extent[k][0], g[k]), max(extent[k][1], g[k])]
        if out:
            emitted.append((name, key, out))
            counts[name] = sum(len(p[3]) for p in out)
    lowest = extent[1][0]

    index = {}
    for name, parent in parents.items():
        translation, rotation = local(frames.get(parent), frames[name])
        if parent is None:
            translation[1] -= lowest  # the lowest vertex of the assembly rests on the ground
        index[name] = glb.node(name, index.get(parent), translation=translation, rotation=rotation)
    meshes = {}
    for name, key, primitives in emitted:
        if key not in meshes:
            gltf_primitives = []
            for points, normals, uv, triangles, material in primitives:
                gltf_primitives.append({"attributes": {"POSITION": glb.accessor([game_point(p) for p in points], "VEC3"),
                                                       "NORMAL": glb.accessor(normals, "VEC3"), "TEXCOORD_0": glb.accessor(uv, "VEC2")},
                                        "indices": glb.accessor([(i,) for t in triangles for i in t], "SCALAR", True), "material": material})
            glb.g["meshes"].append({"name": name, "primitives": gltf_primitives})
            meshes[key] = len(glb.g["meshes"]) - 1
        glb.g["nodes"][index[name]]["mesh"] = meshes[key]

    # Door tracks: each rig bone's local transform through its animation, sampled evenly. Instances of one rig share them.
    animations = {}
    for rig, piece, asset in rigs:
        for label, animation in dropship["animations"].get(rig["mesh"], {}).items():
            first = animated_bones(asset, animation, 0)
            bind = bone_matrices(asset)
            assert all(max(abs(first[b][r][c] - bind[b][r][c]) for r in range(3) for c in range(4)) < .5 for b in rig["bones"]), \
                f"{label} does not start at {rig['mesh']}'s bind pose"
            group = animations.setdefault(label, {}).setdefault(Path(rig["mesh"]).name, {
                "source": Path(animation["source"]).name, "seconds": animation["seconds"], "pivots": [], "bones": {}})
            group["pivots"].append(rig["pivot"])
            if group["bones"]:
                continue
            samples = [round(i * (animation["frames"] - 1) / (KEYS - 1)) for i in range(KEYS)]
            tracks = {bone: [] for bone in rig["bones"]}
            for f in samples:
                pose = animated_bones(asset, animation, f)
                world = {bone: rigid(mul(piece["frame"], pose[bone])) for bone in rig["bones"]}
                for bone, name in rig["bones"].items():
                    up = parents[name]
                    parent_frame = world[up[len(rig["pivot"]) + 1:]] if up != rig["pivot"] else frames[rig["pivot"]]
                    translation, rotation = local(parent_frame, world[bone])
                    tracks[bone].append([round(v, 5) for v in translation] + [round(v, 6) for v in rotation])
            group["bones"] = {bone: keys for bone, keys in tracks.items()
                              if any(max(abs(a - b) for a, b in zip(key, keys[0])) > 1e-4 for key in keys)}

    output_file = output / f"{entry['id']}.glb"
    glb.save(output_file)
    size = [(extent[k][1] - extent[k][0]) * METRES_PER_UNIT for k in range(3)]
    manifest = {
        "id": entry["id"], "name": entry["name"], "blueprint": dropship["blueprint"],
        "metres_per_source_metre": metres_per_source_metre, "scale": scale,
        "size_metres": {"width": round(size[0], 2), "height": round(size[1], 2), "length": round(size[2], 2)},
        "runtime_triangles": sum(counts.values()), "unique_triangles": sum(sum(len(p[3]) for p in out) for _, _, out in
                                                                              {key: (None, key, out) for _, key, out in emitted}.values()),
        "parts": counts,
        "animations": animations,
        "source_files": {str(p.relative_to(source.root)): hashlib.sha256(p.read_bytes()).hexdigest()
                         for p in sorted(source.inputs) if p.is_file()},
        "materials": "Vehicle olive palette: hull trim and heat shield shaded by their detail maps, bay machinery steel; "
                     "source normal maps; decal cards dropped; textures in Textures/.",
        "tool": "scripts/prepare-dropship.py + scripts/prepare_mw5_dropship.py; Python + Pillow",
    }
    output_file.with_suffix(".json").write_text(json.dumps(manifest, indent=1) + "\n")
    return manifest
