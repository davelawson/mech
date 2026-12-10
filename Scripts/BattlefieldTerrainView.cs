using Godot;

namespace Mech;

/// <summary>Procedural battlefield visuals, built exactly over the simulation's heightfield, patch footprints and buildings.</summary>
public static partial class BattlefieldTerrainView
{
    /// <summary>Colours and lighting for one biome.</summary>
    internal sealed record Palette(Color Low, Color High, float HighAt, Color Steep, Color Forest, Color Bed, Color Grid, Color Rock, Color RockTop,
        Color Foliage, Color Trunk, Color Water, Color Sky, Color Horizon, Color Ambient, float AmbientEnergy, Vector3 Sun, Color SunColor,
        float SunEnergy, Color Backdrop);

    internal static Palette For(Biome? biome) => biome switch
    {
        Biome.Arctic => new(new("c3ccd3"), new("f4f7f9"), 240, new("6a6e73"), new("aeb9b6"), new("c9dde6"), new("8796a3"),
            new("54585e"), new("eef2f4"), new("2f4a3c"), new("4b3a2c"), new("cfe6f0"), new("b9c6d0"), new("e3e8ec"), new("c9d6e2"), .8f,
            new(-28, -40, 0), new("f2f0ea"), .9f, new("39424a")),
        Biome.Lunar => new(new("6c6a66"), new("a6a39d"), 120, new("57554f"), new("6c6a66"), new("6c6a66"), new("4f5257"),
            new("5f5d58"), new("7d7a73"), new("6c6a66"), new("6c6a66"), new("6c6a66"), new("020306"), new("05070b"), new("4a5058"), .35f,
            new(-32, 35, 0), new("ffffff"), 1.6f, new("050608")),
        Biome.Highlands => new(new("6b7450"), new("a9a58f"), 320, new("6f6a63"), new("4f5e3a"), new("4a5560"), new("7b8270"),
            new("66625c"), new("8a857c"), new("3c5a36"), new("4b3a2c"), new("3d6e8c"), new("4f86c6"), new("c9d8e6"), new("b4c2cc"), .6f,
            new(-50, -35, 0), new("fff6e6"), 1.2f, new("1f2a28")),
        Biome.Desert => new(new("c9a46a"), new("e2c48e"), 120, new("a5754a"), new("8e8a4e"), new("6f7a5a"), new("a88a5c"),
            new("9a6a44"), new("c08a5a"), new("6f7a3e"), new("6b5233"), new("3a7f8a"), new("8fb3d6"), new("f0e2c8"), new("e0cfb0"), .7f,
            new(-62, -20, 0), new("fff0d0"), 1.35f, new("3a2c1e")),
        Biome.Tropical => new(new("3f6a2e"), new("6f8a4a"), 170, new("6e5a3e"), new("254a22"), new("3e4d3a"), new("5f7a50"),
            new("5f5f55"), new("7a7a6c"), new("2a6a2a"), new("5a4330"), new("3a6e5e"), new("7fa9c9"), new("dfe8e0"), new("b8c8b4"), .7f,
            new(-60, -40, 0), new("fff2d8"), 1.1f, new("17241a")),
        Biome.Grassland => new(new("8a9a52"), new("b0a868"), 60, new("8a7a5a"), new("4f6a35"), new("56604a"), new("8a9068"),
            new("77716a"), new("948e82"), new("4a7038"), new("5a4330"), new("3a7598"), new("76a8d8"), new("dbe6ec"), new("bcc8cc"), .65f,
            new(-50, -25, 0), new("fff4e0"), 1.15f, new("222c20")),
        // Sandy shores rise to green island interiors.
        Biome.Archipelago => new(new("d6c79a"), new("5e7a44"), 60, new("7a7060"), new("3a6430"), new("c2b688"), new("8a8a70"),
            new("6e6a62"), new("8c877c"), new("3c7a3a"), new("6b5233"), new("2a7ea0"), new("79b4e0"), new("e2eef4"), new("bcccd6"), .7f,
            new(-55, -30, 0), new("fff6e8"), 1.15f, new("0f2a3a")),
        Biome.Volcanic => new(new("3a3634"), new("57514c"), 220, new("2a2624"), new("3a3634"), new("2a1a14"), new("6a5a50"),
            new("2e2b2a"), new("4a4542"), new("3a3634"), new("3a3634"), new("ff6a1a"), new("7a5a50"), new("c09070"), new("a08878"), .55f,
            new(-40, -30, 0), new("ffc89a"), 1, new("1a1210")),
        Biome.Toxic => new(new("6a6a3e"), new("8f8a52"), 160, new("6a5a3a"), new("5a4a5e"), new("3a4a2a"), new("7a7a50"),
            new("5e5848"), new("7c7560"), new("7a5a8a"), new("4a4038"), new("9ab83a"), new("a8b070"), new("d8d8a0"), new("c0c09a"), .6f,
            new(-45, -30, 0), new("f0f0b0"), 1, new("23251a")),
        _ => new(new("566a3e"), new("8d8c66"), 240, new("7d7462"), new("3e5c30"), new("4d5a49"), new("6e7b5f"),
            new("6b665c"), new("857f72"), new("3d6b35"), new("5a4330"), new("2f6f8f"), new("6d9fd0"), new("cfdde6"), new("b1c1cc"), .65f,
            new(-55, -30, 0), new("fff4e0"), 1.1f, new("1d2a22")),
    };

    private const string GroundShader = """
        shader_type spatial;
        render_mode cull_disabled;
        uniform float detail = 0.14;
        uniform vec3 rock_color : source_color = vec3(0.2);
        varying vec3 world_position;
        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p)
        {
            vec2 i = floor(p); vec2 f = fract(p); vec2 u = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
        }
        varying float rock_flag;
        void vertex() { world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; rock_flag = UV.x; }
        void fragment()
        {
            vec2 p = world_position.xz;
            float n = noise(p / 140.0) * 0.45 + noise(p / 31.0) * 0.35 + noise(p / 7.0) * 0.2;
            ALBEDO = COLOR.rgb * (1.0 - detail + 2.0 * detail * n);
            ROUGHNESS = 0.95;
            // Bare rock where most of a corner's triangles are cliffs, its edge broken by noise so the lip looks weathered rather
            // than following the grid. The rock is layered: horizontal strata several metres thick, gently warped, each its own
            // shade with a dark parting under it, and weathered streaks down the face.
            float edge = rock_flag + (noise(p / 9.0) - 0.5) * 0.15 + (noise(p / 31.0) - 0.5) * 0.1;
            float rock = smoothstep(0.42, 0.52, edge);
            if (rock > 0.0)
            {
                float along = dot(p, vec2(0.71, 0.71)) + dot(p, vec2(-0.71, 0.71)) * 0.37;
                float y = world_position.y + (noise(p / 150.0) - 0.5) * 14.0 + (noise(p / 25.0) - 0.5) * 2.0;
                float index = floor(y / 9.0); float layer = fract(y / 9.0);
                float tone = 0.7 + 0.4 * hash(vec2(index, 3.7));
                float band = tone * mix(0.45, 1.0, smoothstep(0.0, 0.07, layer)) * mix(1.0, 1.12, smoothstep(0.88, 0.95, layer));
                float streak = 0.75 + 0.4 * noise(vec2(along / 3.0, world_position.y / 60.0));
                float grain = 0.85 + 0.3 * noise(vec2(along, world_position.y) / 1.2);
                ALBEDO = mix(ALBEDO, rock_color * band * streak * grain, rock);
                ROUGHNESS = 1.0;
            }
        }
        """;
    private const string StarSkyShader = """
        shader_type sky;
        float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        uniform bool perspective = false;
        void sky()
        {
            // The overhead camera is orthographic, so every pixel shares one eye direction: place stars on the screen.
            // The shoulder view's perspective camera fixes them in the sky, above the horizon.
            vec2 cell = floor(perspective ? vec2(atan(EYEDIR.x, EYEDIR.z) * 200.0, asin(clamp(EYEDIR.y, -1.0, 1.0)) * 300.0)
                : SCREEN_UV * vec2(480.0, 300.0));
            float star = step(0.9965, hash(cell)) * hash(cell + 3.1);
            if (perspective) star *= step(0.0, EYEDIR.y);
            COLOR = vec3(0.004, 0.006, 0.012) + vec3(star * 1.4);
        }
        """;

    public static Node3D Create(BattlefieldTerrain terrain)
    {
        var palette = For(terrain.Biome);
        var root = new Node3D { Name = "Terrain" };
        var cliffs = Cliffs(terrain);
        root.AddChild(Ground(terrain, palette, cliffs));
        if (Talus(terrain, palette, cliffs) is { } talus) root.AddChild(talus);
        root.AddChild(Grid(terrain, palette));
        var random = new Random(terrain.Seed);
        var rockMaterial = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        // Unique names keep repeated features identifiable; Godot would otherwise rename duplicates by type.
        for (var i = 0; i < terrain.Patches.Count; i++)
        {
            var patch = terrain.Patches[i];
            Node3D? feature = patch.Kind switch
            {
                // Each rock draws from a sequence of its own, so its looks leave every other feature's as they were.
                TerrainKind.Rock => Rock(terrain, patch, palette, new Random(unchecked(terrain.Seed * 7919 + i * 104729 + 13)), rockMaterial),
                _ when BattlefieldTerrain.IsFlat(patch.Kind) => Surface(terrain, patch, palette),
                _ => null,
            };
            if (feature is null) continue;
            feature.Name = $"{patch.Kind}{i}"; root.AddChild(feature);
        }
        foreach (var liquid in Liquids(terrain, palette)) root.AddChild(liquid);
        if (terrain.Streets.Count > 0) root.AddChild(Streets(terrain));
        if (terrain.Roads.Count > 0) root.AddChild(Roads(terrain));
        for (var i = 0; i < terrain.Bridges.Count; i++)
        {
            var bridge = Bridge(terrain, terrain.Bridges[i], palette);
            bridge.Name = $"Bridge{i}"; root.AddChild(bridge);
        }
        if (terrain.Trees.Count > 0) root.AddChild(Trees(terrain, palette, random));
        for (var i = 0; i < terrain.Buildings.Count; i++)
        {
            var building = Building(terrain, terrain.Buildings[i]);
            building.Name = $"Building{i}"; root.AddChild(building);
        }
        return root;
    }

