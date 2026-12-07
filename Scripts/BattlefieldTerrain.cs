using Godot;
using System.Buffers;

namespace Mech;

public enum TerrainKind { Rock, Vegetation, Water, Ice, Lava, DeepWater }
public sealed record TerrainPatch(TerrainKind Kind, Vector2 Center, float Radius, float Height = 0);
public sealed record TerrainHill(Vector2 Center, float Radius, float Height);
public enum BuildingStyle { House, Barn, Block, Silo, Tank, Mast, Dome, Module, Stack }
/// <summary>A solid building. Rectangular footprints are rotated by Rotation radians from the X axis toward Z;
/// round footprints use HalfSize.X as their radius. Height is above the ground at Center.</summary>
public sealed record TerrainBuilding(BuildingStyle Style, int Cluster, Vector2 Center, Vector2 HalfSize, float Rotation, float Height)
{
    public bool Round => IsRound(Style);
    public static bool IsRound(BuildingStyle style) => style is BuildingStyle.Silo or BuildingStyle.Tank or BuildingStyle.Mast or BuildingStyle.Dome or BuildingStyle.Stack;
}

/// <summary>Immutable terrain shared by simulation, navigation, rendering and picking. X/Y are ground X/Z.</summary>
public sealed partial class BattlefieldTerrain
{
    /// <summary>Metres between heightfield and navigation grid points.</summary>
    public const float CellSize = 15;
    private const int HalfCells = (int)(CombatRules.ArenaHalfSize / CellSize);
    public const int GridSize = HalfCells * 2 + 1;
    public const float MaxSlope = .65f;
    /// <summary>Detection and firing height above the ground: 1.5 model units.</summary>
    public const float EyeHeight = 1.5f * CombatRules.MetresPerModelUnit;
    public const float WaterSpeed = .5f;
    /// <summary>Clear width between neighbouring buildings of a cluster, and the lot each building stands on.</summary>
    public const float StreetWidth = 30, BuildingLot = 25;
    public int Seed { get; }
    /// <summary>The generated biome; hand-built test terrain has none and therefore no climate.</summary>
    public Biome? Biome { get; }
    public IReadOnlyList<TerrainPatch> Patches { get; }
    public IReadOnlyList<TerrainHill> Hills { get; }
    public IReadOnlyList<TerrainBuilding> Buildings { get; }
    /// <summary>Generated lakes, rivers and sea. Hand-built test terrain uses liquid patches instead.</summary>
    public IReadOnlyList<LiquidBody> Liquids { get; }
    private readonly float[] _heights = new float[GridSize * GridSize];
    private readonly bool[] _walkable = new bool[GridSize * GridSize];
    private readonly int[] _components = new int[GridSize * GridSize];
    /// <summary>Each heightfield triangle too steep for any mech: two per grid cell, the lower then the upper.</summary>
    private readonly bool[] _steep;
    private readonly record struct NavigationEdge(int Node, float Cost);
    private readonly record struct FiringCandidate(int Node, float Cost) : IComparable<FiringCandidate>
    {
        public int CompareTo(FiringCandidate other)
        {
            var cost = Cost.CompareTo(other.Cost);
            return cost != 0 ? cost : Node.CompareTo(other.Node);
        }
    }
    /// <summary>A rock or building: a vertical prism from Bottom to Top over a circle or rotated rectangle.</summary>
    private readonly record struct Solid(Vector2 Center, Vector2 HalfSize, float Cos, float Sin, bool Round, float Bottom, float Top)
    {
        public Vector2 Local(Vector2 point)
        {
            var offset = point - Center;
            return new(offset.X * Cos + offset.Y * Sin, -offset.X * Sin + offset.Y * Cos);
        }
        public bool Contains(Vector2 point, float margin)
        {
            if (Round) return point.DistanceTo(Center) < HalfSize.X + margin;
            var local = Local(point);
            return Math.Abs(local.X) < HalfSize.X + margin && Math.Abs(local.Y) < HalfSize.Y + margin;
        }
        public float Reach => Round ? HalfSize.X : HalfSize.Length();
    }
    private const float SolidCellSize = 240;
    private const int SolidCells = (int)(CombatRules.ArenaHalfSize * 2 / SolidCellSize) + 1;
    private readonly List<NavigationEdge>[] _neighbors;
    private readonly bool _flat;
    private readonly Solid[] _solids;
    /// <summary>Lava and deep water: flat, open to sight and fire, but no mech may stand in them.</summary>
    private readonly TerrainPatch[] _barriers;
    /// <summary>Solids near each coarse cell, for point queries: every solid within its reach plus mech clearance.</summary>
    private readonly int[][] _solidCells;
    public static BattlefieldTerrain Flat { get; } = new(0, [], []);

