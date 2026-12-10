"""Assemble MW5 combat vehicles from external UE Viewer exports and their resolved blueprint component trees.

`~/Models/MW5Mercenaries/extract-vehicles.py` writes `vehicles.json`: every vehicle's component tree (hull,
turrets, weapons, attachment sockets and relative transforms) and the texture parameters of every material.
This module evaluates those trees into one GLB per vehicle. Each GLB mirrors the source hierarchy, so
turret yaw, gun pitch, rotors, wheels and firing markers keep their pivots. Paint is baked once per source
material into shared textures beside the GLBs.
"""
import hashlib
import json
import math
from pathlib import Path
import re

from PIL import Image, ImageChops, ImageOps, ImageStat

from mech_asset_tools import Asset, Glb, TEXTURE_IMPORT, NORMAL_MAP, NOT_NORMAL_MAP

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "Assets/Models/Vehicles"
SOURCE = Path.home() / "Models/MW5Mercenaries"
METRES_PER_UNIT = 3.5  # MechModel.MetresPerModelUnit
SKIP_MESH = re.compile(r"Damaged|_DM\d|Debris|Physics|Lights|Placeholder|/Engine/", re.I)
TEXTURE_SIZE = 1024  # baked maps; the game loads no more (TEXTURE_IMPORT size limit)

# The mech palette (mech_asset_tools.paint): unpainted machinery, then the R, G and B paint regions.
MACHINERY, OLIVE, LIGHT_OLIVE, STEEL, WEAR = "#303935", "#777749", "#909063", "#56605a", "#b1a477"
FLAT = {  # source materials without paint maps
    "Weapons_Generic_MTI": ("#3b423e", .45, .55), "Manticore_PPC_Solid_MTI": ("#3b423e", .45, .55),
    "Missile10_Solid_MTI": ("#4a5249", .3, .65), "Missile6_Solid_MTI": ("#4a5249", .3, .65),
    "ArrowIV_Missile_MTI": ("#4a5249", .3, .65), "Steel_Rolled_MTI": ("#5b625f", .55, .5),
    "Leopard_EXT_Trim_MTI": ("#5b625f", .55, .5), "Rubber_MTL": ("#1d1f1e", 0, .9),
}
GLASS = {"WarriorGlass_Opaque_Black_MTI"}
INVISIBLE = {"NoDraw_MTL"}


# ---- 4x4 affine matrices (column vectors, row-major lists) -------------------------------------------------

def identity():
    return [[1.0 if i == j else 0.0 for j in range(4)] for i in range(4)]


def mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def apply(m, p, w=1.0):
    return tuple(m[i][0] * p[0] + m[i][1] * p[1] + m[i][2] * p[2] + m[i][3] * w for i in range(3))


def det3(m):
    return (m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1]) - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
            + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0]))


def inverse(m):
    """Inverse of an affine matrix."""
    a = [row[:3] for row in m[:3]]
    d = det3(m)
    cof = [[(a[(j + 1) % 3][(i + 1) % 3] * a[(j + 2) % 3][(i + 2) % 3] - a[(j + 1) % 3][(i + 2) % 3] * a[(j + 2) % 3][(i + 1) % 3]) / d
            for j in range(3)] for i in range(3)]
    t = [-sum(cof[i][k] * m[k][3] for k in range(3)) for i in range(3)]
    return [cof[0] + [t[0]], cof[1] + [t[1]], cof[2] + [t[2]], [0, 0, 0, 1]]


def unreal_transform(location, rotation, scale):
    """FTransform(FRotator(pitch, yaw, roll), location, scale) as T * R * S."""
    p, y, r = (math.radians(v) for v in rotation)
    sp, cp, sy, cy, sr, cr = math.sin(p), math.cos(p), math.sin(y), math.cos(y), math.sin(r), math.cos(r)
    axes = [(cp * cy, cp * sy, sp), (sr * sp * cy - cr * sy, sr * sp * sy + cr * cy, -sr * cp),
            (-(cr * sp * cy + sr * sy), cy * sr - cr * sp * sy, cr * cp)]
    m = identity()
    for column, axis in enumerate(axes):
        for row in range(3):
            m[row][column] = axis[row] * scale[column]
        m[column][3] = location[column]
    return m


