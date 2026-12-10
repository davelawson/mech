using Godot;

namespace Mech;

/// <summary>Rock formations: one procedural model per <see cref="RockShape"/>, varied rock by rock, fitted to the rock's simulated
/// cylinder. Recorded in docs/combat-design.md and docs/combat-tuning.md.</summary>
public static partial class BattlefieldTerrainView
{
    /// <summary>Metadata on a rock's node: its <see cref="RockShape"/>.</summary>
    internal const string RockShapeMeta = "rock_shape";

    /// <summary>Flat rock faces in the formation's own frame: X and Z in footprint radii from its centre, Y up, ground at 0. A formation
    /// is built from solid parts, each closed around its own core so its faces can be wound outward.</summary>
    private sealed class RockSculpt(Random random)
    {
        public readonly List<(Vector3 A, Vector3 B, Vector3 C, Vector3 Core)> Faces = [];
        public Random Random { get; } = random;
        public float Next(float min, float max) => min + Random.NextSingle() * (max - min);

        /// <summary>Rings stacked from the bottom up and joined side to side, closed by a point under the first ring (when given) and a
        /// point over the last. A top point level with the last ring makes a flat top.</summary>
        public void Rings(IReadOnlyList<Vector3[]> rings, Vector3? bottom, Vector3 top)
        {
            var points = rings.SelectMany(ring => ring).Append(top).ToArray();
            var core = points.Aggregate(Vector3.Zero, (sum, point) => sum + point) / points.Length;
            var sides = rings[0].Length;
            for (var level = 0; level < rings.Count - 1; level++) for (var i = 0; i < sides; i++)
            {
                var next = (i + 1) % sides;
                Faces.Add((rings[level][i], rings[level + 1][i], rings[level][next], core));
                Faces.Add((rings[level][next], rings[level + 1][i], rings[level + 1][next], core));
            }
            for (var i = 0; i < sides; i++)
            {
                Faces.Add((rings[^1][i], top, rings[^1][(i + 1) % sides], core));
                if (bottom is { } under) Faces.Add((rings[0][i], rings[0][(i + 1) % sides], under, core));
            }
        }

        /// <summary>An irregular polygon about the origin, of roughly unit radius, its corners in angle order.</summary>
        public Vector2[] Outline(int sides, float jitter)
        {
            var turn = Random.NextSingle() * Mathf.Tau;
            return Enumerable.Range(0, sides).Select(i =>
            {
                var angle = turn + (i + (Random.NextSingle() - .5f) * .5f) * Mathf.Tau / sides;
                return Vector2.FromAngle(angle) * (1 + (Random.NextSingle() * 2 - 1) * jitter);
            }).ToArray();
        }

        /// <summary>A rounded, faceted lump: a squashed sphere of these half-extents, its points pushed in and out at random.</summary>
        public void Lump(Vector3 centre, Vector3 size, float jitter = .18f)
        {
            var sides = Random.Next(6, 9);
            float[] latitudes = [-.95f, -.4f, .15f, .65f, 1.1f];
            var rings = latitudes.Select(latitude =>
            {
                var turn = Random.NextSingle() * Mathf.Tau / sides;
                return Enumerable.Range(0, sides).Select(i =>
                {
                    var angle = turn + i * Mathf.Tau / sides;
                    var direction = new Vector3(MathF.Cos(latitude) * MathF.Cos(angle), MathF.Sin(latitude), MathF.Cos(latitude) * MathF.Sin(angle));
                    return centre + direction * size * (1 + (Random.NextSingle() * 2 - 1) * jitter);
                }).ToArray();
            }).ToArray();
            var top = centre + new Vector3(Next(-.15f, .15f) * size.X, size.Y * Next(.9f, 1), Next(-.15f, .15f) * size.Z);
            Rings(rings, centre - new Vector3(0, size.Y, 0), top);
        }

        /// <summary>A column over an outline: each level is a height and a scale of the outline, pushed in and out corner by corner by
        /// <paramref name="rough"/>, and the column leans and ends in a flat top or at a peak.</summary>
        public void Column(Vector2 at, Vector2[] outline, (float Y, float Scale)[] levels, Vector2 lean, Vector3? peak = null, float rough = 0)
        {
            var rings = levels.Select((level, ring) => outline.Select(corner =>
            {
                var scale = level.Scale * (ring == 0 ? 1 : 1 + (Random.NextSingle() * 2 - 1) * rough);
                var xz = at + lean * level.Y + corner * scale;
                return new Vector3(xz.X, level.Y, xz.Y);
            }).ToArray()).ToArray();
            var flat = rings[^1].Aggregate(Vector3.Zero, (sum, point) => sum + point) / rings[^1].Length;
            Rings(rings, null, peak ?? flat);
        }
    }