    /// <param name="trees">Hand-built trees. A hand-built vegetation patch becomes a <see cref="Grove"/> of trees.</param>
    /// <param name="plant">Generates the trees once the ground, liquids, roads, rocks and buildings are in place.</param>
    internal BattlefieldTerrain(int seed, IEnumerable<TerrainPatch> patches, IEnumerable<TerrainHill> hills,
        IEnumerable<TerrainBuilding>? buildings = null, Biome? biome = null, float[]? relief = null, LiquidMap? liquids = null, RoadMap? roads = null,
        IEnumerable<TerrainTree>? trees = null, Func<BattlefieldTerrain, IEnumerable<TerrainTree>>? plant = null)
    {
        var allPatches = patches.ToArray();
        Seed = seed; Biome = biome; Patches = Array.AsReadOnly(allPatches.Where(patch => patch.Kind != TerrainKind.Vegetation).ToArray());
        Hills = Array.AsReadOnly(hills.ToArray());
        Buildings = Array.AsReadOnly((buildings ?? []).ToArray());
        Liquids = Array.AsReadOnly(liquids?.Bodies ?? []);
        Roads = Array.AsReadOnly(roads?.Roads ?? []); Bridges = Array.AsReadOnly(roads?.Bridges ?? []); Streets = roads?.Streets ?? [];
        _flat = Patches.Count == 0 && Hills.Count == 0 && Buildings.Count == 0 && relief is null;
        for (var z = 0; z < GridSize; z++) for (var x = 0; x < GridSize; x++)
        {
            var point = new Vector2(x - HalfCells, z - HalfCells) * CellSize;
            _heights[Index(x, z)] = (relief?[Index(x, z)] ?? 0) + Hills.Sum(hill => point.DistanceTo(hill.Center) >= hill.Radius ? 0
                : hill.Height * (1 + MathF.Cos(MathF.PI * point.DistanceTo(hill.Center) / hill.Radius)) * .5f);
        }
        // Water and ice are flat at the level of their centre, with gently blended banks. Each point follows only
        // its nearest-flattening patch, so neighbouring banks never tilt another surface.
        var flats = Patches.Where(patch => IsFlat(patch.Kind))
            .Select(patch => (Patch: patch, Level: _heights[Node(patch.Center)])).ToArray();
        if (flats.Length > 0)
            for (var index = 0; index < _heights.Length; index++)
            {
                var blend = 1f; var level = 0f;
                foreach (var (patch, patchLevel) in flats)
                {
                    var weight = Mathf.SmoothStep(0, 1, Math.Clamp((Point(index).DistanceTo(patch.Center) - patch.Radius - 30) / 90, 0, 1));
                    if (weight < blend) { blend = weight; level = patchLevel; }
                }
                _heights[index] = Mathf.Lerp(level, _heights[index], blend);
            }
        if (liquids is not null) (_liquidKind, _liquidSurface, _liquidBody, _hazardNear, _deepDepth) = LiquidGrid(liquids, _heights);
        _ice = _liquidKind?.Contains((sbyte)TerrainKind.Ice) == true;
        if (roads is not null) (_road, _decks, _deckNear) = RoadGrid(roads);
        _steep = SteepTriangles();
        _solids = Patches.Where(patch => patch.Kind == TerrainKind.Rock)
            .Select(rock => new Solid(rock.Center, new(rock.Radius, rock.Radius), 1, 0, true,
                Math.Min(-15, HeightAt(rock.Center) - 15), HeightAt(rock.Center) + rock.Height))
            .Concat(Buildings.Select(building => new Solid(building.Center, building.HalfSize, MathF.Cos(building.Rotation),
                MathF.Sin(building.Rotation), building.Round, Math.Min(-15, HeightAt(building.Center) - 15), HeightAt(building.Center) + building.Height)))
            .ToArray();
        _barriers = Patches.Where(patch => patch.Kind is TerrainKind.Lava or TerrainKind.DeepWater).ToArray();
        _solidCells = new int[SolidCells * SolidCells][];
        var cells = Enumerable.Range(0, _solidCells.Length).Select(_ => new List<int>()).ToArray();
        for (var i = 0; i < _solids.Length; i++)
        {
            var reach = _solids[i].Reach + CombatRules.UnitRadius + 1.5f;
            var (minX, minZ) = SolidCell(_solids[i].Center - new Vector2(reach, reach));
            var (maxX, maxZ) = SolidCell(_solids[i].Center + new Vector2(reach, reach));
            for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++) cells[z * SolidCells + x].Add(i);
        }
        for (var i = 0; i < cells.Length; i++) _solidCells[i] = cells[i].ToArray();
        // Walkable navigation points first, which marks the ledges no route reaches; trees then keep off those as off any cliff.
        Parallel.For(0, GridSize, z => { for (var x = 0; x < GridSize; x++) _walkable[Index(x, z)] = Passable(Point(Index(x, z))); });
        FillLedges();
        IndexTrees((trees ?? []).Concat(allPatches.Where(patch => patch.Kind == TerrainKind.Vegetation).SelectMany(patch => Grove(patch.Center, patch.Radius)))
            .Concat(plant?.Invoke(this) ?? []));
        _neighbors = Enumerable.Range(0, _heights.Length).Select(_ => new List<NavigationEdge>(8)).ToArray();
        // Terrain never changes: evaluate traversal speeds once instead of for every A* expansion. Rows run in
        // parallel: every check only reads the finished heights and solids, and each row writes its own nodes. Routes favour
        // clearings: the trees standing when the battle begins make a point dearer to reach.
        var speeds = new float[_heights.Length];
        Parallel.For(0, GridSize, z =>
        {
            for (var x = 0; x < GridSize; x++)
            {
                var index = Index(x, z);
                if (_walkable[index]) speeds[index] = SpeedFactor(Point(index)) / (1 + TreePathCost * TreesWithin(Point(index), TreePathReach));
            }
        });
        // Each pair of neighbouring nodes is tested once, in one direction, and gives the edge both ways. Edges are kept
        // in the order of a dz-then-dx scan around each node, so A* breaks ties as it always has. Only interior nodes
        // have edges. Every pair owns its two slots, so rows run in parallel and the result never depends on timing.
        var slots = new NavigationEdge?[_heights.Length * 8];
        static int Slot(int dx, int dz) { var slot = (dz + 1) * 3 + dx + 1; return slot > 4 ? slot - 1 : slot; }
        static bool Interior(int x, int z) => x > 0 && z > 0 && x < GridSize - 1 && z < GridSize - 1;
        foreach (var (dx, dz) in new[] { (1, 0), (-1, 1), (0, 1), (1, 1) })
            Parallel.For(0, GridSize, z =>
            {
                for (var x = 0; x < GridSize; x++)
                {
                    int nextX = x + dx, nextZ = z + dz;
                    if (nextX < 0 || nextX >= GridSize || nextZ >= GridSize) continue;
                    int index = Index(x, z), next = Index(nextX, nextZ);
                    bool inner = Interior(x, z), nextInner = Interior(nextX, nextZ);
                    if ((!inner && !nextInner) || !_walkable[index] || !_walkable[next] || !CanTraverseBetweenWalkable(Point(index), Point(next))) continue;
                    var distance = Point(index).DistanceTo(Point(next));
                    if (inner) slots[index * 8 + Slot(dx, dz)] = new(next, distance / speeds[next]);
                    if (nextInner) slots[next * 8 + Slot(-dx, -dz)] = new(index, distance / speeds[index]);
                }
            });
        for (var index = 0; index < _heights.Length; index++)
            for (var slot = 0; slot < 8; slot++) if (slots[index * 8 + slot] is { } edge) _neighbors[index].Add(edge);
        BridgeEdges();
        var component = 0;
        for (var index = 0; index < _heights.Length; index++)
        {
            if (!_walkable[index] || _components[index] != 0) continue;
            var open = new Queue<int>(); open.Enqueue(index); _components[index] = ++component;
            while (open.TryDequeue(out var current)) foreach (var edge in _neighbors[current])
                if (_components[edge.Node] == 0) { _components[edge.Node] = component; open.Enqueue(edge.Node); }
        }
    }
    private static (int X, int Z) SolidCell(Vector2 point) =>
        (Math.Clamp((int)((point.X + CombatRules.ArenaHalfSize) / SolidCellSize), 0, SolidCells - 1),
         Math.Clamp((int)((point.Y + CombatRules.ArenaHalfSize) / SolidCellSize), 0, SolidCells - 1));
    private int[] SolidsNear(Vector2 point) { var (x, z) = SolidCell(point); return _solidCells[z * SolidCells + x]; }

    /// <summary>Rock counts and sizes per biome; recorded in docs/combat-tuning.md. Rock radii and heights are authored at the old
    /// 15-metre model unit and scale with the mechs (<see cref="CombatRules.BodyScale"/>). Liquids follow <see cref="LakeRules"/> and
    /// <see cref="RiverRules"/>, and trees <see cref="ForestRules"/>.</summary>
    private sealed record PatchRule(TerrainKind Kind, int Count, float MinRadius, float MaxRadius, float MinHeight = 0, float MaxHeight = 0);
    private static PatchRule[] PatchRules(Biome biome) => biome switch
    {
        Mech.Biome.Arctic => [new(TerrainKind.Rock, 56, 39, 90, 90, 180)],
        Mech.Biome.Lunar => [new(TerrainKind.Rock, 84, 24, 60, 30, 100)],
        Mech.Biome.Highlands => [new(TerrainKind.Rock, 64, 39, 90, 90, 180)],
        Mech.Biome.Desert => [new(TerrainKind.Rock, 48, 45, 110, 60, 200)],
        Mech.Biome.Tropical => [new(TerrainKind.Rock, 24, 39, 90, 90, 180)],
        Mech.Biome.Grassland => [new(TerrainKind.Rock, 16, 39, 90, 60, 140)],
        Mech.Biome.Archipelago => [new(TerrainKind.Rock, 20, 39, 90, 90, 180)],
        Mech.Biome.Volcanic => [new(TerrainKind.Rock, 64, 39, 90, 90, 180)],
        Mech.Biome.Toxic => [new(TerrainKind.Rock, 40, 39, 90, 90, 180)],
        _ => [new(TerrainKind.Rock, 40, 39, 90, 90, 180)],
    };
    /// <summary>The rock, vegetation and liquid kinds a biome's battlefields carry.</summary>
    public static IReadOnlyList<TerrainKind> Kinds(Biome biome) => PatchRules(biome).Select(rule => rule.Kind)
        .Concat(Forested(biome) ? [TerrainKind.Vegetation] : [])
        .Concat(LakeRules(biome).Select(rule => rule.Kind)).Concat(RiverRules(biome).Select(rule => rule.Kind))
        .Concat(biome == Mech.Biome.Archipelago ? [TerrainKind.Water, TerrainKind.DeepWater] : []).Distinct().ToArray();
    /// <summary>Kinds levelled flat at their centre's height when hand-built as patches; generated liquids are lakes, rivers and sea.</summary>
    public static bool IsFlat(TerrainKind kind) => kind is TerrainKind.Water or TerrainKind.Ice or TerrainKind.Lava or TerrainKind.DeepWater;
    public const int MinClusters = 1, MaxClusters = 6, MinBuildings = 15, MaxBuildings = 50;

    /// <summary>A circle of ground that generation keeps clear and connected, such as a patrol point.</summary>
    public readonly record struct Clearing(Vector2 Center, float Radius);
    /// <summary>A settlement generation must build, centred here with this many buildings, such as a Take and Hold's objective. It is
    /// cluster 0, on its own levelled pad, and the streets around it stay connected to the rest of the battlefield.</summary>
    public readonly record struct ObjectiveSettlement(Vector2 Center, int Buildings);
    /// <summary>The radius a settlement of this many buildings covers: half its street grid's diagonal and a margin.</summary>
    public static float SettlementRadius(int buildings)
    {
        var columns = (int)MathF.Ceiling(MathF.Sqrt(buildings)); var rows = (int)MathF.Ceiling(buildings / (float)columns);
        return (new Vector2(columns, rows) * (StreetWidth + BuildingLot) / 2).Length() + 60;
    }

    /// <summary>Generates a battlefield whose drop zones lie on <paramref name="dropEdge"/> and the edge opposite. With
    /// <paramref name="objective"/> the central rendezvous gives way to that settlement.</summary>
    public static BattlefieldTerrain Generate(int seed, Biome biome = Mech.Biome.Valley, IReadOnlyList<Clearing>? clearings = null,
        ArenaEdge dropEdge = ArenaEdge.South, ObjectiveSettlement? objective = null)
    {
        var random = new Random(seed);
        // Coordinates turned so the drop zones lie south and north.
        var across = dropEdge is ArenaEdge.East or ArenaEdge.West;
        Vector2 Turned(Vector2 point) => across ? new(point.Y, point.X) : point;
        // A clear band across the middle of each drop zone and a central rendezvous remain clear for every force size, and so do
        // any requested clearings.
        float Standard(Vector2 point) => Math.Min(objective is null ? point.Length() - 60 : float.MaxValue, new[] { CombatRules.DeploymentDepth, -CombatRules.DeploymentDepth }
            .Min(z => new Vector2(Math.Max(0, Math.Abs(Turned(point).X) - CombatRules.DeploymentSpacing * 1.5f - 90),
                Math.Max(0, Math.Abs(Turned(point).Y - z) - 150)).Length()));
        // Lakes, ice and lava keep out of both drop zones.
        bool OutOfDropZones(Vector2 point, float radius) => Math.Abs(Turned(point).Y) + radius <= CombatRules.ArenaHalfSize - CombatRules.DropZoneDepth;
        float ClearDistance(Vector2 point) => clearings is null || clearings.Count == 0 ? Standard(point)
            : Math.Min(Standard(point), clearings.Min(clearing => point.DistanceTo(clearing.Center) - clearing.Radius));
        bool Clear(Vector2 point, float radius) => ClearDistance(point) > radius;
        Vector2 Place(float radius)
        {
            for (var attempt = 0; attempt < 500; attempt++)
            {
                var placementLimit = CombatRules.ArenaHalfSize - 300;
                var point = new Vector2((random.NextSingle() * 2 - 1) * placementLimit, (random.NextSingle() * 2 - 1) * placementLimit);
                if (Clear(point, radius)) return point;
            }
            return new Vector2(CombatRules.ArenaHalfSize * .625f, 0);
        }
        float Between(float min, float max) => min + random.NextSingle() * (max - min);
        var starts = Enumerable.Range(-3, 7).Select(index => index * CombatRules.DeploymentSpacing / 2)
            .SelectMany(x => new[] { Turned(new Vector2(x, CombatRules.DeploymentDepth)), Turned(new Vector2(x, -CombatRules.DeploymentDepth)) })
            .Concat(objective is null ? new[] { Vector2.Zero } : Array.Empty<Vector2>()).Concat(clearings?.Select(clearing => clearing.Center) ?? []).ToArray();
        // Retry complete candidates instead of silently accepting disconnected spawn areas.
        for (var attempt = 0; attempt < 64; attempt++)
        {
            var cones = new List<(Vector2 Center, float Radius)>();
            var relief = Relief(biome, random, Place, Between, cones);
            for (var index = 0; index < relief.Length; index++)
                relief[index] *= Mathf.SmoothStep(0, 1, Math.Clamp(ClearDistance(Point(index)) / 400, 0, 1));
            var clusters = new List<(Vector2 Center, float Radius)>();
            var streets = new List<Vector2>();
            // Archipelago settlements stand on dry land above the sea.
            var land = biome == Mech.Biome.Archipelago ? SeaLevel + 5 : float.NegativeInfinity;
            var pads = new List<StreetGrid>();
            var buildings = Settlements(biome, random, relief, clusters, Place, Between, objective, streets, land, pads);
            if (buildings is null) continue;
            var plan = GenerateLiquids(biome, random, relief, new LiquidSite(ClearDistance, OutOfDropZones, clusters, objective is not null,
                Place, Between, cones, [.. starts, .. streets]));
            if (plan is null) continue;
            // Lots a river runs through stay empty.
            buildings.RemoveAll(plan.Floods);
            if (buildings.Count < MinBuildings) continue;
            var roads = GenerateRoads(random, relief, pads, plan);
            // Island settlements are joined by bridges first; sand bars join what is still cut off.
            if (biome == Mech.Biome.Archipelago)
            {
                var decks = roads.Map.Bridges.Select(bridge => (bridge.From, bridge.To)).ToArray();
                SandBars(relief, [.. starts, .. streets], index => decks.Any(deck => SegmentDistance(Point(index), deck.From, deck.To) <= DeckWidth / 2));
            }
            // Steep hillsides break into escarpments last, so the slopes down to the clear areas break too, while the clear areas,
            // settlements, liquid and roads keep the ground they were planned on: roads become passes through the cliffs.
            Escarpments(biome, relief, unchecked(seed * 977 + attempt), point => Mathf.SmoothStep(0, 1, Math.Clamp(Math.Min(
                Math.Min((ClearDistance(point) - 30) / 90, (roads.Distance(point) - 20) / 60),
                Math.Min((plan.DryDistance(point) - 30) / 90, clusters.Min(cluster => (point.DistanceTo(cluster.Center) - cluster.Radius) / 90))), 0, 1)));
            var patches = new List<TerrainPatch>();
            bool Free(Vector2 point, float radius) => patches.All(patch => patch.Center.DistanceTo(point) >= patch.Radius + radius + 30)
                && clusters.All(cluster => cluster.Center.DistanceTo(point) >= cluster.Radius + radius + 150) && plan.DryDistance(point) >= radius + 30;
            // Rocks never stand on roads.
            foreach (var rule in PatchRules(biome))
            {
                // Lunar boulders gather in fields; other features scatter.
                var fields = rule.Kind == TerrainKind.Rock && biome == Mech.Biome.Lunar
                    ? Enumerable.Range(0, 12).Select(_ => Place(300)).ToArray() : null;
                const float clearance = 60;
                for (var i = 0; i < rule.Count; i++)
                {
                    var scale = CombatRules.BodyScale;
                    var radius = Between(rule.MinRadius, rule.MaxRadius) * scale;
                    Vector2 point = default;
                    var tries = 0;
                    bool Fits() => Free(point, radius) && Clear(point, radius + clearance) && roads.Distance(point) >= radius + RoadClearance;
                    do
                    {
                        point = fields is null ? Place(radius + clearance)
                            : fields[i % fields.Length] + Vector2.FromAngle(random.NextSingle() * MathF.Tau) * (random.NextSingle() * 300);
                        tries++;
                    }
                    while (tries < 500 && !Fits());
                    if (!Fits()) continue;
                    patches.Add(new(rule.Kind, point, radius, rule.MaxHeight > 0 ? Between(rule.MinHeight, rule.MaxHeight) * scale : 0));
                }
            }
            // Trees grow wherever the forest's density field puts them, up to a few metres from liquid.
            var forestSeed = unchecked(seed * 31 + attempt);
            var terrain = new BattlefieldTerrain(seed, patches, [], buildings, biome, relief, plan.Map, roads.Map,
                plant: field => field.PlantForest(biome, forestSeed, point => plan.DryDistance(point) >= TreeShore));
            var component = terrain.Component(starts[0]);
            if (component != 0 && starts.All(point => terrain.Passable(point) && terrain.Component(point) == component)
                && (objective is null || streets.Any(point => terrain.Passable(point) && terrain.Component(point) == component))
                && PatchRules(biome).All(rule => patches.Any(patch => patch.Kind == rule.Kind)) && (!Forested(biome) || terrain.Trees.Count > 0)
                && LakeRules(biome).All(rule => plan.Map.Bodies.Any(body => body.Shape == LiquidShape.Lake && body.Kind == rule.Kind))
                && roads.Map.Roads.Length > 0) return terrain;
        }
        throw new InvalidOperationException("Could not generate a connected battlefield.");
    }

    /// <summary>Grid heights before patches and settlements, shaped per biome; recorded in docs/combat-tuning.md.</summary>
    private static float[] Relief(Biome biome, Random random, Func<float, Vector2> place, Func<float, float, float> between,
        List<(Vector2 Center, float Radius)> cones)
    {
        var noiseSeed = random.Next(); var detailSeed = random.Next();
        // A second large-scale field, derived rather than drawn so existing biomes keep their random sequence.
        var shapeSeed = noiseSeed ^ 0x5BD1E995;
        var relief = new float[GridSize * GridSize];
        for (var index = 0; index < relief.Length; index++)
        {
            var point = Point(index);
            relief[index] = biome switch
            {
                Mech.Biome.Arctic => 270 * MathF.Pow(Ridged(noiseSeed, point / 1200, 3), 2.4f) + 10 * Fbm(detailSeed, point / 420, 2),
                Mech.Biome.Lunar => 45 * Fbm(noiseSeed, point / 1800, 3) + 6 * Fbm(detailSeed, point / 360, 2),
                Mech.Biome.Highlands => 300 * Mathf.SmoothStep(.3f, .85f, Fbm(noiseSeed, point / 1600, 3))
                    + 90 * MathF.Pow(Ridged(shapeSeed, point / 800, 3), 3) + 10 * Fbm(detailSeed, point / 420, 2),
                // Dunes: ridges stretched across the X axis over gently rolling sand.
                Mech.Biome.Desert => 70 * Fbm(shapeSeed, point / 2200, 2) + 22 * MathF.Pow(Ridged(noiseSeed, new Vector2(point.X / 650, point.Y / 260), 2), 2)
                    + 4 * Fbm(detailSeed, point / 300, 2),
                Mech.Biome.Tropical => 170 * Mathf.SmoothStep(.3f, .8f, Fbm(noiseSeed, point / 1000, 3)) + 12 * Fbm(detailSeed, point / 300, 2),
                Mech.Biome.Grassland => 60 * Fbm(noiseSeed, point / 2400, 3) + 4 * Fbm(detailSeed, point / 420, 2),
                // Island interiors rise from shores that fall away into a deep sea floor.
                Mech.Biome.Archipelago => 150 * Mathf.SmoothStep(.45f, .8f, Fbm(noiseSeed, point / 1100, 3))
                    - 45 * Mathf.SmoothStep(.45f, .2f, Fbm(noiseSeed, point / 1100, 3)) + 6 * Fbm(detailSeed, point / 420, 2),
                Mech.Biome.Volcanic => 60 * Ridged(noiseSeed, point / 900, 3) + 8 * Fbm(detailSeed, point / 300, 2),
                Mech.Biome.Toxic => 140 * Mathf.SmoothStep(.35f, .75f, Fbm(noiseSeed, point / 1200, 3)) + 40 * Ridged(shapeSeed, point / 500, 2)
                    + 6 * Fbm(detailSeed, point / 300, 2),
                _ => 230 * Mathf.SmoothStep(.38f, .8f, Fbm(noiseSeed, point / 1400, 3)) + 8 * Fbm(detailSeed, point / 420, 2),
            };
        }
        if (biome == Mech.Biome.Volcanic)
            for (var i = 0; i < 5; i++)
            {
                // Volcanic cones with a sunken caldera at the summit.
                var radius = between(350, 650); var center = place(radius + 120);
                var height = radius * .35f; var caldera = .22f;
                cones.Add((center, radius));
                for (var index = 0; index < relief.Length; index++)
                {
                    var d = Point(index).DistanceTo(center) / radius;
                    if (d >= 1) continue;
                    var cone = height * MathF.Pow(1 - Math.Max(d, caldera), 1.4f);
                    relief[index] += d < caldera ? cone - height * .25f * (1 - d / caldera) * (1 - d / caldera) : cone;
                }
            }
        if (biome == Mech.Biome.Archipelago)
        {
            // Shift the relief so the sea covers SeaShare of the battlefield.
            var shore = relief.Order().ElementAt((int)(relief.Length * SeaShare));
            for (var index = 0; index < relief.Length; index++) relief[index] += SeaLevel - shore;
        }
        if (biome != Mech.Biome.Lunar) return relief;
        for (var i = 0; i < 40; i++)
        {
            // Many small craters and a few large ones, each a bowl with a raised rim.
            var radius = 60 + 420 * MathF.Pow(random.NextSingle(), 3);
            var center = place(radius * 1.6f + 120);
            var depth = radius * between(.15f, .3f); var rim = radius * .06f;
            for (var index = 0; index < relief.Length; index++)
            {
                var d = Point(index).DistanceTo(center) / radius;
                if (d > 2.2f) continue;
                relief[index] += d < 1 ? -depth + (depth + rim) * MathF.Pow(d, 2.4f) : rim * MathF.Exp(-3 * ((d - 1) / .4f) * ((d - 1) / .4f));
            }
        }
        return relief;
    }

    /// <summary>How a biome's steep hillsides break into escarpments: the height of each step, and the slope (rise over run, measured
    /// across 60 m) at which terracing begins and is complete; recorded in docs/combat-tuning.md. Biomes without a rule keep smooth
    /// slopes.</summary>
    private sealed record EscarpmentRule(float Step, float From, float To);
    private static EscarpmentRule? Escarpment(Biome biome) => biome switch
    {
        Mech.Biome.Highlands => new(60, .18f, .26f),
        Mech.Biome.Arctic => new(55, .18f, .26f),
        Mech.Biome.Valley => new(50, .2f, .28f),
        Mech.Biome.Tropical => new(45, .2f, .28f),
        Mech.Biome.Toxic => new(40, .2f, .28f),
        Mech.Biome.Archipelago => new(30, .2f, .28f),
        _ => null,
    };
    /// <summary>Of each step, the share of its height kept as a gentle rise across the ledge; the rest falls in the scarp.</summary>
    private const float LedgeRise = .2f;
    /// <summary>Of each step's run, the share the scarp takes: the drop is packed into this, the ledge is the rest.</summary>
    private const float ScarpShare = .25f;
    /// <summary>Steep hillsides break into escarpments, like layered basalt: near-level ledges between scarps too steep to climb. A
    /// broad noise mask leaves about half of the moderate ones smooth, so hills keep ramps between their ledges; the steepest always break. The step levels drift slowly
    /// across the battlefield, so layers aren't at one height everywhere. The seed derives from the battlefield's, so every other
    /// feature's random sequence is unchanged.</summary>
    /// <param name="keep">How fully each point may break, from 0 (its ground stays as planned) to 1.</param>
    private static void Escarpments(Biome biome, float[] relief, int seed, Func<Vector2, float> keep)
    {
        if (Escarpment(biome) is not { } rule) return;
        var maskSeed = seed ^ 0x2F6B1C3D; var driftSeed = seed ^ 0x61C88647;
        var source = (float[])relief.Clone();
        Parallel.For(2, GridSize - 2, z =>
        {
            for (var x = 2; x < GridSize - 2; x++)
            {
                var index = Index(x, z); var point = Point(index);
                var slope = new Vector2(source[Index(x + 2, z)] - source[Index(x - 2, z)], source[Index(x, z + 2)] - source[Index(x, z - 2)]).Length() / (4 * CellSize);
                var mask = Mathf.SmoothStep(rule.From, rule.To, slope) * Math.Max(Mathf.SmoothStep(.44f, .5f, Fbm(maskSeed, point / 900, 2)), Mathf.SmoothStep(.5f, .7f, slope));
                if (mask <= 0 || (mask *= keep(point)) <= 0) continue;
                var drift = rule.Step * Fbm(driftSeed, point / 1800, 2);
                var steps = (source[index] + drift) / rule.Step; var level = MathF.Floor(steps); var within = steps - level;
                var shaped = LedgeRise * within + (1 - LedgeRise) * Mathf.SmoothStep(1 - ScarpShare, 1, within);
                relief[index] = Mathf.Lerp(source[index], (level + shaped) * rule.Step - drift, mask);
            }
        });
    }

    /// <summary>Building clusters on levelled pads, the objective settlement first when there is one; null when the clusters do not
    /// fit. Points on the street around the objective settlement are added to <paramref name="streets"/>.</summary>
    private static List<TerrainBuilding>? Settlements(Biome biome, Random random, float[] relief, List<(Vector2 Center, float Radius)> placed,
        Func<float, Vector2> place, Func<float, float, float> between, ObjectiveSettlement? objective, List<Vector2> streets, float land, List<StreetGrid> pads)
    {
        var clusterCount = MinClusters + random.Next(MaxClusters - MinClusters + 1);
        var total = MinBuildings + random.Next(MaxBuildings - MinBuildings + 1);
        var weights = Enumerable.Range(0, clusterCount).Select(_ => .5f + random.NextSingle()).ToArray();
        var sizes = weights.Select(weight => Math.Max(1, (int)(total * weight / weights.Sum()))).ToArray();
        for (var i = 0; sizes.Sum() < total; i = (i + 1) % clusterCount) sizes[i]++;
        for (var i = 0; sizes.Sum() > total; i = (i + 1) % clusterCount) if (sizes[i] > 1) sizes[i]--;
        const float pitch = StreetWidth + BuildingLot;
        var buildings = new List<TerrainBuilding>();
        var fixedClusters = objective is null ? 0 : 1;
        for (var cluster = 0; cluster < clusterCount + fixedClusters; cluster++)
        {
            var objectiveCluster = cluster < fixedClusters;
            var count = objectiveCluster ? objective!.Value.Buildings : sizes[cluster - fixedClusters];
            var columns = (int)MathF.Ceiling(MathF.Sqrt(count)); var rows = (int)MathF.Ceiling(count / (float)columns);
            var half = new Vector2(columns, rows) * pitch / 2;
            var radius = half.Length() + 60;
            Vector2 center = default; var fits = false;
            if (objectiveCluster) { center = objective!.Value.Center; fits = true; }
            for (var tries = 0; tries < 200 && !fits; tries++)
            {
                center = place(radius + 120);
                fits = Math.Max(Math.Abs(center.X), Math.Abs(center.Y)) <= CombatRules.ArenaHalfSize - radius - 60
                    && placed.All(other => other.Center.DistanceTo(center) >= other.Radius + radius + 120) && relief[Node(center)] >= land;
            }
            if (!fits) return null;
            placed.Add((center, radius));
            var rotation = random.NextSingle() * MathF.PI;
            var cos = MathF.Cos(rotation); var sin = MathF.Sin(rotation);
            Vector2 World(Vector2 local) => center + new Vector2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos);
            // The objective's outer street, on all four sides of its pad.
            if (objectiveCluster)
                streets.AddRange(new[] { new Vector2(-half.X - StreetWidth / 2, 0), new Vector2(half.X + StreetWidth / 2, 0),
                    new Vector2(0, -half.Y - StreetWidth / 2), new Vector2(0, half.Y + StreetWidth / 2) }.Select(World));
            // Level the pad to its centre's height, blending back into the surrounding relief.
            var level = Math.Max(relief[Node(center)], land);
            pads.Add(new(center, half, rotation, level));
            for (var index = 0; index < relief.Length; index++)
            {
                var offset = Point(index) - center;
                var local = new Vector2(offset.X * cos + offset.Y * sin, -offset.X * sin + offset.Y * cos);
                var outside = new Vector2(Math.Max(0, Math.Abs(local.X) - half.X - StreetWidth / 2), Math.Max(0, Math.Abs(local.Y) - half.Y - StreetWidth / 2)).Length();
                relief[index] = Mathf.Lerp(level, relief[index], Mathf.SmoothStep(0, 1, Math.Clamp(outside / 150, 0, 1)));
            }
            var lots = Enumerable.Range(0, columns * rows).OrderBy(_ => random.Next()).Take(count).Order();
            var town = count >= 10;
            foreach (var lot in lots)
            {
                var lotCenter = new Vector2((lot % columns + .5f) * pitch - half.X, (lot / columns + .5f) * pitch - half.Y);
                var (style, size, height) = BuildingShape(biome, town, random, between);
                // Shapes are authored at the old 15-metre model unit and scale with the mechs.
                size *= CombatRules.BodyScale; height *= CombatRules.BodyScale;
                var extent = TerrainBuilding.IsRound(style) ? new Vector2(size.X, size.X) : size;
                // Turning a rectangle a quarter keeps the street grid while varying the layout.
                var quarter = random.Next(2) == 1;
                var footprint = quarter ? new Vector2(extent.Y, extent.X) : extent;
                var slack = new Vector2(BuildingLot / 2, BuildingLot / 2) - footprint;
                var jitter = new Vector2(Math.Max(0, slack.X) * (random.NextSingle() * 2 - 1), Math.Max(0, slack.Y) * (random.NextSingle() * 2 - 1));
                buildings.Add(new(style, cluster, World(lotCenter + jitter), extent, rotation + (quarter ? MathF.PI / 2 : 0), height));
            }
        }
        return buildings;
    }
    private static (BuildingStyle Style, Vector2 HalfSize, float Height) BuildingShape(Biome biome, bool town, Random random,
        Func<float, float, float> between)
    {
        var roll = random.NextSingle();
        return biome switch
        {
            Mech.Biome.Arctic => roll < .6f ? (BuildingStyle.Block, new(between(10, 20), between(8, 14)), between(15, 25))
                : roll < .9f ? (BuildingStyle.Tank, new(between(9, 14), 0), between(15, 24))
                : (BuildingStyle.Mast, new(4, 0), between(45, 60)),
            Mech.Biome.Lunar => roll < .45f ? Dome(between(14, 22)) : Module(),
            Mech.Biome.Highlands => roll < .5f ? House()
                : roll < .85f ? (BuildingStyle.Block, new(between(10, 18), between(8, 14)), between(15, 30))
                : (BuildingStyle.Mast, new(4, 0), between(45, 60)),
            Mech.Biome.Desert => roll < .55f ? (BuildingStyle.Block, new(between(10, 20), between(10, 18)), between(15, 25))
                : roll < .85f ? (BuildingStyle.Tank, new(between(8, 12), 0), between(15, 22)) : Dome(between(12, 18)),
            Mech.Biome.Tropical when town => roll < .5f ? (BuildingStyle.Block, new(between(12, 20), between(12, 20)), between(20, 45)) : House(),
            Mech.Biome.Tropical => roll < .6f ? House() : Barn(),
            Mech.Biome.Grassland => roll < .3f ? House() : roll < .6f ? Barn() : (BuildingStyle.Silo, new(between(7, 9), 0), between(30, 45)),
            Mech.Biome.Archipelago when town => roll < .5f ? (BuildingStyle.Block, new(between(12, 20), between(12, 20)), between(20, 45)) : House(),
            Mech.Biome.Archipelago => roll < .7f ? House() : (BuildingStyle.Tank, new(between(9, 14), 0), between(15, 24)),
            Mech.Biome.Volcanic => roll < .5f ? (BuildingStyle.Block, new(between(12, 22), between(10, 16)), between(18, 30))
                : roll < .8f ? (BuildingStyle.Tank, new(between(9, 14), 0), between(15, 24))
                : (BuildingStyle.Stack, new(between(8, 12), 0), between(45, 60)),
            Mech.Biome.Toxic => roll < .35f ? Dome(between(14, 22)) : roll < .75f ? Module() : (BuildingStyle.Tank, new(between(9, 14), 0), between(15, 24)),
            _ when town => roll < .6f ? (BuildingStyle.Block, new(between(12, 22), between(12, 22)), between(25, 60)) : House(),
            _ => roll < .4f ? House() : roll < .8f ? Barn() : (BuildingStyle.Silo, new(between(7, 9), 0), between(30, 45)),
        };
        static (BuildingStyle, Vector2, float) Dome(float radius) => (BuildingStyle.Dome, new(radius, 0), Math.Max(15, radius));
        (BuildingStyle, Vector2, float) House() => (BuildingStyle.House, new(between(9, 12), between(7, 10)), between(15, 20));
        (BuildingStyle, Vector2, float) Barn() => (BuildingStyle.Barn, new(between(14, 22), between(10, 14)), between(20, 28));
        (BuildingStyle, Vector2, float) Module() => (BuildingStyle.Module, new(between(8, 10), between(15, 22)), 15);
    }

    // Seeded value noise: engine-free, so generation stays reproducible in unit tests.
    private static float Lattice(int seed, int x, int y)
    {
        unchecked
        {
            var hash = (uint)seed * 0x9E3779B1u ^ (uint)x * 0x85EBCA77u ^ (uint)y * 0xC2B2AE3Du;
            hash ^= hash >> 15; hash *= 0x2C1B3C6Du; hash ^= hash >> 12; hash *= 0x297A2D39u; hash ^= hash >> 15;
            return hash / (float)uint.MaxValue;
        }
    }
    private static float ValueNoise(int seed, Vector2 point)
    {
        var x = MathF.Floor(point.X); var y = MathF.Floor(point.Y); var ix = (int)x; var iy = (int)y;
        static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
        var u = Fade(point.X - x); var v = Fade(point.Y - y);
        return Mathf.Lerp(Mathf.Lerp(Lattice(seed, ix, iy), Lattice(seed, ix + 1, iy), u),
            Mathf.Lerp(Lattice(seed, ix, iy + 1), Lattice(seed, ix + 1, iy + 1), u), v);
    }
    private static float Fbm(int seed, Vector2 point, int octaves)
    {
        float sum = 0, amplitude = 1, total = 0;
        for (var octave = 0; octave < octaves; octave++)
        {
            sum += ValueNoise(seed + octave * 7919, point) * amplitude; total += amplitude;
            amplitude *= .5f; point = Octave(point);
        }
        return sum / total;
    }
    // Rotating and offsetting each octave hides the lattice's axis-aligned grain.
    private static Vector2 Octave(Vector2 point) => new Vector2(point.X * .8f - point.Y * .6f, point.X * .6f + point.Y * .8f) * 2.03f + new Vector2(17.3f, 41.9f);
    private static float Ridged(int seed, Vector2 point, int octaves)
    {
        float sum = 0, amplitude = 1, total = 0;
        for (var octave = 0; octave < octaves; octave++)
        {
            sum += (1 - Math.Abs(ValueNoise(seed + octave * 7919, point) * 2 - 1)) * amplitude; total += amplitude;
            amplitude *= .5f; point = Octave(point);
        }
        return sum / total;
    }

    private static int Index(int x, int z) => z * GridSize + x;
    private static Vector2 Point(int index) => new Vector2(index % GridSize - HalfCells, index / GridSize - HalfCells) * CellSize;
    private static int Node(Vector2 point) => Index(Math.Clamp((int)MathF.Round(point.X / CellSize + HalfCells), 1, GridSize - 2), Math.Clamp((int)MathF.Round(point.Y / CellSize + HalfCells), 1, GridSize - 2));
    /// <summary>The surface a mech stands on: the ground, a bridge deck where one spans it, or the top of the ice over a frozen lake or river.</summary>
    public float HeightAt(Vector2 point)
    {
        var below = BelowLiquidAt(point);
        return _ice && IceTop(point, below) is { } ice ? ice : below;
    }
    /// <summary>The ground, or a bridge deck where one spans it: what lies under any liquid.</summary>
    private float BelowLiquidAt(Vector2 point)
    {
        var ground = GroundAt(point);
        return _decks.Length > 0 && DeckHeight(point) is { } deck ? Math.Max(ground, deck) : ground;
    }
    /// <summary>The ground itself, beneath any bridge.</summary>
    public float GroundAt(Vector2 point)
    {
        if (_flat) return 0;
        var x = Math.Clamp(point.X / CellSize + HalfCells, 0, GridSize - 1); var z = Math.Clamp(point.Y / CellSize + HalfCells, 0, GridSize - 1);
        var ix = Math.Min((int)x, GridSize - 2); var iz = Math.Min((int)z, GridSize - 2); var u = x - ix; var v = z - iz;
        var a = _heights[Index(ix, iz)]; var b = _heights[Index(ix + 1, iz)];
        var c = _heights[Index(ix, iz + 1)]; var d = _heights[Index(ix + 1, iz + 1)];
        return u + v <= 1 ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1 - u) + (b - d) * (1 - v);
    }
    /// <summary>Ground slope from height differences a quarter cell either side, so it mostly follows one heightfield triangle.</summary>
    public float SlopeAt(Vector2 point)
    {
        const float reach = CellSize / 4;
        var dx = HeightAt(point + new Vector2(reach, 0)) - HeightAt(point - new Vector2(reach, 0));
        var dz = HeightAt(point + new Vector2(0, reach)) - HeightAt(point - new Vector2(0, reach));
        return new Vector2(dx, dz).Length() / (2 * reach);
    }
    public bool Contains(TerrainKind kind, Vector2 point) => Patches.Any(patch => patch.Kind == kind && point.DistanceSquaredTo(patch.Center) <= patch.Radius * patch.Radius)
        || IsFlat(kind) && LiquidAt(point)?.Kind == kind;
    public bool Passable(Vector2 point)
    {
        if (CombatRules.Clamp(point).DistanceSquaredTo(point) > 1e-8f) return false;
        if (DeckFooting(point) is { } footing) return footing;
        foreach (var solid in SolidsNear(point))
            if (_solids[solid].Contains(point, CombatRules.UnitRadius + 1.5f)) return false;
        foreach (var barrier in _barriers)
            if (point.DistanceSquaredTo(barrier.Center) < (barrier.Radius + CombatRules.UnitRadius) * (barrier.Radius + CombatRules.UnitRadius)) return false;
        if (InLiquidBarrier(point)) return false;
        return !NearSteep(point, CombatRules.UnitRadius + SteepPadding);
    }
    /// <summary>Clear ground, in metres, a mech's footprint keeps from steep footing. Without it, ground along ridge crests and in
    /// notches between steep triangles is wide enough to stand on yet reaches no navigation point, and a mech that gets there is
    /// stranded; recorded in docs/combat-tuning.md.</summary>
    public const float SteepPadding = 1;
    /// <summary>Steep triangles are measured at their centre, as <see cref="SlopeAt"/> finds them with any ice and bridge decks in place.</summary>
    private bool[] SteepTriangles()
    {
        var steep = new bool[(GridSize - 1) * (GridSize - 1) * 2];
        if (_flat) return steep;
        Parallel.For(0, GridSize - 1, z =>
        {
            for (var x = 0; x < GridSize - 1; x++)
                for (var upper = 0; upper < 2; upper++)
                {
                    var centre = upper == 0 ? 1 / 3f : 2 / 3f;
                    steep[Triangle(x, z, upper)] = SlopeAt(new Vector2(x + centre - HalfCells, z + centre - HalfCells) * CellSize) > MaxSlope;
                }
        });
        return steep;
    }
    private static int Triangle(int x, int z, int upper) => (z * (GridSize - 1) + x) * 2 + upper;
    /// <summary>Fills in, as steep, every stretch of gentle ground that steep ground encloses away from all navigation points: a ledge
    /// in a cliff or a notch along a ridge. A mech could stand there, after a jump, but never walk anywhere. Stretches join across
    /// triangle edges. Filling never takes a navigation point, whose footprint lies in the stretch it marks as reachable.</summary>
    private void FillLedges()
    {
        if (_flat) return;
        const int cells = GridSize - 1;
        var region = new int[_steep.Length]; var count = 0;
        var open = new Stack<int>(); var members = new List<int>();
        for (var start = 0; start < _steep.Length; start++)
        {
            if (_steep[start] || region[start] != 0) continue;
            region[start] = ++count; open.Push(start); members.Clear();
            var reached = false;
            while (open.TryPop(out var triangle))
            {
                members.Add(triangle);
                int x = triangle / 2 % cells, z = triangle / 2 / cells, upper = triangle % 2;
                // The lower triangle's corners are (x, z), (x + 1, z) and (x, z + 1); the upper's (x + 1, z + 1), (x, z + 1) and (x + 1, z).
                reached = reached || _walkable[upper == 0 ? Index(x, z) : Index(x + 1, z + 1)] || _walkable[Index(x, z + 1)] || _walkable[Index(x + 1, z)];
                void Visit(int nx, int nz, int nupper)
                {
                    if (nx < 0 || nz < 0 || nx >= cells || nz >= cells) return;
                    var next = Triangle(nx, nz, nupper);
                    if (_steep[next] || region[next] != 0) return;
                    region[next] = count; open.Push(next);
                }
                if (upper == 0) { Visit(x, z, 1); Visit(x, z - 1, 1); Visit(x - 1, z, 1); }
                else { Visit(x, z, 0); Visit(x, z + 1, 0); Visit(x + 1, z, 0); }
            }
            if (!reached) foreach (var triangle in members) _steep[triangle] = true;
        }
    }
    /// <summary>Whether the heightfield triangle under a point is too steep for any mech. Passability tests whole triangles, so steep
    /// ground blocks in triangles rather than in slivers a mech could wedge against.</summary>
    private bool SteepFooting(Vector2 point)
    {
        var x = Math.Clamp(point.X / CellSize + HalfCells, 0, GridSize - 1); var z = Math.Clamp(point.Y / CellSize + HalfCells, 0, GridSize - 1);
        var ix = Math.Min((int)x, GridSize - 2); var iz = Math.Min((int)z, GridSize - 2);
        return _steep[Triangle(ix, iz, x - ix + (z - iz) <= 1 ? 0 : 1)];
    }
    /// <summary>Whether any steep triangle lies within <paramref name="reach"/> of the point.</summary>
    private bool NearSteep(Vector2 point, float reach)
    {
        if (_flat) return false;
        int Cell(float coordinate) => Math.Clamp((int)MathF.Floor(coordinate / CellSize + HalfCells), 0, GridSize - 2);
        int minX = Cell(point.X - reach), maxX = Cell(point.X + reach), minZ = Cell(point.Y - reach), maxZ = Cell(point.Y + reach);
        var limit = reach * reach;
        for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
        {
            if (!_steep[Triangle(x, z, 0)] && !_steep[Triangle(x, z, 1)]) continue;
            // The cell's corners: a and d on its diagonal's far sides, b and c at its ends. The lower triangle is a, b, c; the upper d, c, b.
            Vector2 a = Point(Index(x, z)), b = Point(Index(x + 1, z)), c = Point(Index(x, z + 1)), d = Point(Index(x + 1, z + 1));
            if (_steep[Triangle(x, z, 0)] && TriangleDistanceSquared(point, a, b, c) < limit) return true;
            if (_steep[Triangle(x, z, 1)] && TriangleDistanceSquared(point, d, c, b) < limit) return true;
        }
        return false;
    }
    private static float TriangleDistanceSquared(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
    {
        static float Side(Vector2 p, Vector2 from, Vector2 to) => (to - from).Cross(p - from);
        float ab = Side(point, a, b), bc = Side(point, b, c), ca = Side(point, c, a);
        if ((ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0)) return 0;
        static float Segment(Vector2 p, Vector2 from, Vector2 to)
        {
            var along = to - from;
            var t = Math.Clamp((p - from).Dot(along) / along.LengthSquared(), 0, 1);
            return p.DistanceSquaredTo(from + along * t);
        }
        return Math.Min(Segment(point, a, b), Math.Min(Segment(point, b, c), Segment(point, c, a)));
    }
    /// <summary>The highest solid surface a mech passing over this point must clear: ground, rock or roof.</summary>
    public float ObstacleTop(Vector2 point) => SolidTop(point, CombatRules.UnitRadius);
    /// <summary>The highest ground, rock or roof within this distance of the point.</summary>
    public float SolidTop(Vector2 point, float margin = 0)
    {
        var top = HeightAt(point);
        foreach (var solid in SolidsNear(point))
            if (_solids[solid].Contains(point, margin)) top = Math.Max(top, _solids[solid].Top);
        return top;
    }
    /// <summary>Segment clearance samples a quarter of a grid cell apart, so no impassable sliver slips between them.</summary>
    private const float TraverseStep = CellSize / 4;
    public bool CanTraverse(Vector2 from, Vector2 to)
    {
        if (_flat) return Passable(to);
        var steps = Math.Max(1, (int)MathF.Ceiling(from.DistanceTo(to) / TraverseStep));
        for (var i = 0; i <= steps; i++) if (!Passable(from.Lerp(to, i / (float)steps))) return false;
        return true;
    }
    /// <summary><see cref="CanTraverse"/> for two points already known to be passable: samples only between them.</summary>
    private bool CanTraverseBetweenWalkable(Vector2 from, Vector2 to)
    {
        if (_flat) return true;
        var steps = Math.Max(1, (int)MathF.Ceiling(from.DistanceTo(to) / TraverseStep));
        for (var i = 1; i < steps; i++) if (!Passable(from.Lerp(to, i / (float)steps))) return false;
        return true;
    }
    // Mechs walk on the ice's flat top: it neither slows nor screens. Trees slow a mech only as it knocks them down.
    public float SpeedFactor(Vector2 point) => (Contains(TerrainKind.Water, point) ? WaterSpeed : OnRoad(point) ? RoadSpeed : 1) / (1 + SlopeAt(point));

    private static bool SegmentCircle(Vector2 from, Vector2 to, Vector2 center, float radius, out float enter, out float exit)
    {
        var direction = to - from; var relative = from - center; var a = direction.LengthSquared();
        if (a < 1e-8f) { enter = 0; exit = 1; return relative.LengthSquared() <= radius * radius; }
        var b = relative.Dot(direction); var c = relative.LengthSquared() - radius * radius; var discriminant = b * b - a * c;
        if (discriminant < 0) { enter = exit = 0; return false; }
        var root = MathF.Sqrt(discriminant); enter = Math.Max(0, (-b - root) / a); exit = Math.Min(1, (-b + root) / a);
        return enter <= exit;
    }
    private static bool SegmentSolid(Vector2 from, Vector2 to, Solid solid, out float enter, out float exit)
    {
        if (solid.Round) return SegmentCircle(from, to, solid.Center, solid.HalfSize.X, out enter, out exit);
        var start = solid.Local(from); var direction = solid.Local(to) - start;
        enter = 0; exit = 1;
        for (var axis = 0; axis < 2; axis++)
        {
            var origin = axis == 0 ? start.X : start.Y; var step = axis == 0 ? direction.X : direction.Y;
            var half = axis == 0 ? solid.HalfSize.X : solid.HalfSize.Y;
            if (Math.Abs(step) < 1e-8f) { if (Math.Abs(origin) > half) return false; continue; }
            var near = (-half - origin) / step; var far = (half - origin) / step;
            enter = Math.Max(enter, Math.Min(near, far)); exit = Math.Min(exit, Math.Max(near, far));
        }
        return enter <= exit;
    }
    /// <summary>Sight between eyes raised this far above the ground at each end, as a jumping mech's are.</summary>
    public bool ClearSight(Vector2 from, Vector2 to, float fromLift = 0, float toLift = 0) =>
        SightObstruction(from, to, fromLift, toLift, nearest: false) is null;
    /// <summary>How far along <see cref="ClearSight"/> the first obstruction stands, 0–1, or null when sight is clear.</summary>
    public float? SightBlockedAt(Vector2 from, Vector2 to, float fromLift = 0, float toLift = 0) =>
        SightObstruction(from, to, fromLift, toLift, nearest: true);
    /// <summary>
    /// <see cref="ClearSight"/> from one eye to every point of a polar grid around it, in one sweep per ray: ray <c>i</c> points at
    /// angle (i + ½)·τ/<paramref name="rays"/>, sample <c>j</c> lies (j + ½)·<paramref name="step"/> out, and byte
    /// <c>j·rays + i</c> is 255 when the line is clear and 0 when it is blocked or the sample lies beyond the arena.
    /// The ground is sampled every half step, a little more finely than <see cref="ClearSight"/> does.
    /// </summary>
    public byte[] SightField(Vector2 from, float fromLift, float toLift, int rays, float step, int samples)
    {
        var field = new byte[rays * samples];
        var eye = HeightAt(from) + EyeHeight + fromLift; var reach = samples * step; var half = step / 2;
        var solids = new List<(float Enter, float Exit, float Bottom, float Top)>();
        for (var ray = 0; ray < rays; ray++)
        {
            var direction = Vector2.FromAngle((ray + .5f) * Mathf.Tau / rays);
            solids.Clear();
            if (!_flat)
                foreach (var solid in _solids)
                    if (SegmentSolid(from, from + direction * reach, solid, out var enter, out var exit))
                        solids.Add((enter * reach, exit * reach, solid.Bottom, solid.Top));
            // The steepest rise from the eye to any ground sampled so far: a line must climb above it to pass.
            var horizon = float.NegativeInfinity; var marched = 0;
            for (var sample = 0; sample < samples; sample++)
            {
                var distance = (sample + .5f) * step; var at = from + direction * distance;
                // The arena is a square around the eye, so once a ray leaves it nothing further on lies inside.
                if (Math.Abs(at.X) > CombatRules.ArenaHalfSize || Math.Abs(at.Y) > CombatRules.ArenaHalfSize) break;
                if (_flat) { field[sample * rays + ray] = 255; continue; }
                for (; marched < 2 * sample; marched++)
                {
                    var along = (marched + 1) * half;
                    horizon = Math.Max(horizon, (HeightAt(from + direction * along) - eye) / along);
                }
                var rise = (HeightAt(at) + EyeHeight + toLift - eye) / distance;
                var clear = rise > horizon;
                foreach (var (enter, exit, bottom, top) in solids)
                {
                    if (!clear) break;
                    if (enter >= distance) continue;
                    var low = eye + rise * enter; var high = eye + rise * Math.Min(exit, distance);
                    clear = Math.Min(low, high) > top || Math.Max(low, high) < bottom;
                }
                if (clear) field[sample * rays + ray] = 255;
            }
        }
        return field;
    }
    /// <param name="nearest">Finds the obstruction nearest <paramref name="from"/> rather than the first one met.</param>
    private float? SightObstruction(Vector2 from, Vector2 to, float fromLift, float toLift, bool nearest)
    {
        if (_flat) return null;
        float? obstruction = null;
        var startHeight = HeightAt(from) + EyeHeight + fromLift; var endHeight = HeightAt(to) + EyeHeight + toLift;
        foreach (var solid in _solids)
        {
            if (!SegmentSolid(from, to, solid, out var enter, out var exit)) continue;
            var low = Mathf.Lerp(startHeight, endHeight, enter); var high = Mathf.Lerp(startHeight, endHeight, exit);
            if (Math.Min(low, high) > solid.Top || Math.Max(low, high) < solid.Bottom) continue;
            // The line may pass over the edge and come down through the top, or rise through the bottom.
            var reach = low > solid.Top ? (low - solid.Top) / (low - high) : low < solid.Bottom ? (solid.Bottom - low) / (high - low) : 0;
            var at = Mathf.Lerp(enter, exit, reach);
            if (!nearest) return at;
            obstruction = Math.Min(obstruction ?? 1, at);
        }
        var steps = Math.Max(1, (int)MathF.Ceiling(from.DistanceTo(to) / 6));
        for (var i = 1; i < steps; i++)
        {
            var t = i / (float)steps;
            if (t >= obstruction) break;
            if (HeightAt(from.Lerp(to, t)) >= Mathf.Lerp(startHeight, endHeight, t)) return t;
        }
        return obstruction;
    }
    /// <summary>Nearest rock or building along a normalized ray.</summary>
    public float? SolidRayDistance(Vector3 origin, Vector3 direction, float maximum)
    {
        float? nearest = null;
        var from = new Vector2(origin.X, origin.Z); var to = from + new Vector2(direction.X, direction.Z) * maximum;
        foreach (var solid in _solids)
        {
            if (!SegmentSolid(from, to, solid, out var enter, out var exit)) continue;
            var low = solid.Bottom; var high = solid.Top;
            if (Math.Abs(direction.Y) < 1e-8f)
            { if (origin.Y < low || origin.Y > high) continue; }
            else
            {
                var bottom = (low - origin.Y) / (direction.Y * maximum); var top = (high - origin.Y) / (direction.Y * maximum);
                enter = Math.Max(enter, Math.Min(bottom, top)); exit = Math.Min(exit, Math.Max(bottom, top));
            }
            if (enter <= exit && (nearest is null || enter * maximum < nearest)) nearest = enter * maximum;
        }
        return nearest;
    }
    /// <summary>Nearest rendered ground, rock or building along a normalized camera ray.</summary>
    public float? RayDistance(Vector3 origin, Vector3 direction, float maximum)
    {
        var rock = SolidRayDistance(origin, direction, maximum);
        var limit = rock ?? maximum;
        var previous = 0f;
        for (var distance = 6f; distance <= limit + 6; distance += 6)
        {
            var sampleDistance = Math.Min(distance, limit);
            var sample = origin + direction * sampleDistance;
            var at = new Vector2(sample.X, sample.Z);
            if (Math.Abs(at.X) <= CombatRules.ArenaHalfSize && Math.Abs(at.Y) <= CombatRules.ArenaHalfSize && sample.Y <= HeightAt(at))
            {
                var low = previous; var high = sampleDistance;
                for (var iteration = 0; iteration < 16; iteration++)
                {
                    var middle = (low + high) * .5f;
                    var point = origin + direction * middle;
                    if (point.Y > HeightAt(new Vector2(point.X, point.Z))) low = middle; else high = middle;
                }
                return (low + high) * .5f;
            }
            previous = sampleDistance;
        }
        return rock;
    }
    /// <summary>How many grid cells out from a point its nearest navigation point is looked for. Past this a mech is stranded: it
    /// has no route, and searches for one stay cheap.</summary>
    public const int NodeReach = 4;
    /// <summary>The nearest walkable navigation point a mech here can walk straight to, or -1.</summary>
    private int NearestNode(Vector2 point)
    {
        var node = Node(point);
        if (_walkable[node] && CanTraverse(point, Point(node))) return node;
        // No straight walk starts on impassable ground.
        if (!Passable(point)) return -1;
        return NearestNode(point, NodeReach, index => _walkable[index], index => CanTraverse(point, Point(index)));
    }
    /// <summary>The nearest grid node within <paramref name="reach"/> cells of a point that passes <paramref name="candidate"/> and
    /// then <paramref name="accept"/>, nearer first and lower index first at equal distance; -1 when none does. Nodes are taken in
    /// square rings outward, so a search near its start costs only the rings it opens.</summary>
    private static int NearestNode(Vector2 point, int reach, Func<int, bool> candidate, Func<int, bool> accept)
    {
        var centreX = Math.Clamp((int)MathF.Round(point.X / CellSize + HalfCells), 0, GridSize - 1);
        var centreZ = Math.Clamp((int)MathF.Round(point.Y / CellSize + HalfCells), 0, GridSize - 1);
        var centre = Point(Index(centreX, centreZ));
        // Every node outside ring r is at least this much farther than r cells from the point.
        var offset = Math.Max(Math.Abs(point.X - centre.X), Math.Abs(point.Y - centre.Y));
        var pending = new List<(float Distance, int Index)>(); var next = 0;
        for (var ring = 0; ring <= reach; ring++)
        {
            var edge = false;
            for (var z = centreZ - ring; z <= centreZ + ring; z++)
            {
                if (z < 0 || z >= GridSize) continue;
                var whole = z == centreZ - ring || z == centreZ + ring;
                for (var x = centreX - ring; x <= centreX + ring; x += whole || ring == 0 ? 1 : ring * 2)
                {
                    if (x < 0 || x >= GridSize) continue;
                    edge = true;
                    var index = Index(x, z);
                    if (candidate(index)) pending.Add((Point(index).DistanceSquaredTo(point), index));
                }
            }
            var last = ring == reach || (!edge && ring > 0);
            pending.Sort(next, pending.Count - next, null);
            var bound = (ring + 1) * CellSize - offset; bound *= bound;
            for (; next < pending.Count && (last || pending[next].Distance < bound); next++) if (accept(pending[next].Index)) return pending[next].Index;
            if (last) break;
        }
        return -1;
    }
    /// <summary>The connected walkable region a point belongs to; 0 off walkable ground.</summary>
    public int Component(Vector2 point) { var node = NearestNode(point); return node < 0 ? 0 : _components[node]; }
    /// <summary>Whether a mech standing at <paramref name="from"/> can walk to exactly <paramref name="to"/>. Ground with no walkable
    /// navigation point beside it counts as out of reach unless the way there is straight.</summary>
    /// <param name="component">The <see cref="Component"/> of <paramref name="from"/>, which is slow to find on awkward ground.</param>
    public bool Reachable(Vector2 from, int component, Vector2 to)
    {
        if (!Passable(to)) return false;
        if (_flat || CanTraverse(from, to)) return true;
        var node = Node(to);
        return _walkable[node] && _components[node] == component && CanTraverse(to, Point(node));
    }
    public Vector2 ReachableDestination(Vector2 from, Vector2 requested)
    {
        requested = CombatRules.Clamp(requested);
        if (_flat || CanTraverse(from, requested)) return requested;
        var component = Component(from);
        if (component == 0) return from;
        if (Passable(requested) && Component(requested) == component) return requested;
        var nearest = NearestNode(requested, GridSize, index => _components[index] == component, _ => true);
        return nearest < 0 ? from : Point(nearest);
    }
    public IReadOnlyList<Vector2> FindPath(Vector2 from, Vector2 requested)
    {
        var to = ReachableDestination(from, requested);
        if (CanTraverse(from, to)) return [to];
        var start = NearestNode(from); var end = NearestNode(to);
        if (start < 0 || end < 0 || _components[start] != _components[end]) return [];
        // Each query owns its rented buffers, so parallel searches cannot overwrite one another.
        var costs = ArrayPool<float>.Shared.Rent(_walkable.Length);
        var previous = ArrayPool<int>.Shared.Rent(_walkable.Length);
        try
        {
            costs.AsSpan(0, _walkable.Length).Fill(float.PositiveInfinity);
            previous.AsSpan(0, _walkable.Length).Fill(-1);
            var open = new PriorityQueue<int, (float, int)>();
            costs[start] = 0; open.Enqueue(start, (0, start));
            while (open.TryDequeue(out var current, out _))
            {
                if (current == end) break;
                foreach (var edge in _neighbors[current])
                {
                    var next = edge.Node;
                    var cost = costs[current] + edge.Cost;
                    if (cost >= costs[next]) continue;
                    costs[next] = cost; previous[next] = current;
                    open.Enqueue(next, (cost + Point(next).DistanceTo(to), next));
                }
            }
            if (float.IsPositiveInfinity(costs[end])) return [];
            var route = new List<Vector2> { to };
            for (var node = end; node != start; node = previous[node])
            {
                route.Add(Point(node));
                // A bridge edge runs along its deck between the approaches.
                if (_vias.TryGetValue((previous[node], node), out var via)) for (var i = via.Length - 1; i >= 0; i--) route.Add(via[i]);
            }
            route.Add(Point(start)); route.Reverse();
            var smooth = new List<Vector2>(); var anchor = from;
            for (var i = 0; i < route.Count;)
            {
                var last = i;
                while (last + 1 < route.Count && CanTraverse(anchor, route[last + 1])) last++;
                smooth.Add(route[last]); anchor = route[last]; i = last + 1;
            }
            return smooth;
        }
        finally
        {
            ArrayPool<float>.Shared.Return(costs);
            ArrayPool<int>.Shared.Return(previous);
        }
    }

    public Vector2 FiringPosition(Vector2 from, Vector2 target, float preferred, float maximumRange)
    {
        var component = Component(from);
        // Only cells inside the weapon's range can be candidates. Preserve row-major tie order.
        var minX = Math.Clamp((int)MathF.Ceiling((target.X - maximumRange) / CellSize + HalfCells), 0, GridSize - 1);
        var maxX = Math.Clamp((int)MathF.Floor((target.X + maximumRange) / CellSize + HalfCells), 0, GridSize - 1);
        var minZ = Math.Clamp((int)MathF.Ceiling((target.Y - maximumRange) / CellSize + HalfCells), 0, GridSize - 1);
        var maxZ = Math.Clamp((int)MathF.Floor((target.Y + maximumRange) / CellSize + HalfCells), 0, GridSize - 1);
        var candidates = ArrayPool<FiringCandidate>.Shared.Rent(_walkable.Length);
        try
        {
            var count = 0;
            for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
            {
                var index = Index(x, z);
                if (_components[index] != component) continue;
                var point = Point(index);
                var distance = point.DistanceTo(target);
                if (distance > maximumRange || distance < CombatRules.UnitRadius * 2.5f) continue;
                candidates[count++] = new(index, from.DistanceTo(point) + Math.Abs(distance - preferred) * 1.5f);
            }
            candidates.AsSpan(0, count).Sort();
            for (var i = 0; i < count; i++)
            {
                var point = Point(candidates[i].Node);
                if (ClearSight(point, target)) return point;
            }
            return from;
        }
        finally { ArrayPool<FiringCandidate>.Shared.Return(candidates); }
    }
}