def quaternion_matrix(q, t=(0, 0, 0)):
    x, y, z, w = q
    n = math.sqrt(x * x + y * y + z * z + w * w) or 1
    x, y, z, w = x / n, y / n, z / n, w / n
    return [[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), t[0]],
            [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), t[1]],
            [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y), t[2]], [0, 0, 0, 1]]


def matrix_quaternion(m):
    trace = m[0][0] + m[1][1] + m[2][2]
    if trace > 0:
        s = math.sqrt(trace + 1) * 2
        return [(m[2][1] - m[1][2]) / s, (m[0][2] - m[2][0]) / s, (m[1][0] - m[0][1]) / s, s / 4]
    i = max(range(3), key=lambda k: m[k][k])
    j, k = (i + 1) % 3, (i + 2) % 3
    s = math.sqrt(1 + m[i][i] - m[j][j] - m[k][k]) * 2
    q = [0.0] * 4
    q[i] = s / 4
    q[j] = (m[j][i] + m[i][j]) / s
    q[k] = (m[k][i] + m[i][k]) / s
    q[3] = (m[k][j] - m[j][k]) / s
    return q


def rigid(m):
    """The rotation and translation of an affine matrix (its scale, shear and mirroring removed)."""
    columns = [[m[r][c] for r in range(3)] for c in range(3)]
    out = []
    for c in columns:
        for o in out:
            dot = sum(a * b for a, b in zip(c, o))
            c = [a - dot * b for a, b in zip(c, o)]
        length = math.sqrt(sum(a * a for a in c)) or 1
        out.append([a / length for a in c])
    if det3([[out[c][r] for c in range(3)] for r in range(3)]) < 0:
        out[2] = [-a for a in out[2]]
    return [[out[0][r], out[1][r], out[2][r], m[r][3]] for r in range(3)] + [[0, 0, 0, 1]]


# Unreal (x forward, y right, z up; centimetres, left-handed) -> UE Viewer glTF swaps y and z and uses metres.
GLTF_TO_UNREAL = [[1, 0, 0, 0], [0, 0, 1, 0], [0, 1, 0, 0], [0, 0, 0, 1]]
# Unreal -> game model space (x right, y up, z back, right-handed).
UNREAL_TO_GAME = [[0, 1, 0, 0], [0, 0, 1, 0], [-1, 0, 0, 0], [0, 0, 0, 1]]


def gltf_point(p):
    return (p[0] * 100, p[2] * 100, p[1] * 100)


def gltf_matrix(m):
    """A glTF-space bone matrix as an Unreal-space matrix (translation in centimetres)."""
    out = mul(mul(GLTF_TO_UNREAL, m), GLTF_TO_UNREAL)
    for r in range(3):
        out[r][3] *= 100
    return out


# ---- Source data -------------------------------------------------------------------------------------------

class Source:
    def __init__(self, root=SOURCE):
        self.root = Path(root).expanduser()
        data = json.loads((self.root / "vehicles.json").read_text())
        self.vehicles = {v["vehicle"]: v for v in data["vehicles"]}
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


def bone_matrices(asset):
    """Component-space (bind pose) matrix of every node, in Unreal space."""
    out = {}

    def visit(i, parent):
        node = asset.g["nodes"][i]
        local = quaternion_matrix(node.get("rotation", (0, 0, 0, 1)), node.get("translation", (0, 0, 0)))
        world = mul(parent, local)
        out[node.get("name")] = gltf_matrix(world)
        for child in node.get("children", []):
            visit(child, world)
    roots = set(range(len(asset.g["nodes"]))) - set(asset.parents)
    for i in roots:
        visit(i, identity())
    return out


# ---- Assembly ----------------------------------------------------------------------------------------------