    /// <summary>Shapes drawn in strata: horizontal bands of shade, as in layered sedimentary rock.</summary>
    private static bool Layered(RockShape shape) => shape is RockShape.Mesa or RockShape.Butte or RockShape.Hoodoo or RockShape.Ledge or RockShape.Fin;

    private static void Sculpt(RockShape shape, RockSculpt rock)
    {
        var random = rock.Random;
        Vector2 Lean(float amount) => Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * amount;
        switch (shape)
        {
            case RockShape.Boulder:
                rock.Lump(new(0, rock.Next(0, .2f), 0), new(1, 1, rock.Next(.7f, 1)), .2f);
                break;
            case RockShape.SplitBoulder:
                // Two halves of one boulder, fallen apart along a crack that opens upward.
                foreach (var side in new[] { -1, 1 })
                {
                    var half = new RockSculpt(random);
                    half.Lump(new(side * .5f, rock.Next(0, .1f), 0), new(.52f, side < 0 ? 1 : rock.Next(.8f, 1), .9f), .15f);
                    var open = rock.Next(.12f, .25f);
                    rock.Faces.AddRange(half.Faces.Select(face => (Open(face.A), Open(face.B), Open(face.C), Open(face.Core))));
                    Vector3 Open(Vector3 point) => point + new Vector3(side * open * point.Y, 0, 0);
                }
                break;
            case RockShape.BoulderPile:
            {
                var count = random.Next(3, 5); var turn = random.NextSingle() * Mathf.Tau;
                for (var i = 0; i < count; i++)
                {
                    var at = Vector2.FromAngle(turn + (i + rock.Next(-.2f, .2f)) * Mathf.Tau / count) * rock.Next(.4f, .55f);
                    var size = rock.Next(.38f, .5f);
                    rock.Lump(new(at.X, .1f, at.Y), new(size, rock.Next(.45f, .6f), size * rock.Next(.75f, 1)));
                }
                for (var i = random.Next(1, 3); i > 0; i--)
                {
                    var size = rock.Next(.33f, .45f);
                    rock.Lump(new(rock.Next(-.15f, .15f), rock.Next(.65f, .75f), rock.Next(-.15f, .15f)), new(size, .36f, size * rock.Next(.75f, 1)));
                }
                break;
            }
            case RockShape.Tor:
            {
                // Rounded slabs stacked into one or two weathered piles.
                var stacks = random.Next(1, 3);
                for (var stack = 0; stack < stacks; stack++)
                {
                    var at = stacks == 1 ? Vector2.Zero : new Vector2(stack == 0 ? -.45f : .45f, rock.Next(-.15f, .15f));
                    var width = stacks == 1 ? .95f : .52f;
                    var slabs = random.Next(3, 6) - stack; var y = -.1f;
                    for (var slab = 0; slab < slabs; slab++)
                    {
                        var thickness = rock.Next(.22f, .3f); var scale = width * (1 - .1f * slab) * rock.Next(.85f, 1);
                        var offset = at + new Vector2(rock.Next(-.1f, .1f), rock.Next(-.1f, .1f)) * width;
                        rock.Lump(new(offset.X, y + thickness / 2, offset.Y), new(scale, thickness / 2, scale * rock.Next(.7f, .95f)), .1f);
                        y += thickness * .85f;
                    }
                }
                break;
            }
            case RockShape.Slab:
            {
                // A thick plate of rock tilted up out of the ground, with a few stones at its foot.
                var tilt = rock.Next(1.05f, 1.35f); var thickness = rock.Next(.22f, .32f);
                var outline = rock.Outline(random.Next(5, 8), .15f).Select(corner => new Vector2(corner.X * .55f, corner.Y * .95f)).ToArray();
                var up = new Vector3(0, MathF.Cos(tilt), -MathF.Sin(tilt)); var along = new Vector3(0, MathF.Sin(tilt), MathF.Cos(tilt));
                Vector3 Plate(Vector2 corner, float side) => new Vector3(corner.X, 0, 0) + along * (corner.Y + .6f) + up * side * thickness / 2;
                var lower = outline.Select(corner => Plate(corner, -1)).ToArray(); var upper = outline.Select(corner => Plate(corner, 1)).ToArray();
                rock.Rings([lower, upper], Plate(Vector2.Zero, -1), Plate(Vector2.Zero, 1));
                for (var i = random.Next(1, 3); i > 0; i--)
                    rock.Lump(new(rock.Next(-.5f, .5f), 0, rock.Next(-.6f, -.35f)), new Vector3(1, .7f, 1) * rock.Next(.15f, .22f));
                break;
            }
            case RockShape.Crag:
            {
                // Jagged peaks of different heights over a low apron.
                var peaks = random.Next(3, 6); var turn = random.NextSingle() * Mathf.Tau;
                for (var i = 0; i < peaks; i++)
                {
                    var main = i == 0;
                    var at = main ? new Vector2(rock.Next(-.1f, .1f), rock.Next(-.1f, .1f)) : Vector2.FromAngle(turn + i * Mathf.Tau / (peaks - 1)) * rock.Next(.35f, .5f);
                    var radius = main ? rock.Next(.45f, .55f) : rock.Next(.3f, .45f); var height = main ? 1 : rock.Next(.45f, .8f);
                    var outline = rock.Outline(random.Next(5, 8), .25f).Select(corner => corner * radius).ToArray();
                    var lean = Lean(rock.Next(0, .12f));
                    var tip = at + lean * height + new Vector2(rock.Next(-.1f, .1f), rock.Next(-.1f, .1f)) * radius;
                    rock.Column(at, outline, [(0, 1), (height * .45f, rock.Next(.7f, .85f)), (height * .75f, rock.Next(.45f, .6f))], lean,
                        new Vector3(tip.X, height, tip.Y), rough: .12f);
                }
                rock.Column(Vector2.Zero, rock.Outline(9, .15f).Select(corner => corner * .9f).ToArray(), [(0, 1), (.2f, .8f)], Vector2.Zero,
                    new Vector3(0, .28f, 0));
                break;
            }
            case RockShape.Mesa:
            case RockShape.Butte:
            {
                // A flat cap of hard rock, its rim jutting a little, over steep ragged cliffs and a skirt of talus. A mesa is broad and
                // low, a butte narrow and tall, and either may keep a second, smaller step on top.
                var mesa = shape == RockShape.Mesa;
                var outline = rock.Outline(mesa ? random.Next(14, 19) : random.Next(10, 14), .2f);
                for (var notch = random.Next(1, 4); notch > 0; notch--) outline[random.Next(outline.Length)] *= rock.Next(.65f, .8f);
                var cliff = mesa ? rock.Next(.72f, .8f) : rock.Next(.5f, .58f);
                var stepped = random.NextSingle() < .35f; var rim = stepped ? rock.Next(.62f, .75f) : 1;
                rock.Column(Vector2.Zero, outline,
                    [(0, 1), (.1f, cliff + (1 - cliff) * .5f), (.2f, cliff * 1.05f), (rim * .45f, cliff * 1.01f), (rim * .7f, cliff),
                     (rim * .9f, cliff * .96f), (rim * .94f, cliff * 1.01f), (rim, cliff * .98f)],
                    Lean(rock.Next(0, .03f)), rough: .05f);
                if (stepped)
                {
                    var upper = rock.Outline(random.Next(8, 12), .2f).Select(corner => corner * cliff * rock.Next(.4f, .6f)).ToArray();
                    var at = Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * cliff * rock.Next(0, .25f);
                    rock.Column(at, upper, [(rim * .9f, 1), (.93f, .98f), (.96f, 1.02f), (1, .98f)], Vector2.Zero, rough: .05f);
                }
                break;
            }
            case RockShape.Hoodoo:
            {
                // A thin column pinched at its waist under a wider cap stone, with up to two shorter ones beside it.
                var turn = random.NextSingle() * Mathf.Tau; var others = random.Next(0, 3);
                for (var i = 0; i <= others; i++)
                {
                    var main = i == 0;
                    var at = main ? Vector2.Zero : Vector2.FromAngle(turn + i * 2.2f) * rock.Next(.5f, .6f);
                    var size = main ? 1 : rock.Next(.35f, .45f); var height = main ? .86f : rock.Next(.4f, .65f);
                    var outline = rock.Outline(random.Next(6, 9), .12f).Select(corner => corner * size).ToArray();
                    rock.Column(at, outline, [(0, 1), (height * .12f, .55f), (height * .3f, .4f), (height * .55f, .28f), (height * .75f, .34f),
                        (height * .82f, .32f)], Lean(rock.Next(0, .03f)), rough: .08f);
                    var cap = size * rock.Next(.42f, .55f); var thick = .085f * MathF.Max(size, .6f);
                    rock.Lump(new(at.X, height * .82f + thick * .6f, at.Y), new(cap, thick, cap * rock.Next(.8f, 1)), .12f);
                }
                break;
            }
            case RockShape.Spires:
            {
                var count = random.Next(3, 7);
                for (var i = 0; i < count; i++)
                {
                    var at = i == 0 ? Vector2.Zero : Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * rock.Next(.3f, .65f);
                    var radius = rock.Next(.22f, .38f); var height = i == 0 ? 1 : rock.Next(.45f, .9f);
                    var outline = rock.Outline(random.Next(5, 8), .2f).Select(corner => corner * radius).ToArray();
                    var lean = Lean(rock.Next(0, .06f)); var tip = at + lean * height;
                    rock.Column(at, outline, [(0, 1), (height * .35f, .7f), (height * .7f, .42f), (height * .9f, .18f)], lean,
                        new Vector3(tip.X, height, tip.Y), rough: .12f);
                }
                break;
            }
            case RockShape.Columns:
            {
                // Hexagonal basalt columns packed side by side, stepping up across the outcrop, a few broken short.
                const float spacing = .3f; var radius = spacing / MathF.Sqrt(3) * .97f;
                var hexagon = Enumerable.Range(0, 6).Select(i => Vector2.FromAngle(Mathf.Pi / 6 + i * Mathf.Tau / 6) * radius).ToArray();
                var rise = Vector2.FromAngle(random.NextSingle() * Mathf.Tau); var steep = rock.Next(.2f, .4f);
                for (var j = -4; j <= 4; j++) for (var i = -4; i <= 4; i++)
                {
                    var at = new Vector2(spacing * (i + j / 2f), spacing * j * MathF.Sqrt(3) / 2);
                    if (at.Length() + radius > 1 || random.NextSingle() < .08f) continue;
                    var height = Math.Clamp(.6f + steep * at.Dot(rise) + rock.Next(-.12f, .12f) - .25f * at.LengthSquared(), .15f, 1);
                    if (random.NextSingle() < .12f) height *= .6f;
                    rock.Column(at, hexagon, [(0, 1), (height, 1)], Vector2.Zero);
                }
                break;
            }
            case RockShape.Fin:
            {
                // A long blade of rock, its crest a row of jagged teeth, highest toward one end.
                var sides = random.Next(18, 25); var width = rock.Next(.22f, .3f);
                var outline = rock.Outline(sides, .06f).Select(corner => new Vector2(corner.X, corner.Y * width)).ToArray();
                var teeth = Enumerable.Range(0, sides).Select(_ => rock.Next(-.2f, .15f)).ToArray();
                var high = rock.Next(-.4f, .4f);
                float Crest(int i) => Math.Clamp(1 - .3f * (outline[i].X - high) * (outline[i].X - high) - .25f * outline[i].X * outline[i].X + teeth[i], .25f, 1);
                float[] levels = [0, .35f, .7f, .88f, 1]; float[] narrow = [1, .75f, .55f, .35f, .15f];
                var rings = levels.Select((level, ring) => outline.Select((corner, i) =>
                    new Vector3(corner.X * (1 - .1f * level), level * Crest(i), corner.Y * narrow[ring])).ToArray()).ToArray();
                rock.Rings(rings, null, rings[^1].Aggregate(Vector3.Zero, (sum, point) => sum + point) / sides);
                break;
            }
            case RockShape.Ledge:
            {
                // Terraces climbing toward one side, each a flat-topped step over the one below.
                var tiers = random.Next(3, 5); var back = Vector2.FromAngle(random.NextSingle() * Mathf.Tau);
                var outline = rock.Outline(random.Next(9, 13), .12f);
                for (var tier = 0; tier < tiers; tier++)
                {
                    var scale = 1 - .2f * tier; var height = (tier + 1f) / tiers;
                    var shape2 = outline.Select(corner => corner * scale * rock.Next(.92f, 1.05f)).ToArray();
                    rock.Column(back * .2f * tier, shape2, [(0, 1), (height * .5f, .99f), (height - .07f, .97f), (height, .92f)], Vector2.Zero, rough: .05f);
                }
                break;
            }
            case RockShape.Erratic:
            {
                // A great boulder left perched on a few small stones.
                var stones = random.Next(2, 4); var turn = random.NextSingle() * Mathf.Tau;
                for (var i = 0; i < stones; i++)
                {
                    var at = Vector2.FromAngle(turn + i * Mathf.Tau / stones) * rock.Next(.3f, .45f); var size = rock.Next(.2f, .28f);
                    rock.Lump(new(at.X, .08f, at.Y), new(size, size * 1.1f, size), .12f);
                }
                rock.Lump(new(rock.Next(-.1f, .1f), .62f, rock.Next(-.1f, .1f)), new(.95f, .38f, rock.Next(.65f, .85f)), .15f);
                break;
            }
            default:
                break;
        }
    }