    /// <summary>Sky, sun and ambient light for the battlefield's biome.</summary>
    public static (DirectionalLight3D Sun, Godot.Environment Environment) Lighting(Biome? biome)
    {
        var palette = For(biome);
        var sun = new DirectionalLight3D { RotationDegrees = palette.Sun, LightColor = palette.SunColor, LightEnergy = palette.SunEnergy };
        Material sky = biome == Biome.Lunar ? new ShaderMaterial { Shader = new Shader { Code = StarSkyShader } }
            : new ProceduralSkyMaterial { SkyTopColor = palette.Sky, SkyHorizonColor = palette.Horizon,
                // Below the horizon the orthographic camera sees past the arena edge: keep it a dark, quiet backdrop.
                GroundHorizonColor = palette.Backdrop, GroundBottomColor = palette.Backdrop, SunAngleMax = 20 };
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = palette.Ambient, AmbientLightEnergy = palette.AmbientEnergy,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        return (sun, environment);
    }

    /// <summary>Draws a star sky for a perspective camera, or for the orthographic overhead one. Other skies serve both.</summary>
    public static void SetPerspectiveSky(Godot.Environment? environment, bool perspective) =>
        (environment?.Sky?.SkyMaterial as ShaderMaterial)?.SetShaderParameter("perspective", perspective);