class Piece:
    """A node of the output: a child-actor pivot, a rigid mesh, or a skinned hull split by bone."""

    def __init__(self, name, parent, frame, kind, **data):
        self.name, self.parent, self.frame, self.kind = name, parent, frame, kind
        self.__dict__.update(data)


def short(name):
    return {"TurretActor": "Turret", "TankSkeleton": "Hull", "SkeletalMesh": "Hull"}.get(name, name)


def assemble(source, vehicle):
    """Evaluate a vehicle's component tree into pieces with Unreal-space world frames.

    An actor's root component takes the child actor component's world transform times its own template
    transform (UE 4.26 spawning); other components compose parent world, attachment socket and relative
    transform. Every component of a child actor hangs under that actor's pivot node, except components
    attached to a hull bone, which hang under that bone's node so they follow it."""
    pieces = []

    def actor(tree, world, prefix, pivot):
        components = {c["name"]: c for c in tree["components"]}
        bones = {c["name"]: bone_matrices(source.asset(c["mesh"])) for c in tree["components"]
                 if c["mesh"] and c["class"].endswith("SkeletalMeshComponent") and not c["hidden"]}
        worlds, owners = {}, {}

        def resolve(name):
            if name not in worlds:
                c = components[name]
                relative = unreal_transform(c["location"], c["rotation"], c["scale"])
                if c["parent"] not in components:
                    worlds[name], owners[name] = mul(world, relative), pivot
                else:
                    base, owners[name] = resolve(c["parent"]), owners[c["parent"]]
                    socket = c.get("socket")
                    if socket and socket in bones.get(c["parent"], {}):
                        base = mul(base, bones[c["parent"]][socket])
                        owners[name] = f"{short(prefix + c['parent'])}_{socket}"
                    worlds[name] = mul(base, relative)
            return worlds[name]

        for c in tree["components"]:
            frame = resolve(c["name"])
            name = short(prefix + c["name"])
            if c["mesh"] and not c["hidden"] and not SKIP_MESH.search(c["mesh"]):
                hull = pivot is None and c["class"].endswith("SkeletalMeshComponent")
                pieces.append(Piece(name, owners[c["name"]], frame, "hull" if hull else "rigid", mesh=c["mesh"],
                                    weapon=(c.get("weapon") or "").split(".")[-1] or None))
            if c.get("child_actor"):
                child = c["child_actor"]
                pieces.append(Piece(name, owners[c["name"]], frame, "pivot", defaults=child.get("defaults", {}),
                                    blueprint=child["blueprint"]))
                actor(child, frame, name + "_", name)

    actor(vehicle["assembly"], identity(), "", None)
    return pieces


# ---- Materials ---------------------------------------------------------------------------------------------

def texture(source, path):
    return Image.open(source.file(path, ".png"))


def normal_map(image):
    r, g, b = image.convert("RGB").split()
    # Unreal normal maps use DirectX's green-channel convention; glTF uses OpenGL.
    return Image.merge("RGB", (r, ImageOps.invert(g), b))


def fit(image):
    if max(image.size) > TEXTURE_SIZE:
        image = image.resize((TEXTURE_SIZE, TEXTURE_SIZE), Image.Resampling.LANCZOS)
    return image


def paint_regions(mask, size):
    """Mech palette from a source paint mask: R olive, G light olive, B steel, black machinery."""
    mask = mask.convert("RGB").resize(size, Image.Resampling.BILINEAR) if mask.size != size else mask.convert("RGB")
    r, g, b = mask.split()
    albedo = Image.composite(Image.new("RGB", size, OLIVE), Image.new("RGB", size, MACHINERY), r)
    albedo = Image.composite(Image.new("RGB", size, LIGHT_OLIVE), albedo, g)
    return Image.composite(Image.new("RGB", size, STEEL), albedo, b)