    /// <summary>A rock formation of its patch's shape that stays inside its simulation footprint and reaches its simulated top. Parts
    /// below the ground at its centre reach down into the ground wherever they stand, so the rock sits on a slope.</summary>
    private static MeshInstance3D Rock(BattlefieldTerrain terrain, TerrainPatch rock, Palette palette, Random random, Material material) =>
        Rock(terrain.GroundAt, terrain.HeightAt(rock.Center), rock, palette, random, material);

    /// <summary>A lone formation of this shape on level ground at the origin, sized at the middle of its range, as the model viewer shows it.</summary>
    internal static MeshInstance3D RockModel(RockShape shape, Biome? biome, int seed)
    {
        var size = BattlefieldTerrain.SizeOf(shape);
        var radius = (size.MinMetres + size.MaxMetres) / 2; var height = radius * (size.MinAspect + size.MaxAspect) / 2;
        var material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        return Rock(_ => 0, 0, new TerrainPatch(TerrainKind.Rock, Vector2.Zero, radius, height, shape), For(biome), new Random(seed), material);
    }

    /// <summary>The formation over ground given by <paramref name="groundAt"/>, <paramref name="ground"/> being the height at its centre.</summary>
    private static MeshInstance3D Rock(Func<Vector2, float> groundAt, float ground, TerrainPatch rock, Palette palette, Random random, Material material)
    {
        var sculpt = new RockSculpt(random);
        Sculpt(rock.Shape, sculpt);
        if (sculpt.Faces.Count == 0) Sculpt(RockShape.Crag, sculpt);
        // Fit the formation to its cylinder: the highest point reaches the top and the widest just inside the footprint.
        var corners = sculpt.Faces.SelectMany(face => new[] { face.A, face.B, face.C }).ToArray();
        var tallest = corners.Max(point => point.Y); var widest = corners.Max(point => new Vector2(point.X, point.Z).Length());
        var turn = random.NextSingle() * Mathf.Tau; var (sin, cos) = MathF.SinCos(turn);
        var buried = Math.Min(3, rock.Height * .3f);
        float Height(Vector3 local) => Math.Max(0, local.Y) / tallest;
        Vector3 World(Vector3 local)
        {
            var xz = rock.Center + new Vector2(local.X * cos - local.Z * sin, local.X * sin + local.Z * cos) * (.98f * rock.Radius / widest);
            var y = local.Y <= 0 ? Math.Min(groundAt(xz), ground) - buried : ground + Height(local) * rock.Height;
            return new Vector3(xz.X, y, xz.Y);
        }
        var tint = palette.Rock.Lightened(random.NextSingle() * .1f).Darkened(random.NextSingle() * .1f);
        var layered = Layered(rock.Shape); var bands = random.Next(4, 8); var phase = random.NextSingle();
        var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var colors = new List<Color>();
        foreach (var (a, b, c, core) in sculpt.Faces)
        {
            Vector3 wa = World(a), wb = World(b), wc = World(c), centre = (wa + wb + wc) / 3;
            var normal = (wc - wa).Cross(wb - wa);
            if (normal.LengthSquared() < 1e-8f) continue;
            if (normal.Dot(centre - World(core)) < 0) { (wb, wc) = (wc, wb); normal = -normal; }
            normal = normal.Normalized();
            // Dark at the foot and light at the top, lighter still on faces turned to the sky; layered rock in bands.
            var height = (Height(a) + Height(b) + Height(c)) / 3;
            var shade = (.62f + .38f * MathF.Sqrt(height)) * (normal.Y > .97f ? .96f : .88f + random.NextSingle() * .12f);
            if (layered) shade *= .84f + .26f * Hash((int)MathF.Floor(height * bands + phase));
            var cap = Math.Clamp(height * 1.6f - .9f, 0, 1) * (.4f + .6f * Math.Max(0, normal.Y));
            var color = tint.Lerp(palette.RockTop, cap);
            color = new Color(color.R * shade, color.G * shade, color.B * shade);
            vertices.AddRange([wa, wb, wc]); normals.AddRange([normal, normal, normal]); colors.AddRange([color, color, color]);
        }
        var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var node = new MeshInstance3D { Name = "Rock", Mesh = mesh, MaterialOverride = material };
        node.SetMeta(RockShapeMeta, (int)rock.Shape);
        return node;
    }

    private static float Hash(int value)
    {
        var bits = unchecked((uint)value * 2654435761u); bits ^= bits >> 15; bits *= 2246822519u; bits ^= bits >> 13;
        return (bits & 0xffff) / 65535f;
    }
}