    private static MeshInstance3D Ground(BattlefieldTerrain terrain, Palette palette, bool[] cliffs)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        // The ground itself: bridge decks are drawn over it.
        Vector3 Point(float x, float z) => new(x, terrain.GroundAt(new Vector2(x, z)), z);
        Vector3 Normal(float x, float z)
        {
            var at = new Vector2(x, z);
            return new Vector3(terrain.GroundAt(at - new Vector2(15, 0)) - terrain.GroundAt(at + new Vector2(15, 0)), 30,
                terrain.GroundAt(at - new Vector2(0, 15)) - terrain.GroundAt(at + new Vector2(0, 15))).Normalized();
        }
        Color ColorAt(Vector3 point, bool edge)
        {
            var at = new Vector2(point.X, point.Z);
            if (terrain.Patches.Any(patch => BattlefieldTerrain.IsFlat(patch.Kind) && at.DistanceSquaredTo(patch.Center) <= patch.Radius * patch.Radius)
                || terrain.LiquidAt(at) is not null) return palette.Bed;
            var ground = palette.Low.Lerp(palette.High, Math.Clamp(point.Y / palette.HighAt, 0, 1));
            // Steep slopes fade toward bare earth, but grass runs right up to a cliff's lip: the slope a corner shares with a cliff
            // is the cliff's own.
            if (!edge)
            {
                var slope = terrain.SlopeAt(at);
                ground = ground.Lerp(palette.Steep, Math.Clamp((slope - BattlefieldTerrain.MaxSlope * .6f) / (BattlefieldTerrain.MaxSlope * .6f), 0, 1));
            }
            // Woods shade the ground beneath them, by how many trees stood there when the battle began.
            return ground.Lerp(palette.Forest, .85f * terrain.WoodlandAt(at));
        }
        // Each corner's share of its triangles that are cliffs, which the shader turns into bare rock.
        var side = BattlefieldTerrain.GridSize;
        var rocky = new int[side * side]; var around = new int[side * side];
        for (var z = 0; z < side - 1; z++) for (var x = 0; x < side - 1; x++)
            foreach (var upper in new[] { false, true })
            {
                var cliff = cliffs[CliffIndex(x, z, upper)];
                foreach (var corner in Triangle(x, z, upper)) { around[corner.Y * side + corner.X]++; if (cliff) rocky[corner.Y * side + corner.X]++; }
            }
        // One quad per heightfield cell, so the mesh matches the simulation's triangulation. UV.x carries the rock share.
        const float cell = BattlefieldTerrain.CellSize;
        var halfCells = (BattlefieldTerrain.GridSize - 1) / 2;
        for (var iz = -halfCells; iz <= halfCells; iz++) for (var ix = -halfCells; ix <= halfCells; ix++)
        {
            var point = Point(ix * cell, iz * cell);
            var node = (iz + halfCells) * side + ix + halfCells;
            var color = ColorAt(point, rocky[node] > 0);
            // The ground shader reads vertex colours as linear albedo.
            tool.SetNormal(Normal(point.X, point.Z)); tool.SetColor(color.SrgbToLinear());
            tool.SetUV(new Vector2(rocky[node] / (float)Math.Max(1, around[node]), 0)); tool.AddVertex(point);
        }
        for (var z = 0; z < side - 1; z++) for (var x = 0; x < side - 1; x++)
        {
            int a = z * side + x, b = a + 1, c = a + side, d = c + 1;
            // Wound to face upward, so the double-sided shader lights the top with the given normals.
            tool.AddIndex(a); tool.AddIndex(b); tool.AddIndex(c);
            tool.AddIndex(d); tool.AddIndex(c); tool.AddIndex(b);
        }
        var material = new ShaderMaterial { Shader = new Shader { Code = GroundShader } };
        material.SetShaderParameter("rock_color", palette.Rock.Lerp(palette.Steep, .3f).Darkened(.35f));
        return new MeshInstance3D
        {
            Name = "Ground", Mesh = tool.Commit(), MaterialOverride = material
        };
    }

    /// <summary>A heightfield triangle's index: the lower triangle of a cell holds its first corner, the upper its last.</summary>
    private static int CliffIndex(int x, int z, bool upper) => (z * (BattlefieldTerrain.GridSize - 1) + x) * 2 + (upper ? 1 : 0);
    /// <summary>A heightfield triangle's corners in grid steps, wound as the ground mesh winds them.</summary>
    private static Vector2I[] Triangle(int x, int z, bool upper) => upper
        ? [new(x + 1, z + 1), new(x, z + 1), new(x + 1, z)] : [new(x, z), new(x + 1, z), new(x, z + 1)];
    /// <summary>Which heightfield triangles are cliffs: too steep for any mech, and not under liquid.</summary>
    internal static bool[] Cliffs(BattlefieldTerrain terrain)
    {
        var cells = BattlefieldTerrain.GridSize - 1; var half = cells / 2;
        var cliffs = new bool[cells * cells * 2];
        if (terrain.Hills.Count == 0 && terrain.Biome is null && terrain.Liquids.Count == 0) return cliffs;
        System.Threading.Tasks.Parallel.For(0, cells, z =>
        {
            for (var x = 0; x < cells; x++)
                foreach (var upper in new[] { false, true })
                {
                    var third = upper ? 2 / 3f : 1 / 3f;
                    var centre = new Vector2(x + third - half, z + third - half) * BattlefieldTerrain.CellSize;
                    cliffs[CliffIndex(x, z, upper)] = terrain.Cliff(centre) && terrain.LiquidAt(centre) is null;
                }
        });
        return cliffs;
    }
    /// <summary>Talus meshes are split into square chunks this wide, so off-screen ones can be culled.</summary>
    private const float TalusChunkSize = 720;
    /// <summary>Metadata on the talus node: how many boulders lie at the cliffs' feet.</summary>
    internal const string BoulderCountMeta = "boulders";

    /// <summary>Boulders fallen from the cliffs, lying where walkable ground meets a cliff above it; null when none lie anywhere.
    /// Looks only: the simulation knows cliffs by their steepness.</summary>
    private static Node3D? Talus(BattlefieldTerrain terrain, Palette palette, bool[] cliffs)
    {
        if (!cliffs.Contains(true)) return null;
        var cells = BattlefieldTerrain.GridSize - 1; var half = new Vector2(cells / 2, cells / 2);
        // A random sequence of its own, so the talus leaves every other feature's looks as they were.
        var random = new Random(unchecked(terrain.Seed * 7919 + 101));
        var chunks = new Dictionary<Vector2I, RockBuilder>();
        RockBuilder Chunk(Vector3 at)
        {
            var key = new Vector2I(Mathf.FloorToInt(at.X / TalusChunkSize), Mathf.FloorToInt(at.Z / TalusChunkSize));
            if (!chunks.TryGetValue(key, out var builder)) chunks[key] = builder = new RockBuilder();
            return builder;
        }
        bool Cliff(int x, int z, bool upper) => x >= 0 && z >= 0 && x < cells && z < cells && cliffs[CliffIndex(x, z, upper)];
        Vector2 World(Vector2 grid) => (grid - half) * BattlefieldTerrain.CellSize;
        Vector3 Ground(Vector2 point) => new(point.X, terrain.GroundAt(point), point.Y);
        Vector3[] Corners(int x, int z, bool upper) => Triangle(x, z, upper).Select(corner => Ground(World(corner))).ToArray();
        var basalt = palette.Rock.Lerp(palette.Steep, .3f).Darkened(.25f);
        Color Tint() => basalt.Lightened(random.NextSingle() * .15f);
        var boulders = 0;
        // A few boulders lie where walkable ground meets a cliff above it.
        for (var z = 0; z < cells; z++) for (var x = 0; x < cells; x++)
            foreach (var upper in new[] { false, true })
            {
                if (Cliff(x, z, upper)) continue;
                (int X, int Z, bool Upper, Vector2I From, Vector2I To)[] neighbours = upper
                    ? [(x, z + 1, false, new(x, z + 1), new(x + 1, z + 1)), (x + 1, z, false, new(x + 1, z), new(x + 1, z + 1)), (x, z, false, new(x + 1, z), new(x, z + 1))]
                    : [(x, z - 1, true, new(x, z), new(x + 1, z)), (x - 1, z, true, new(x, z), new(x, z + 1)), (x, z, true, new(x + 1, z), new(x, z + 1))];
                if (!neighbours.Any(neighbour => Cliff(neighbour.X, neighbour.Z, neighbour.Upper))) continue;
                var corners = Corners(x, z, upper); var centre = (corners[0] + corners[1] + corners[2]) / 3;
                foreach (var neighbour in neighbours)
                {
                    if (!Cliff(neighbour.X, neighbour.Z, neighbour.Upper) || random.NextSingle() > .3f
                        || Corners(neighbour.X, neighbour.Z, neighbour.Upper).Average(corner => corner.Y) <= centre.Y) continue;
                    var onEdge = World(((Vector2)neighbour.From).Lerp(neighbour.To, random.NextSingle()));
                    var point = onEdge.Lerp(new Vector2(centre.X, centre.Z), .1f + random.NextSingle() * .35f);
                    if (terrain.OnRoad(point) || terrain.LiquidAt(point) is not null) continue;
                    var at = Ground(point);
                    Boulder(Chunk(at), at, 1.5f + 2.5f * random.NextSingle(), random, Tint());
                    boulders++;
                }
            }
        if (boulders == 0) return null;
        var root = new Node3D { Name = "Talus" };
        root.SetMeta(BoulderCountMeta, boulders);
        var material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 };
        foreach (var (key, builder) in chunks)
            root.AddChild(new MeshInstance3D { Name = $"Talus{key.X}_{key.Y}", Mesh = builder.Commit(), MaterialOverride = material });
        return root;
    }

    /// <summary>Flat-faced rock geometry gathered into one mesh: stacked rings of points closed by a top point.</summary>
    private sealed class RockBuilder
    {
        private readonly List<Vector3> _vertices = []; private readonly List<Vector3> _normals = []; private readonly List<Color> _colors = [];
        /// <summary>Sides joining each ring to the next, and a fan from the last ring to the top. Faces wind clockwise seen from
        /// outside, away from the core. Each face has one colour: the shade of the ring it rises to, from dark at the foot to light
        /// at the top, varied a little face by face.</summary>
        public void Rings(Vector3[][] rings, float[] shades, Vector3 top, Vector3 core, Color tint, Random random)
        {
            void Face(Vector3 a, Vector3 b, Vector3 c, float shade)
            {
                if ((b - a).Cross(c - a).Dot((a + b + c) / 3 - core) > 0) (b, c) = (c, b);
                var normal = (c - a).Cross(b - a).Normalized();
                shade *= .88f + random.NextSingle() * .12f;
                var color = new Color(tint.R * shade, tint.G * shade, tint.B * shade);
                _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
                _normals.Add(normal); _normals.Add(normal); _normals.Add(normal);
                _colors.Add(color); _colors.Add(color); _colors.Add(color);
            }
            var sides = rings[0].Length;
            for (var level = 0; level < rings.Length - 1; level++) for (var i = 0; i < sides; i++)
            {
                var next = (i + 1) % sides;
                Face(rings[level][i], rings[level + 1][i], rings[level][next], shades[level + 1]);
                Face(rings[level][next], rings[level + 1][i], rings[level + 1][next], shades[level + 1]);
            }
            for (var i = 0; i < sides; i++) Face(rings[^1][i], top, rings[^1][(i + 1) % sides], shades[^1]);
        }
        public ArrayMesh Commit()
        {
            var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _vertices.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }
    }

    /// <summary>A loose boulder of about this radius, half buried at the given point.</summary>
    private static void Boulder(RockBuilder builder, Vector3 at, float radius, Random random, Color tint)
    {
        var sides = random.Next(5, 8);
        var turn = random.NextSingle() * Mathf.Tau;
        (float Y, float Width)[] levels = [(-.5f, .85f), (.15f, 1), (.55f, .7f)];
        var rings = levels.Select(level => Enumerable.Range(0, sides).Select(i =>
        {
            var angle = turn + (i + (random.NextSingle() - .5f) * .5f) * Mathf.Tau / sides;
            var spread = level.Width * radius * (.75f + random.NextSingle() * .35f);
            return at + new Vector3(MathF.Cos(angle) * spread, (level.Y + (random.NextSingle() - .5f) * .15f) * radius, MathF.Sin(angle) * spread);
        }).ToArray()).ToArray();
        var top = at + new Vector3((random.NextSingle() - .5f) * .3f, .85f, (random.NextSingle() - .5f) * .3f) * radius;
        builder.Rings(rings, [.6f, .85f, 1], top, at, tint, random);
    }

    private static MeshInstance3D Grid(BattlefieldTerrain terrain, Palette palette)
    {
        Vector3 Ground(float x, float z) => new(x, terrain.HeightAt(new Vector2(x, z)), z);
        const float cell = BattlefieldTerrain.CellSize;
        var halfCells = (BattlefieldTerrain.GridSize - 1) / 2;
        var grid = new ImmediateMesh();
        grid.SurfaceBegin(Mesh.PrimitiveType.Lines, new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = palette.Grid with { A = .55f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha
        });
        for (var n = -halfCells; n <= halfCells; n += 8) for (var step = -halfCells; step < halfCells; step++)
        {
            float line = n * cell, from = step * cell, to = from + cell;
            foreach (var point in new[] { Ground(line, from), Ground(line, to), Ground(from, line), Ground(to, line) })
                grid.SurfaceAddVertex(point + Vector3.Up * .75f);
        }
        grid.SurfaceEnd();
        return new MeshInstance3D { Name = "Grid", Mesh = grid };
    }

    /// <summary>A flat surface over water, ice, lava or deep water. Lava glows; deep water is darker and opaque.</summary>
    private static MeshInstance3D Surface(BattlefieldTerrain terrain, TerrainPatch patch, Palette palette)
    {
        var opaque = patch.Kind is TerrainKind.Ice or TerrainKind.Lava or TerrainKind.DeepWater;
        var color = patch.Kind switch
        {
            TerrainKind.DeepWater => palette.Water.Darkened(.45f),
            TerrainKind.Water => palette.Water with { A = .82f },
            _ => palette.Water,
        };
        return new MeshInstance3D
        {
            Name = patch.Kind.ToString(),
            Position = new Vector3(patch.Center.X, terrain.HeightAt(patch.Center) + 1.5f, patch.Center.Y),
            Mesh = new CylinderMesh { TopRadius = patch.Radius, BottomRadius = patch.Radius, Height = .5f, RadialSegments = 48, Rings = 1 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = color, Roughness = patch.Kind == TerrainKind.Ice ? .2f : patch.Kind == TerrainKind.Lava ? .7f : .08f,
                Metallic = patch.Kind is TerrainKind.Water or TerrainKind.DeepWater ? .1f : 0,
                EmissionEnabled = patch.Kind == TerrainKind.Lava, Emission = palette.Water, EmissionEnergyMultiplier = 1.4f,
                Transparency = opaque ? BaseMaterial3D.TransparencyEnum.Disabled : BaseMaterial3D.TransparencyEnum.Alpha
            }
        };
    }

    /// <summary>One surface per lake, river or sea over the grid triangles it wets, at its own level: flat for lakes and the sea, falling
    /// with a river's course. The surface runs on under the banks, so the ground cuts the shoreline along its contour.
    /// Water darkens and turns opaque with depth; ice is opaque; lava glows.</summary>
    private static IEnumerable<MeshInstance3D> Liquids(BattlefieldTerrain terrain, Palette palette)
    {
        if (terrain.Liquids.Count == 0) yield break;
        var side = BattlefieldTerrain.GridSize; var half = (side - 1) / 2;
        var triangles = terrain.Liquids.Select(_ => new List<(int X, int Z)[]>()).ToArray();
        for (var z = 0; z < side - 1; z++) for (var x = 0; x < side - 1; x++)
            foreach (var triangle in new[] { new[] { (x, z), (x + 1, z), (x, z + 1) }, new[] { (x + 1, z + 1), (x, z + 1), (x + 1, z) } })
                if (triangle.Select(node => terrain.NodeBody(node.Item1, node.Item2)).FirstOrDefault(body => body >= 0, -1) is >= 0 and var owner)
                    triangles[owner].Add(triangle);
        var deepAt = terrain.Biome is Biome.Tropical or Biome.Archipelago ? BattlefieldTerrain.DeepWaterDepth : 16;
        for (var body = 0; body < terrain.Liquids.Count; body++)
        {
            var liquid = terrain.Liquids[body];
            if (triangles[body].Count == 0) continue;
            var tool = new SurfaceTool();
            tool.Begin(Mesh.PrimitiveType.Triangles);
            foreach (var triangle in triangles[body])
            {
                // A shore node shared with another body takes this body's level.
                var level = triangle.Where(node => terrain.NodeBody(node.X, node.Z) == body).Max(node => terrain.NodeSurface(node.X, node.Z));
                foreach (var (x, z) in triangle)
                {
                    var surface = terrain.NodeBody(x, z) == body || terrain.NodeBody(x, z) < 0 && !float.IsNaN(terrain.NodeSurface(x, z))
                        ? terrain.NodeSurface(x, z) : level;
                    if (float.IsNaN(surface)) surface = level;
                    var depth = Math.Clamp((surface - terrain.NodeHeight(x, z)) / deepAt, 0, 1);
                    var color = liquid.Kind == TerrainKind.Water
                        ? palette.Water.Lerp(palette.Water.Darkened(.45f), depth) with { A = Mathf.Lerp(.7f, .97f, depth) } : palette.Water;
                    tool.SetNormal(Vector3.Up); tool.SetColor(color);
                    tool.AddVertex(new((x - half) * BattlefieldTerrain.CellSize, surface + .25f, (z - half) * BattlefieldTerrain.CellSize));
                }
            }
            yield return new MeshInstance3D
            {
                Name = $"{liquid.Shape}{body}", Mesh = tool.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                    Transparency = liquid.Kind == TerrainKind.Water ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
                    Roughness = liquid.Kind == TerrainKind.Ice ? .2f : liquid.Kind == TerrainKind.Lava ? .7f : .08f,
                    Metallic = liquid.Kind == TerrainKind.Water ? .1f : 0,
                    EmissionEnabled = liquid.Kind == TerrainKind.Lava, Emission = palette.Water, EmissionEnergyMultiplier = 1.4f,
                },
            };
        }
    }

    /// <summary>Asphalt with a fine grain, and on roads yellow paint: a dashed centreline and a solid line near each edge. UV.x is metres
    /// across the road from its centreline, UV.y metres along it, and UV2.x the road's <see cref="BattlefieldTerrain.MarkingClearance"/>:
    /// paint shows only where that is positive, so lines stop at the paving of another road or a street.</summary>
    private const string AsphaltShader = """
        shader_type spatial;
        render_mode cull_disabled;
        uniform vec3 asphalt : source_color = vec3(0.2);
        uniform vec3 paint : source_color = vec3(0.88, 0.69, 0.16);
        uniform bool marked = true;
        uniform float edge_line = 9.4;
        uniform float line_width = 0.5;
        uniform float dash = 8.0;
        uniform float gap = 8.0;
        varying vec3 world_position;
        // Cells repeat every 289, keeping sin's argument small enough for a GPU's precision across the whole battlefield.
        float hash(vec2 p) { p = mod(p, 289.0); return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
        float noise(vec2 p)
        {
            vec2 i = floor(p); vec2 f = fract(p); vec2 u = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
        }
        // Coverage of a band of this width around distance zero, antialiased over a pixel.
        float band(float distance, float width)
        {
            float aa = max(fwidth(distance), 1e-4);
            return 1.0 - smoothstep(width * 0.5 - aa, width * 0.5 + aa, distance);
        }
        void vertex() { world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
        void fragment()
        {
            vec2 p = world_position.xz;
            // The finest grain fades out where a pixel spans more than it, so distant asphalt does not shimmer.
            float fine = 1.0 - clamp(length(fwidth(p)) * 1.5, 0.0, 1.0);
            float grain = mix(0.5, noise(p * 2.7), fine) * 0.45 + noise(p / 2.5) * 0.3 + noise(p / 45.0) * 0.25;
            vec3 color = asphalt * (0.8 + 0.4 * grain);
            float line = 0.0;
            if (marked)
            {
                float across = UV.x; float along = UV.y;
                float phase = mod(along, dash + gap);
                float on = band(abs(phase - dash * 0.5), dash);
                line = max(band(abs(abs(across) - edge_line), line_width), band(abs(across), line_width) * on);
                float clearance = UV2.x; float aa = max(fwidth(clearance), 1e-3);
                line *= smoothstep(-aa, aa, clearance);
            }
            ALBEDO = mix(color, paint * (0.85 + 0.2 * grain), line);
            ROUGHNESS = mix(0.93, 0.7, line);
        }
        """;
    /// <summary>Road markings, in metres: the edge lines' middles 3% of the road's width in from each edge, the lines' width, and the
    /// centreline's dashes and gaps.</summary>
    internal const float EdgeLineInset = BattlefieldTerrain.RoadWidth * .03f, LineWidth = .5f, DashLength = 8, DashGap = 8;
    /// <summary>How far a road sinks below the paving it ends on at a junction, and how far back from its end, so the road or street it
    /// meets is drawn over it and no ground shows between them. The sink fades out over half as far again.</summary>
    internal const float JunctionSink = .5f, JunctionReach = BattlefieldTerrain.RoadWidth;
    private static ShaderMaterial Paving(bool marked)
    {
        var material = new ShaderMaterial { Shader = new Shader { Code = AsphaltShader } };
        material.SetShaderParameter("marked", marked);
        material.SetShaderParameter("edge_line", BattlefieldTerrain.RoadWidth / 2 - EdgeLineInset);
        material.SetShaderParameter("line_width", LineWidth);
        material.SetShaderParameter("dash", DashLength);
        material.SetShaderParameter("gap", DashGap);
        return material;
    }

    /// <summary>Clearance between a road or street and the ground beneath, so depth imprecision never draws the ground over it.</summary>
    private const float PavingLift = 1;

    /// <summary>Each road as a ribbon draped over its bed, leaving its bridges to their decks. Vertices every 5 m along, at the edges,
    /// the edge lines, the quarter lines and the middle, stand clear of the highest ground around them, so the ground's triangles never
    /// rise through the ribbon between them. A road sinks under the paving it ends on (<see cref="JunctionSink"/>).</summary>
    private static MeshInstance3D Roads(BattlefieldTerrain terrain)
    {
        var tool = new SurfaceTool(); tool.Begin(Mesh.PrimitiveType.Triangles);
        var half = BattlefieldTerrain.RoadWidth / 2; var line = half - EdgeLineInset;
        float[] sides = [-half, -line, -half / 2, 0, half / 2, line, half];
        float Clear(Vector2 at) => new[] { Vector2.Zero, new(7, 0), new(-7, 0), new(0, 7), new(0, -7) }.Max(offset => terrain.HeightAt(at + offset)) + PavingLift;
        for (var r = 0; r < terrain.Roads.Count; r++)
        {
            // Midpoints between the 10 m samples: the markings' clearance is drawn finely enough to break lines at a junction's mouth.
            var samples = terrain.Roads[r].Course;
            var course = samples.SelectMany((point, i) => i == 0 ? [point] : new[] { (samples[i - 1] + point) / 2, point }).ToList();
            if (course.Count < 2) continue;
            var along = new float[course.Count];
            for (var i = 1; i < course.Count; i++) along[i] = along[i - 1] + course[i - 1].DistanceTo(course[i]);
            var (joinsStart, joinsEnd) = terrain.RoadJoins[r];
            float Sink(int i)
            {
                var fromJunction = Math.Min(joinsStart ? along[i] : float.PositiveInfinity, joinsEnd ? along[^1] - along[i] : float.PositiveInfinity);
                return JunctionSink * Math.Clamp((JunctionReach * 1.5f - fromJunction) / (JunctionReach * .5f), 0, 1);
            }
            (Vector3 Point, Vector2 Uv, float Clearance)[] Row(int i)
            {
                var tangent = (course[Math.Min(i + 1, course.Count - 1)] - course[Math.Max(i - 1, 0)]).Normalized();
                var sink = Sink(i);
                return sides.Select(side => (side, at: course[i] + tangent.Orthogonal() * side))
                    .Select(entry => (new Vector3(entry.at.X, Clear(entry.at) - sink, entry.at.Y), new Vector2(entry.side, along[i]), terrain.MarkingClearance(r, entry.at)))
                    .ToArray();
            }
            var previous = Row(0);
            for (var i = 0; i < course.Count - 1; i++)
            {
                var next = Row(i + 1);
                if (!terrain.OnDeck(course[i]) && !terrain.OnDeck(course[i + 1]))
                    for (var j = 0; j < sides.Length - 1; j++)
                        foreach (var corner in new[] { previous[j], previous[j + 1], next[j], previous[j + 1], next[j + 1], next[j] })
                        {
                            tool.SetNormal(Vector3.Up); tool.SetUV(corner.Uv); tool.SetUV2(new Vector2(corner.Clearance, 0)); tool.AddVertex(corner.Point);
                        }
                previous = next;
            }
        }
        return new MeshInstance3D { Name = "Roads", Mesh = tool.Commit(), MaterialOverride = Paving(marked: true), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    /// <summary>Settlement streets: narrower unmarked ribbons draped over the ground the same way, leaving their bridges to their decks.</summary>
    private static MeshInstance3D Streets(BattlefieldTerrain terrain)
    {
        var tool = new SurfaceTool(); tool.Begin(Mesh.PrimitiveType.Triangles);
        var half = BattlefieldTerrain.StreetWidth / 2;
        float[] sides = [-half, -half / 2, 0, half / 2, half];
        float Clear(Vector2 at) => new[] { Vector2.Zero, new(4, 0), new(-4, 0), new(0, 4), new(0, -4) }.Max(offset => terrain.HeightAt(at + offset)) + PavingLift;
        foreach (var street in terrain.Streets)
        {
            var course = street.Course;
            Vector3[] Row(int i)
            {
                var tangent = (course[Math.Min(i + 1, course.Count - 1)] - course[Math.Max(i - 1, 0)]).Normalized();
                return sides.Select(side => course[i] + tangent.Orthogonal() * side).Select(at => new Vector3(at.X, Clear(at), at.Y)).ToArray();
            }
            var previous = Row(0);
            for (var i = 0; i < course.Count - 1; i++)
            {
                var next = Row(i + 1);
                if (!terrain.OnDeck(course[i]) && !terrain.OnDeck(course[i + 1]))
                    for (var j = 0; j < sides.Length - 1; j++)
                        foreach (var corner in new[] { previous[j], previous[j + 1], next[j], previous[j + 1], next[j + 1], next[j] })
                        { tool.SetNormal(Vector3.Up); tool.AddVertex(corner); }
                previous = next;
            }
        }
        return new MeshInstance3D { Name = "Streets", Mesh = tool.Commit(), MaterialOverride = Paving(marked: false), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    /// <summary>A deck with low rails on piers; piers over lava are dark basalt.</summary>
    private static Node3D Bridge(BattlefieldTerrain terrain, TerrainBridge bridge, Palette palette)
    {
        var root = new Node3D();
        var from = new Vector3(bridge.From.X, bridge.FromHeight, bridge.From.Y); var to = new Vector3(bridge.To.X, bridge.ToHeight, bridge.To.Y);
        var along = (to - from).Normalized(); var across = along.Cross(Vector3.Up).Normalized(); var up = across.Cross(along).Normalized();
        var basis = new Basis(along, up, across);
        var concrete = new StandardMaterial3D { AlbedoColor = new Color("8a8780"), Roughness = .9f };
        var stone = bridge.Over == TerrainKind.Lava ? new StandardMaterial3D { AlbedoColor = palette.Rock.Darkened(.35f), Roughness = 1 } : concrete;
        void Box(Vector3 center, Vector3 size, Material material) => root.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size }, MaterialOverride = material, Transform = new Transform3D(basis, center),
        });
        var length = from.DistanceTo(to) + 2; var middle = (from + to) / 2;
        Box(middle - up * .8f, new(length, 1.6f, BattlefieldTerrain.DeckWidth), concrete);
        Box(middle + across * (BattlefieldTerrain.DeckWidth / 2 - .8f) + up * 1.2f, new(length, 2.4f, 1.6f), concrete);
        Box(middle - across * (BattlefieldTerrain.DeckWidth / 2 - .8f) + up * 1.2f, new(length, 2.4f, 1.6f), concrete);
        for (var at = 25f; at < bridge.Length - 15; at += 45)
        {
            var top = from.Lerp(to, at / bridge.Length) - up * 1.6f;
            var ground = terrain.GroundAt(new Vector2(top.X, top.Z)) - 2;
            if (top.Y - ground < 2) continue;
            foreach (var side in new[] { -1, 1 })
                root.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 3, BottomRadius = 3.6f, Height = top.Y - ground, RadialSegments = 10, Rings = 1 },
                    MaterialOverride = stone, Position = new Vector3(top.X, (top.Y + ground) / 2, top.Z) + across * side * (BattlefieldTerrain.DeckWidth / 2 - 8),
                });
        }
        return root;
    }

    /// <summary>A tree shape drawn in vegetation patches. Shapes are visual only: cover is the patch, not the trees.</summary>
    internal enum TreeModel { Spruce, Fir, SnowFir, Pine, YoungFir, Oak, Round, Poplar, Birch, Acacia, Palm, Kapok, Shrub, Cactus, Fungus, Bloat, Snag }

    /// <summary>The conifers, which make up every arctic forest.</summary>
    internal static bool IsConifer(TreeModel model) => model is TreeModel.Spruce or TreeModel.Fir or TreeModel.SnowFir or TreeModel.Pine or TreeModel.YoungFir;

    /// <summary>The tree shapes each biome's forests mix, with their relative weights. Recorded in docs/combat-design.md.</summary>
    internal static IReadOnlyList<(TreeModel Model, int Weight)> TreeMix(Biome? biome) => biome switch
    {
        Biome.Arctic => [(TreeModel.Spruce, 4), (TreeModel.Fir, 3), (TreeModel.SnowFir, 3), (TreeModel.Pine, 2), (TreeModel.YoungFir, 2)],
        Biome.Highlands => [(TreeModel.Spruce, 3), (TreeModel.Fir, 3), (TreeModel.Pine, 3), (TreeModel.YoungFir, 1), (TreeModel.Birch, 1)],
        Biome.Desert => [(TreeModel.Palm, 3), (TreeModel.Cactus, 3), (TreeModel.Acacia, 2), (TreeModel.Shrub, 2)],
        Biome.Tropical => [(TreeModel.Kapok, 3), (TreeModel.Palm, 3), (TreeModel.Round, 2), (TreeModel.Shrub, 1)],
        Biome.Grassland => [(TreeModel.Oak, 3), (TreeModel.Acacia, 2), (TreeModel.Poplar, 2), (TreeModel.Shrub, 2)],
        Biome.Archipelago => [(TreeModel.Palm, 4), (TreeModel.Round, 2), (TreeModel.Shrub, 2)],
        Biome.Toxic => [(TreeModel.Fungus, 4), (TreeModel.Bloat, 3), (TreeModel.Snag, 3)],
        Biome.Lunar or Biome.Volcanic => [(TreeModel.Snag, 1)],
        _ => [(TreeModel.Oak, 3), (TreeModel.Round, 3), (TreeModel.Poplar, 2), (TreeModel.Birch, 2), (TreeModel.Fir, 1)],
    };

    /// <summary>Metadata on each tree batch: the simulation's index of the tree each instance draws, in instance order.</summary>
    internal const string TreeIndicesMeta = "trees";
    /// <summary>Woods favour one tree shape over stands about this many metres across, blurred at their edges.</summary>
    private const float StandSize = 150;

    /// <summary>Every tree the simulation knows, in one batch per tree shape of the biome's mix; each batch records which tree each of its
    /// instances draws (<see cref="TreeIndicesMeta"/>). Each stand favours one shape, so woods read as stands. Size follows the tree's own
    /// scale; shape, turn, height and tint vary for looks only.</summary>
    private static Node3D Trees(BattlefieldTerrain terrain, Palette palette, Random random)
    {
        var mix = TreeMix(terrain.Biome);
        var weights = mix.Select(entry => entry.Weight).ToArray();
        var favoured = new Dictionary<Vector2I, int[]>();
        var placements = mix.ToDictionary(entry => entry.Model, _ => new List<(int Tree, Transform3D Transform, Color Tint)>());
        for (var index = 0; index < terrain.Trees.Count; index++)
        {
            var tree = terrain.Trees[index];
            var blurred = tree.Position + new Vector2(random.NextSingle() - .5f, random.NextSingle() - .5f) * StandSize * .6f;
            var stand = new Vector2I(Mathf.FloorToInt(blurred.X / StandSize), Mathf.FloorToInt(blurred.Y / StandSize));
            if (!favoured.TryGetValue(stand, out var standWeights))
            {
                var pick = Pick(weights, random);
                favoured[stand] = standWeights = weights.Select((weight, i) => i == pick ? weight * 3 : weight).ToArray();
            }
            var model = mix[Pick(standWeights, random)].Model;
            var scale = tree.Scale;
            var basis = Basis.Identity.Rotated(Vector3.Up, random.NextSingle() * Mathf.Tau).Scaled(new Vector3(scale, scale * (.85f + random.NextSingle() * .3f), scale));
            var tint = Colors.White.Lerp(new Color(.75f, .85f, .7f), random.NextSingle());
            placements[model].Add((index, new Transform3D(basis, new Vector3(tree.Position.X, terrain.HeightAt(tree.Position) - .5f, tree.Position.Y)), tint));
        }
        var root = new Node3D { Name = "Trees" };
        var materials = new Dictionary<(Color, bool), StandardMaterial3D>();
        foreach (var (model, trees) in placements.Where(entry => entry.Value.Count > 0))
        {
            var multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = TreeMesh(model, palette, materials), InstanceCount = trees.Count };
            for (var i = 0; i < trees.Count; i++) { multimesh.SetInstanceTransform(i, trees[i].Transform); multimesh.SetInstanceColor(i, trees[i].Tint); }
            var batch = new MultiMeshInstance3D { Name = model.ToString(), Multimesh = multimesh };
            batch.SetMeta(TreeIndicesMeta, trees.Select(tree => tree.Tree).ToArray());
            root.AddChild(batch);
        }
        return root;
    }

    /// <summary>A weighted random index.</summary>
    private static int Pick(int[] weights, Random random)
    {
        var roll = random.Next(weights.Sum());
        for (var i = 0; i < weights.Length; i++) if ((roll -= weights[i]) < 0) return i;
        return weights.Length - 1;
    }

    /// <summary>One tree shape, standing on its origin, coloured from the biome's foliage and trunk. Parts of one colour share a surface.
    /// Snow ignores the per-tree tint.</summary>
    internal static ArrayMesh TreeMesh(TreeModel model, Palette palette, Dictionary<(Color, bool), StandardMaterial3D> materials)
    {
        var parts = new List<(PrimitiveMesh Mesh, Transform3D Transform, Color Color, bool Tinted)>();
        void Part(PrimitiveMesh mesh, Vector3 at, Color color, Basis? basis = null, bool tinted = true) =>
            parts.Add((mesh, new Transform3D(basis ?? Basis.Identity, at), color, tinted));
        CylinderMesh Cylinder(float top, float bottom, float height, int sides = 8) => new() { TopRadius = top, BottomRadius = bottom, Height = height, RadialSegments = sides, Rings = 1 };
        SphereMesh Sphere(float radius, float height, int sides = 10) => new() { Radius = radius, Height = height, RadialSegments = sides, Rings = 5 };
        void Trunk(float height, float top, float bottom, Color? color = null) => Part(Cylinder(top, bottom, height, 6), new Vector3(0, height / 2, 0), color ?? palette.Trunk);
        // A limb of this length leaving its base at this height, yaw and lean from upright.
        void Limb(Vector3 from, float length, float yaw, float lean, float top, float bottom, Color color)
        {
            var basis = Basis.Identity.Rotated(Vector3.Forward, lean).Rotated(Vector3.Up, yaw);
            Part(Cylinder(top, bottom, length, 5), from + basis * new Vector3(0, length / 2, 0), color, basis);
        }
        var foliage = palette.Foliage;
        var snow = new Color("eef2f4");
        switch (model)
        {
            case TreeModel.Spruce:
                Trunk(5, .35f, .55f);
                var spruce = foliage.Lerp(new Color("23404a"), .3f);
                foreach (var (radius, height, at) in new[] { (3.4f, 6f, 5f), (2.7f, 5f, 8.5f), (2f, 4.5f, 11.5f), (1.2f, 4f, 14.5f) })
                    Part(Cylinder(0, radius, height), new Vector3(0, at, 0), spruce);
                break;
            case TreeModel.Fir:
                Trunk(6, .45f, .7f);
                Part(Cylinder(0, 4.2f, 8), new Vector3(0, 7, 0), foliage);
                Part(Cylinder(0, 3, 6), new Vector3(0, 11.5f, 0), foliage);
                break;
            case TreeModel.SnowFir:
                Trunk(4, .4f, .6f);
                foreach (var (radius, height, at) in new[] { (4f, 6.5f, 6.5f), (3.1f, 5.5f, 9.8f), (2.1f, 5f, 13f) })
                {
                    Part(Cylinder(0, radius, height), new Vector3(0, at, 0), foliage.Darkened(.1f));
                    // A cap a little proud of the tier's upper half, sharing its apex.
                    Part(Cylinder(0, radius * .47f * 1.06f, height * .47f), new Vector3(0, at + height / 2 + .12f - height * .235f, 0), snow, tinted: false);
                }
                break;
            case TreeModel.Pine:
                Trunk(12, .3f, .55f, palette.Trunk.Lightened(.15f));
                var pine = foliage.Darkened(.12f);
                Part(Sphere(3.8f, 3.4f), new Vector3(.8f, 12, 0), pine);
                Part(Sphere(3.3f, 3.2f), new Vector3(-1.2f, 14, .8f), pine);
                Part(Sphere(2.6f, 2.8f), new Vector3(.4f, 15.8f, -.6f), pine);
                break;
            case TreeModel.YoungFir:
                Trunk(2.5f, .3f, .4f);
                Part(Cylinder(0, 3, 7), new Vector3(0, 5, 0), foliage.Lightened(.08f));
                break;
            case TreeModel.Oak:
                Trunk(7, .6f, .95f);
                var oak = foliage.Darkened(.05f);
                Part(Sphere(4.5f, 7), new Vector3(0, 9, 0), oak);
                Part(Sphere(3.2f, 5), new Vector3(3, 7.8f, 1), oak);
                Part(Sphere(3, 5), new Vector3(-2.6f, 8.2f, -1.6f), oak);
                Part(Sphere(3, 5), new Vector3(.5f, 11, -2), oak);
                break;
            case TreeModel.Round:
                Trunk(6, .45f, .7f);
                Part(Sphere(4.8f, 8), new Vector3(0, 8.5f, 0), foliage);
                break;
            case TreeModel.Poplar:
                Trunk(4, .35f, .5f);
                Part(Sphere(2.4f, 14), new Vector3(0, 10, 0), foliage.Lerp(new Color("6a8a3a"), .25f));
                break;
            case TreeModel.Birch:
                Trunk(9, .25f, .4f, new Color("d8d4c8"));
                var birch = foliage.Lightened(.2f);
                Part(Sphere(3, 7), new Vector3(0, 9.5f, 0), birch);
                Part(Sphere(2.2f, 4.5f), new Vector3(1, 12.5f, .4f), birch);
                break;
            case TreeModel.Acacia:
            {
                Trunk(4, .4f, .55f);
                Limb(new Vector3(0, 3.8f, 0), 4.5f, 0, .5f, .2f, .35f, palette.Trunk);
                Limb(new Vector3(0, 3.8f, 0), 4.5f, Mathf.Pi, .45f, .2f, .35f, palette.Trunk);
                var acacia = foliage.Lerp(new Color("8a8a3a"), .35f);
                Part(Cylinder(5.5f, 4.5f, 1.6f, 10), new Vector3(0, 8.2f, 0), acacia);
                Part(Cylinder(3.5f, 3, 1.2f, 10), new Vector3(1.6f, 9.2f, 1), acacia);
                break;
            }
            case TreeModel.Palm:
            {
                // A trunk curving away from upright, crowned with drooping fronds.
                var top = Vector3.Zero;
                var lean = 0f;
                for (var segment = 0; segment < 4; segment++)
                {
                    lean += .1f;
                    var basis = Basis.Identity.Rotated(Vector3.Forward, lean);
                    var radius = .45f - segment * .04f;
                    Part(Cylinder(radius - .04f, radius, 3.3f, 6), top + basis * new Vector3(0, 1.6f, 0), palette.Trunk.Lightened(.1f), basis);
                    top += basis * new Vector3(0, 3.2f, 0);
                }
                var frond = foliage.Lightened(.08f);
                for (var leaf = 0; leaf < 9; leaf++)
                {
                    var yaw = leaf * Mathf.Tau / 9;
                    var inner = Basis.Identity.Rotated(Vector3.Back, -.35f).Rotated(Vector3.Up, yaw);
                    var outer = Basis.Identity.Rotated(Vector3.Back, -.95f).Rotated(Vector3.Up, yaw);
                    Part(new BoxMesh { Size = new Vector3(3.2f, .15f, 1.6f) }, top + inner * new Vector3(1.5f, 0, 0), frond, inner);
                    Part(new BoxMesh { Size = new Vector3(2.8f, .15f, 1.2f) }, top + inner * new Vector3(3, 0, 0) + outer * new Vector3(1.3f, 0, 0), frond, outer);
                }
                Part(Sphere(.8f, 1.4f, 6), top - new Vector3(0, .5f, 0), palette.Trunk.Darkened(.2f));
                break;
            }
            case TreeModel.Kapok:
                Trunk(14, .7f, 1.4f, palette.Trunk.Lightened(.2f));
                var canopy = foliage.Darkened(.08f);
                Part(Sphere(6, 3.5f, 12), new Vector3(0, 15, 0), canopy);
                Part(Sphere(4.5f, 3), new Vector3(2, 17.3f, -1), canopy);
                Part(Sphere(3.5f, 3), new Vector3(-2.5f, 16.6f, 2), canopy);
                break;
            case TreeModel.Shrub:
                var shrub = foliage.Darkened(.1f);
                Part(Sphere(2.6f, 3.6f, 8), new Vector3(0, 1.6f, 0), shrub);
                Part(Sphere(2, 2.8f, 8), new Vector3(1.8f, 1.2f, .6f), shrub);
                Part(Sphere(1.8f, 2.6f, 8), new Vector3(-1.4f, 1.3f, -1), shrub);
                break;
            case TreeModel.Cactus:
            {
                var green = foliage.Lerp(new Color("5a7a48"), .5f);
                void Column(Vector3 bottom, float height, float radius)
                {
                    Part(Cylinder(radius, radius, height), bottom + new Vector3(0, height / 2, 0), green);
                    Part(Sphere(radius, radius * 2, 8), bottom + new Vector3(0, height, 0), green);
                }
                Column(Vector3.Zero, 9, .9f);
                var across = Basis.Identity.Rotated(Vector3.Back, Mathf.Pi / 2);
                Part(Cylinder(.65f, .65f, 2), new Vector3(1.4f, 4.5f, 0), green, across);
                Column(new Vector3(2.3f, 4.5f, 0), 3.6f, .65f);
                Part(Cylinder(.55f, .55f, 1.8f), new Vector3(-1.3f, 5.8f, 0), green, across);
                Column(new Vector3(-2.1f, 5.8f, 0), 2.4f, .55f);
                break;
            }
            case TreeModel.Fungus:
            {
                var stalk = palette.Trunk.Lightened(.45f);
                var gills = foliage.Darkened(.35f);
                foreach (var (at, height, cap) in new[] { (Vector3.Zero, 8f, 5f), (new Vector3(3, 0, 1.5f), 5f, 2.6f) })
                {
                    Part(Cylinder(cap * .14f, cap * .22f, height, 6), at + new Vector3(0, height / 2, 0), stalk);
                    Part(new SphereMesh { Radius = cap, Height = cap * .6f, IsHemisphere = true, RadialSegments = 10, Rings = 4 }, at + new Vector3(0, height, 0), foliage);
                    Part(Cylinder(cap * .97f, cap * .97f, .3f, 10), at + new Vector3(0, height - .1f, 0), gills);
                }
                break;
            }
            case TreeModel.Bloat:
                Trunk(3, .5f, .8f);
                Part(Sphere(4, 7), new Vector3(0, 6.5f, 0), foliage);
                var pustule = foliage.Lerp(new Color("b8c84a"), .55f);
                Part(Sphere(1.5f, 3, 8), new Vector3(3.2f, 5.5f, 0), pustule);
                Part(Sphere(1.2f, 2.4f, 8), new Vector3(-1.8f, 8.4f, 2.4f), pustule);
                break;
            case TreeModel.Snag:
            {
                var dead = palette.Trunk.Darkened(.2f).Lerp(new Color("6a6560"), .3f);
                Trunk(12, .3f, .7f, dead);
                foreach (var (height, yaw, length) in new[] { (5.5f, 0f, 4f), (7.5f, 2.2f, 3.5f), (9.5f, 4.1f, 3f), (10.5f, 1f, 2.2f) })
                    Limb(new Vector3(0, height, 0), length, yaw, .8f, .1f, .25f, dead);
                break;
            }
        }
        var mesh = new ArrayMesh();
        foreach (var group in parts.GroupBy(part => (part.Color, part.Tinted)))
        {
            var tool = new SurfaceTool(); tool.Begin(Mesh.PrimitiveType.Triangles);
            foreach (var part in group) tool.AppendFrom(part.Mesh, 0, part.Transform);
            if (!materials.TryGetValue(group.Key, out var material))
                materials[group.Key] = material = new StandardMaterial3D { AlbedoColor = group.Key.Color, Roughness = 1, VertexColorUseAsAlbedo = group.Key.Tinted };
            tool.SetMaterial(material);
            tool.Commit(mesh);
        }
        return mesh;
    }

    /// <summary>A premade building drawn from its design's parts as one mesh, on a foundation reaching below the lowest ground under it.
    /// Its floor is the highest ground under its footprint, as the simulation has it.</summary>
    internal static Node3D Building(BattlefieldTerrain terrain, TerrainBuilding building)
    {
        var floor = terrain.BuildingFloor(building); var footing = terrain.BuildingFooting(building);
        // Godot turns +X toward −Z for a positive yaw; the simulation turns X toward +Z.
        var node = new Node3D { Position = new Vector3(building.Center.X, floor, building.Center.Y), Rotation = new Vector3(0, -building.Rotation, 0) };
        node.AddChild(new MeshInstance3D { Name = "Mesh", Mesh = BuildingMesh(building.Design, terrain.Biome, building.Variant, floor - footing) });
        return node;
    }

    /// <summary>A design's mesh in its own frame, the floor at zero, on foundations <paramref name="drop"/> metres deep plus a metre below ground.</summary>
    internal static ArrayMesh BuildingMesh(BuildingDesign design, Biome? biome, int variant, float drop)
    {
        var mesh = new PartMesh();
        var foundation = new Color("6e6a64").Darkened(.3f);
        foreach (var block in design.Blocks)
        {
            var size = new Vector3(block.HalfSize.X * 2 + .3f, drop + 1.2f, (block.Round ? block.HalfSize.X : block.HalfSize.Y) * 2 + .3f);
            var part = new BuildingPart(block.Round ? PartShape.Cylinder : PartShape.Box, new(block.Offset.X, -drop - 1, block.Offset.Y), size, Paint.Concrete, block.Yaw);
            mesh.Add(part, foundation, 0);
        }
        foreach (var part in design.Parts)
        {
            var bucket = part.Paint switch { Paint.Metal or Paint.Steel or Paint.Rust => 1, Paint.Glass => 2, Paint.Light => 3, _ => 0 };
            mesh.Add(part, BuildingColor(part.Paint, biome, variant), bucket);
        }
        return mesh.Commit();
    }

    private static readonly Lazy<StandardMaterial3D[]> BuildingMaterials = new(() =>
    [
        new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .9f },
        new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .45f, Metallic = .55f },
        new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .12f, Metallic = .3f },
        new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .5f, EmissionEnabled = true, Emission = new Color("ffd890"), EmissionEnergyMultiplier = 1.4f },
    ]);

    /// <summary>Colours by paint: walls, roofs and accents vary with the building's variant from its biome's choices. The battlefield's
    /// sun and ambient light together brighten lit surfaces well past their albedo, so paints are darkened to read as their colour.</summary>
    internal static Color BuildingColor(Paint paint, Biome? biome, int variant)
    {
        var color = PaintColor(paint, biome, variant);
        return paint == Mech.Paint.Light ? color : color.Darkened(.45f);
    }
    private static Color PaintColor(Paint paint, Biome? biome, int variant)
    {
        Color Choose(string[] options, int shift) => new(options[(variant >> shift) % options.Length]);
        return paint switch
        {
            Paint.Wall => Choose(biome switch
            {
                Biome.Grassland => ["e8e2d4", "d8cbb0", "c9b79a", "b9b4a6", "e0d6b8"],
                Biome.Highlands => ["d9d4c6", "c2bcae", "b6aea0", "e4e0d6"],
                Biome.Desert => ["c8a97a", "d2b48c", "bf9a6a", "e0c9a0", "b88a5e"],
                Biome.Arctic => ["d27a2c", "b8352c", "d9b23a", "3e6e8e", "c9ccce"],
                Biome.Lunar => ["d8dadb", "c0c4c8", "e8e8e4", "b4b8bc"],
                Biome.Tropical => ["e8d9b5", "9bc4b0", "e3b38f", "f0e0c0", "c9d6a4"],
                Biome.Archipelago => ["f0ede4", "8fb3c9", "e8d48a", "d98c7a", "c8dccf"],
                Biome.Volcanic => ["7a7672", "5c5a58", "8a8580", "6e625a"],
                Biome.Toxic => ["c8ccc4", "a9b29a", "d0d4c8", "b4b8a4"],
                _ => ["d8cbb0", "e6e0d2", "cfc08f", "b8b4aa", "a86c56", "9fb0b8", "c9b79a"],
            }, 0),
            Paint.Roof => Choose(biome switch
            {
                Biome.Grassland => ["6b6b68", "8e3a2c", "5a4636", "4a4a48"],
                Biome.Highlands => ["4a4e52", "55585a", "3d4144"],
                Biome.Desert => ["b08f60", "a07a4e"],
                Biome.Arctic => ["e6eaec", "d0d6da"],
                Biome.Lunar => ["c0c4c8", "9aa0a6"],
                Biome.Tropical => ["8a5a3a", "6e4a30", "4f6e5a"],
                Biome.Archipelago => ["2f5f8a", "8e3a2c", "3f6a5a", "5a5a58"],
                Biome.Volcanic => ["3e3c3a", "4a4440"],
                Biome.Toxic => ["8d9298", "6e7478"],
                _ => ["7a3b2e", "4a4a48", "5a4636", "3f5048", "8a4a32"],
            }, 5),
            Paint.Accent => Choose(biome switch
            {
                Biome.Desert => ["3b6e8f", "8a4b2a", "2f6a5a"],
                Biome.Arctic => ["2c2f33", "d9b23a"],
                Biome.Lunar => ["d9b13a", "3a6ea8"],
                Biome.Tropical => ["2f7a6a", "c0603a", "3f5f9a"],
                Biome.Archipelago => ["2f6f9f", "c03a3a", "2f8a6a"],
                Biome.Volcanic => ["e0742a", "c0a020"],
                Biome.Toxic => ["d9b13a", "5a9a3a"],
                _ => ["3f5f7a", "7a3b2e", "2f5a3a", "5a3a5e", "c9a227"],
            }, 10),
            Paint.Trim => new("ece6da"),
            Paint.Stone => new(biome == Biome.Highlands ? "8d877c" : "9a9488"),
            Paint.Wood => new("7a5a3c"),
            Paint.Concrete => new("a3a19a"),
            Paint.Metal => new("8b8f93"),
            Paint.Steel => new("c9ccce"),
            Paint.Dark => new("2a2a2c"),
            Paint.Glass => new("2c3a46"),
            Paint.Light => new("ffe2a0"),
            Paint.Red => new("a8322c"),
            Paint.White => new("e8e6e0"),
            Paint.Thatch => new("b39a5a"),
            Paint.Turf => new("5f7040"),
            Paint.Rust => new("8a4b2c"),
            _ => new("dfe3e6"),
        };
    }

    /// <summary>Builds building parts into one mesh, a surface per material: matte, metal, glass and lit.</summary>
    private sealed class PartMesh
    {
        private readonly SurfaceTool?[] _tools = new SurfaceTool?[4];
        private SurfaceTool _tool = null!;
        private Color _color;
        private Func<Vector3, Vector3> _place = point => point, _turn = normal => normal;

        public void Add(BuildingPart part, Color color, int bucket)
        {
            _tool = _tools[bucket] ??= Begin();
            _color = color;
            var (cos, sin) = (MathF.Cos(part.Yaw), MathF.Sin(part.Yaw));
            _turn = v => new Vector3(v.X * cos - v.Z * sin, v.Y, v.X * sin + v.Z * cos);
            _place = v => _turn(v) + part.Base;
            float x = part.Size.X / 2, y = part.Size.Y, z = part.Size.Z / 2;
            var centre = new Vector3(0, y / 2, 0);
            switch (part.Shape)
            {
                case PartShape.Box:
                    Face(centre, new(-x, 0, -z), new(x, 0, -z), new(x, y, -z), new(-x, y, -z));
                    Face(centre, new(-x, 0, z), new(x, 0, z), new(x, y, z), new(-x, y, z));
                    Face(centre, new(-x, 0, -z), new(-x, 0, z), new(-x, y, z), new(-x, y, -z));
                    Face(centre, new(x, 0, -z), new(x, 0, z), new(x, y, z), new(x, y, -z));
                    Face(centre, new(-x, y, -z), new(x, y, -z), new(x, y, z), new(-x, y, z));
                    Face(centre, new(-x, 0, -z), new(x, 0, -z), new(x, 0, z), new(-x, 0, z));
                    break;
                case PartShape.Gable:
                    centre = new(0, y / 3, 0);
                    Face(centre, new(-x, 0, -z), new(x, 0, -z), new(x, y, 0), new(-x, y, 0));
                    Face(centre, new(-x, 0, z), new(x, 0, z), new(x, y, 0), new(-x, y, 0));
                    Face(centre, new(-x, 0, -z), new(-x, 0, z), new(-x, y, 0));
                    Face(centre, new(x, 0, -z), new(x, 0, z), new(x, y, 0));
                    Face(centre, new(-x, 0, -z), new(x, 0, -z), new(x, 0, z), new(-x, 0, z));
                    break;
                case PartShape.Shed:
                    centre = new(0, y / 3, z / 3);
                    Face(centre, new(-x, 0, -z), new(x, 0, -z), new(x, y, z), new(-x, y, z));
                    Face(centre, new(-x, 0, z), new(x, 0, z), new(x, y, z), new(-x, y, z));
                    Face(centre, new(-x, 0, -z), new(-x, 0, z), new(-x, y, z));
                    Face(centre, new(x, 0, -z), new(x, 0, z), new(x, y, z));
                    Face(centre, new(-x, 0, -z), new(x, 0, -z), new(x, 0, z), new(-x, 0, z));
                    break;
                case PartShape.Hip:
                {
                    centre = new(0, y / 4, 0);
                    // The ridge runs along the longer side, or shrinks to a point over a square.
                    var (rx, rz) = x >= z ? (x - z, 0f) : (0f, z - x);
                    Vector3 a = new(-x, 0, -z), b = new(x, 0, -z), c = new(x, 0, z), d = new(-x, 0, z), r1 = new(-rx, y, -rz), r2 = new(rx, y, rz);
                    if (x >= z) { Face(centre, a, b, r2, r1); Face(centre, d, c, r2, r1); Face(centre, a, d, r1); Face(centre, b, c, r2); }
                    else { Face(centre, a, d, r2, r1); Face(centre, b, c, r2, r1); Face(centre, a, b, r1); Face(centre, d, c, r2); }
                    Face(centre, a, b, c, d);
                    break;
                }
                case PartShape.Cylinder:
                {
                    var segments = Math.Max(x, z) > 3 ? 24 : 14;
                    var top = Math.Max(part.Taper, 0);
                    var rise = (1 - top) * Math.Max(x, z) / Math.Max(y, .01f);
                    for (var i = 0; i < segments; i++)
                    {
                        float a0 = i * MathF.Tau / segments, a1 = (i + 1) * MathF.Tau / segments;
                        Vector3 Rim(float angle, float scale, float height) => new(MathF.Cos(angle) * x * scale, height, MathF.Sin(angle) * z * scale);
                        Vector3 Normal(float angle) => new Vector3(MathF.Cos(angle), rise, MathF.Sin(angle)).Normalized();
                        Smooth((Rim(a0, 1, 0), Normal(a0)), (Rim(a1, 1, 0), Normal(a1)), (Rim(a1, top, y), Normal(a1)), (Rim(a0, top, y), Normal(a0)));
                        if (top > 0) Face(centre, new(0, y, 0), Rim(a0, top, y), Rim(a1, top, y));
                    }
                    break;
                }
                case PartShape.Dome or PartShape.Sphere:
                {
                    var sphere = part.Shape == PartShape.Sphere;
                    var radiusY = sphere ? y / 2 : y; var middle = sphere ? y / 2 : 0;
                    const int segments = 20, rings = 8;
                    var from = sphere ? -rings : 0;
                    (Vector3, Vector3) Point(int ring, int segment)
                    {
                        float phi = ring * MathF.PI / 2 / rings, theta = segment * MathF.Tau / segments;
                        var position = new Vector3(MathF.Cos(phi) * MathF.Cos(theta) * x, middle + MathF.Sin(phi) * radiusY, MathF.Cos(phi) * MathF.Sin(theta) * z);
                        var normal = new Vector3(MathF.Cos(phi) * MathF.Cos(theta) / Math.Max(x, .01f), MathF.Sin(phi) / Math.Max(radiusY, .01f), MathF.Cos(phi) * MathF.Sin(theta) / Math.Max(z, .01f)).Normalized();
                        return (position, normal);
                    }
                    for (var ring = from; ring < rings; ring++) for (var segment = 0; segment < segments; segment++)
                        Smooth(Point(ring, segment), Point(ring, segment + 1), Point(ring + 1, segment + 1), Point(ring + 1, segment));
                    break;
                }
                case PartShape.Vault or PartShape.Tube:
                {
                    var tube = part.Shape == PartShape.Tube;
                    var radiusY = tube ? y / 2 : y; var middle = tube ? y / 2 : 0;
                    var segments = tube ? 20 : 12; var sweep = tube ? MathF.Tau : MathF.PI;
                    (Vector3, Vector3) Point(float along, int segment)
                    {
                        var angle = segment * sweep / segments;
                        return (new Vector3(along, middle + MathF.Sin(angle) * radiusY, MathF.Cos(angle) * z),
                            new Vector3(0, MathF.Sin(angle) / Math.Max(radiusY, .01f), MathF.Cos(angle) / Math.Max(z, .01f)).Normalized());
                    }
                    for (var segment = 0; segment < segments; segment++)
                    {
                        Smooth(Point(-x, segment), Point(x, segment), Point(x, segment + 1), Point(-x, segment + 1));
                        foreach (var end in new[] { -x, x })
                            Face(new(0, middle, 0), new(end, middle, 0), Point(end, segment).Item1, Point(end, segment + 1).Item1);
                    }
                    break;
                }
            }
        }

        /// <summary>A flat convex face, lit facing away from the shape's centre.</summary>
        private void Face(Vector3 centre, params Vector3[] corners)
        {
            var normal = (corners[1] - corners[0]).Cross(corners[2] - corners[0]);
            if (normal.LengthSquared() < 1e-10f && corners.Length > 3) normal = (corners[2] - corners[0]).Cross(corners[3] - corners[0]);
            if (normal.LengthSquared() < 1e-10f) return;
            var middle = corners.Aggregate(Vector3.Zero, (sum, corner) => sum + corner) / corners.Length;
            normal = normal.Normalized() * (normal.Dot(middle - centre) < 0 ? -1 : 1);
            for (var i = 1; i < corners.Length - 1; i++) Triangle((corners[0], normal), (corners[i], normal), (corners[i + 1], normal));
        }
        /// <summary>A quad with a normal at each corner, for curved surfaces.</summary>
        private void Smooth((Vector3, Vector3) a, (Vector3, Vector3) b, (Vector3, Vector3) c, (Vector3, Vector3) d)
        {
            Triangle(a, b, c); Triangle(a, c, d);
        }
        /// <summary>Godot's front faces wind clockwise, seen from the side their normals face.</summary>
        private void Triangle((Vector3 Point, Vector3 Normal) a, (Vector3 Point, Vector3 Normal) b, (Vector3 Point, Vector3 Normal) c)
        {
            var face = (b.Point - a.Point).Cross(c.Point - a.Point);
            if (face.LengthSquared() < 1e-12f) return;
            if (face.Dot(a.Normal + b.Normal + c.Normal) > 0) (b, c) = (c, b);
            foreach (var (point, normal) in new[] { a, b, c })
            {
                _tool.SetColor(_color); _tool.SetNormal(_turn(normal)); _tool.AddVertex(_place(point));
            }
        }
        private static SurfaceTool Begin()
        {
            var tool = new SurfaceTool(); tool.Begin(Mesh.PrimitiveType.Triangles);
            return tool;
        }
        public ArrayMesh Commit()
        {
            var mesh = new ArrayMesh();
            for (var bucket = 0; bucket < _tools.Length; bucket++)
            {
                if (_tools[bucket] is not { } tool) continue;
                tool.Commit(mesh);
                mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, BuildingMaterials.Value[bucket]);
            }
            return mesh;
        }
    }
}