def bake(source, name):
    """(paint, normal or None) images for a source material, or None for flat or invisible materials."""
    m = source.materials.get(name, {"textures": {}})
    t = {k: v for k, v in m["textures"].items() if isinstance(v, str) and v.startswith("/Game/")}
    if "1_CLR" in t and "RGBColourMask" in t:
        detail = texture(source, t["1_CLR"]).convert("L")
        detail = fit(detail)
        albedo = paint_regions(texture(source, t["RGBColourMask"]), detail.size)
        mean = ImageStat.Stat(detail).mean[0] or 1
        # Keep the source grime and panel shading without darkening the paint overall.
        shade = detail.point(lambda v: int(255 * min(1, .6 + .4 * v / mean)))
        albedo = ImageChops.multiply(albedo, Image.merge("RGB", (shade, shade, shade)))
        normal = normal_map(fit(texture(source, t["1_NRM"]))) if "1_NRM" in t else None
        return albedo, normal
    if "BaseColor" in t:
        detail = fit(texture(source, t["BaseColor"]).convert("L"))
        mean = ImageStat.Stat(detail).mean[0] or 1
        shade = detail.point(lambda v: int(255 * min(1, .6 + .4 * v / mean)))
        albedo = ImageChops.multiply(Image.new("RGB", detail.size, OLIVE), Image.merge("RGB", (shade, shade, shade)))
        return albedo, normal_map(fit(texture(source, t["Normal"]))) if "Normal" in t else None
    if "(R)Scratch(R)(G)Dirt(G)(B)Grime(B)" in t:
        wear_source = fit(texture(source, t["(R)Scratch(R)(G)Dirt(G)(B)Grime(B)"]).convert("RGB"))
        size = wear_source.size
        mask_path = t.get("RGBPaintMask", "")
        flat = Path(mask_path.split(".")[0]).name
        if flat == "Flat_Black":
            albedo = Image.new("RGB", size, MACHINERY)
        elif flat.startswith("Flat_") or not mask_path:
            albedo = Image.new("RGB", size, OLIVE)
        else:
            albedo = paint_regions(texture(source, mask_path), size)
        wear = wear_source.getchannel("B").point(lambda p: int(p * .25))
        albedo = Image.composite(Image.new("RGB", size, WEAR), albedo, wear)
        normal = normal_map(fit(texture(source, t["NormalMap"]))) if "NormalMap" in t else None
        return albedo, normal
    return None


class Materials:
    """Shared baked textures and the GLB material entries that reference them."""

    def __init__(self, source):
        self.source = source
        self.baked = {}
        self.inputs = {}  # source textures behind each baked material

    def files(self, name):
        if name not in self.baked:
            before = set(self.source.inputs)
            self.source.inputs = set()
            result = bake(self.source, name)
            self.inputs[name] = self.source.inputs
            self.source.inputs = before
            files = None
            if result:
                files = []
                for suffix, image, flag in (("Paint", result[0], NOT_NORMAL_MAP), ("Normal", result[1], NORMAL_MAP)):
                    if image is None:
                        continue
                    path = OUTPUT / "Textures" / f"{name}_{suffix}.png"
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
        if name in cache:
            return cache[name]
        entry = {"name": "Vehicle_" + name}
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
                entry["pbrMetallicRoughness"] = {"baseColorFactor": [c ** 2.2 for c in rgb] + [1],  # sRGB -> linear
                                                 "metallicFactor": metal, "roughnessFactor": rough}
        glb.g["materials"].append(entry)
        cache[name] = len(glb.g["materials"]) - 1
        return cache[name]


def write_import(path, normal):
    settings = {**TEXTURE_IMPORT, "compress/normal_map": normal}
    target = path.with_name(path.name + ".import")
    text = target.read_text() if target.exists() else '[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\n'
    for key, value in settings.items():
        text, found = re.subn(f"^{re.escape(key)}=.*$", f"{key}={value}", text, flags=re.MULTILINE)
        if not found:
            text += f"{key}={value}\n"
    target.write_text(text)


# ---- Output ------------------------------------------------------------------------------------------------

def prepare(source, materials, entry, metres_per_source_metre):
    """Write `Assets/Models/Vehicles/<Name>.glb` and its manifest for one vehicle; return the manifest."""
    vehicle = source.vehicles[entry["blueprint"]]
    source.inputs = {source.root / "vehicles.json"}
    pieces = assemble(source, vehicle)
    scale = metres_per_source_metre / 100 / METRES_PER_UNIT  # Unreal centimetres -> authored units

    def game_point(p):
        return (p[1] * scale, p[2] * scale, -p[0] * scale)

    def game_direction(p):
        n = math.sqrt(p[0] ** 2 + p[1] ** 2 + p[2] ** 2) or 1
        return (p[1] / n, p[2] / n, -p[0] / n)

    def game_rotation(frame):
        # C R C^-1 with C = UNREAL_TO_GAME: the same rotation expressed in game axes.
        return matrix_quaternion(mul(mul(UNREAL_TO_GAME, frame), [[0, 0, -1, 0], [1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 0, 1]]))

    parents, frames, geometry, weapons, pivots = {}, {}, [], [], {}

    def add_node(name, parent, frame):
        assert name not in frames, "duplicate node " + name
        frames[name] = rigid(frame)
        parents[name] = parent

    hull_name = None
    for piece in pieces:
        parent = piece.parent
        if parent is not None and parent not in frames:
            parent = hull_name  # a socket bone without geometry of its own
        if piece.kind == "pivot":
            add_node(piece.name, parent, piece.frame)
            limits = piece.defaults.get("TwistBounds") or {}
            low, high = limits.get("Low") or {}, limits.get("High") or {}
            pivots[piece.name] = {"blueprint": Path(piece.blueprint).name,
                                  "yaw": None if piece.defaults.get("bIsYawUnbound") else [low.get("Yaw", 0), high.get("Yaw", 0)],
                                  "pitch": [low.get("Pitch", 0), high.get("Pitch", 0)]}
            continue
        asset = source.asset(piece.mesh)
        add_node(piece.name, parent, piece.frame)
        if piece.kind == "hull":
            hull_name = piece.name
            bones = bone_matrices(asset)
            skin = asset.g["skins"][0]["joints"]
            groups = {}
            for primitive, attributes, indices in asset.primitives():
                joints, weights = attributes["JOINTS_0"], attributes["WEIGHTS_0"]
                for start in range(0, len(indices), 3):
                    triangle = indices[start:start + 3]
                    votes = {}
                    for i in triangle:
                        joint = joints[i][max(range(4), key=lambda k: weights[i][k])]
                        bone = asset.g["nodes"][skin[joint]]["name"]
                        votes[bone] = votes.get(bone, 0) + 1
                    bone = max(votes, key=votes.get)
                    group = groups.setdefault(bone, {})
                    group.setdefault(id(primitive), (primitive, attributes, []))[2].extend(triangle)
            for bone, primitives in sorted(groups.items()):
                add_node(f"{piece.name}_{bone}", piece.name, mul(piece.frame, bones[bone]))
                geometry.append((f"{piece.name}_{bone}", piece.frame, asset, list(primitives.values())))
            continue
        geometry.append((piece.name, piece.frame, asset, list(asset.primitives())))
        fires = sorted(n for n in asset.names if n and n.startswith("Fire"))
        if fires:
            bones = bone_matrices(asset)
        markers = []
        for i, fire in enumerate(fires):
            marker = f"{piece.name}_Fire{i:02}"
            add_node(marker, piece.name, mul(piece.frame, bones[fire]))
            markers.append(marker)
        if piece.weapon:
            weapons.append({"weapon": piece.weapon, "node": piece.name,
                            "mesh": Path(piece.mesh.split(".")[0]).name, "markers": markers})

    glb = Glb(f"Vehicle {entry['name']} preparation")
    material_cache = {}
    emitted, lowest, extent = [], math.inf, [[math.inf, -math.inf] for _ in range(3)]
    for name, mesh_world, asset, primitives in geometry:
        local = mul(inverse(frames[name]), mesh_world)
        mirrored = det3(local) < 0
        normal_matrix = inverse(local)
        out = []
        for primitive, attributes, indices in primitives:
            material_name = asset.g["materials"][primitive["material"]]["name"] if "material" in primitive else ""
            material = materials.add(glb, material_name, material_cache)
            if material is None:
                continue
            used = sorted(set(indices))
            remap = {old: new for new, old in enumerate(used)}
            local_points = [apply(local, gltf_point(attributes["POSITION"][i])) for i in used]
            for p in local_points:
                g = game_point(apply(frames[name], p))
                for k in range(3):
                    extent[k] = [min(extent[k][0], g[k]), max(extent[k][1], g[k])]
            normals = []
            for i in used:
                n = gltf_point(attributes["NORMAL"][i])
                # Normals transform by the inverse transpose of the vertex transform.
                normals.append(game_direction(tuple(sum(normal_matrix[k][j] * n[k] for k in range(3)) for j in range(3))))
            triangles = [tuple(remap[i] for i in indices[s:s + 3]) for s in range(0, len(indices), 3)]
            if mirrored:
                triangles = [(a, c, b) for a, b, c in triangles]
            out.append(([game_point(p) for p in local_points], normals,
                        [attributes["TEXCOORD_0"][i] for i in used], triangles, material))
        if out:
            emitted.append((name, out))
    lowest = extent[1][0]

    index = {}
    for name, parent in parents.items():
        local = frames[name] if parent is None else mul(inverse(frames[parent]), frames[name])
        translation = list(game_point([local[0][3], local[1][3], local[2][3]]))
        if parent is None:
            translation[1] -= lowest  # the lowest vertex of the assembly rests on the ground
        index[name] = glb.node(name, index.get(parent), translation=translation,
                               rotation=[round(v, 7) for v in game_rotation(local)])
    counts = {}
    for name, primitives in emitted:
        gltf_primitives = []
        for positions, normals, uv, triangles, material in primitives:
            gltf_primitives.append({"attributes": {"POSITION": glb.accessor(positions, "VEC3"), "NORMAL": glb.accessor(normals, "VEC3"),
                                                   "TEXCOORD_0": glb.accessor(uv, "VEC2")},
                                    "indices": glb.accessor([(i,) for t in triangles for i in t], "SCALAR", True),
                                    "material": material})
        counts[name] = sum(len(p[3]) for p in primitives)
        glb.g["meshes"].append({"name": name, "primitives": gltf_primitives})
        glb.g["nodes"][index[name]]["mesh"] = len(glb.g["meshes"]) - 1
    if not glb.g["images"]:
        for key in ("images", "textures", "samplers"):
            glb.g.pop(key)

    # Motive type: MW5 files wheeled hulls with the tanks; their rigs have wheel bones.
    kind = vehicle["kind"]
    if kind == "tracked" and hull_name and any(n.startswith(hull_name + "_Wheel") for n in frames):
        kind = "wheeled"

    output = OUTPUT / f"{entry['id']}.glb"
    glb.save(output)
    size = [(extent[k][1] - extent[k][0]) * METRES_PER_UNIT for k in range(3)]
    manifest = {
        "id": entry["id"], "name": entry["name"], "blueprint": vehicle["blueprint"], "kind": kind,
        "hull": Path((vehicle["hull"] or "").split(".")[0]).name,
        "metres_per_source_metre": metres_per_source_metre, "scale": scale,
        "size_metres": {"width": round(size[0], 2), "height": round(size[1], 2), "length": round(size[2], 2)},
        "runtime_triangles": sum(counts.values()), "parts": counts, "pivots": pivots, "weapons": weapons,
        "source_files": {str(p.relative_to(source.root)): hashlib.sha256(p.read_bytes()).hexdigest()
                         for p in sorted(source.inputs) if p.is_file()},
        "materials": "Mech olive palette baked from each source material's paint-region mask, detail shading and wear; "
                     "source normal maps; shared textures in Textures/.",
        "tool": "scripts/prepare-vehicle.py + scripts/prepare_mw5_vehicle.py; Python + Pillow",
    }
    output.with_suffix(".json").write_text(json.dumps(manifest, indent=2) + "\n")
    return manifest
