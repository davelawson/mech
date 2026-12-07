using Godot;

namespace Mech;

/// <summary>A single tree: where its trunk stands and its size, 0.8–1.35 of the standard tree. Mechs knock trees down by walking
/// into their trunks; standing trees give cover and make up a mech's vegetation.</summary>
public readonly record struct TerrainTree(Vector2 Position, float Scale)
{
    /// <summary>The trunk's radius at the ground.</summary>
    public float Trunk => BattlefieldTerrain.TrunkRadius * Scale;
}

/// <summary>How much standing vegetation surrounds a mech.</summary>
public enum VegetationLevel { None, Light, Heavy }

/// <summary>Trees: their generation, cover along a line of fire, vegetation around a point, and the trees a mech's body meets.
/// Numbers are recorded in docs/combat-tuning.md.</summary>
public sealed partial class BattlefieldTerrain
{
    /// <summary>A standard tree's trunk radius at the ground.</summary>
    public const float TrunkRadius = .7f;
    /// <summary>Trees count for cover within this distance either side of the line of fire.</summary>
    public const float CoverReach = 5;
    /// <summary>Trees this close to the target count in full; farther ones count less, down to <see cref="CoverAtShooter"/> at the shooter.</summary>
    public const float CoverNear = 30, CoverAtShooter = .25f;
    /// <summary>The target-number modifier each fully weighted tree adds, and the cap on the total.</summary>
    public const float CoverPerTree = .25f, MaxVegetationModifier = 2;
    /// <summary>Standing trees within this distance make up a point's vegetation: light from <see cref="LightVegetation"/> trees,
    /// heavy from <see cref="HeavyVegetation"/>.</summary>
    public const float VegetationRadius = 30;
    public const int LightVegetation = 3, HeavyVegetation = 8;
    /// <summary>Each tree within <see cref="TreePathReach"/> of a navigation point adds this share to the cost of reaching it.</summary>
    private const float TreePathCost = .5f, TreePathReach = CellSize * .71f;
    /// <summary>Metres between generated tree sites; each site's tree is jittered at most <see cref="TreeJitter"/> from it, so trunks
    /// stand at least 6 m apart.</summary>
    private const float TreeSpacing = 12, TreeJitter = 3;
    /// <summary>Generated trees keep at least this far from liquid and river trenches.</summary>
    private const float TreeShore = 5;
    /// <summary>The share of tree sites a wood's core fills: about one tree per 240 square metres.</summary>
    private const float MaxTreeShare = .45f;
    private const float TreeCellSize = 30;
    private const int TreeCells = (int)(CombatRules.ArenaHalfSize * 2 / TreeCellSize) + 1;

    public IReadOnlyList<TerrainTree> Trees { get; private set; } = [];
    /// <summary>Tree indices by coarse cell, for point and line queries.</summary>
    private int[][] _treeCells = [];

    /// <summary>A biome's forest: about <see cref="Trees"/> trees, <see cref="Scatter"/> of them lone trees spread evenly over open ground
    /// and the rest in woods, where noise of this wavelength in metres is highest. Woods fill <see cref="MaxTreeShare"/> of their tree
    /// sites at their core, thinning over an edge of <see cref="WoodsEdge"/> in noise.</summary>
    private sealed record ForestRule(int Trees, float Wavelength, float Scatter);
    private const float WoodsEdge = .14f;
    private static ForestRule? ForestRules(Biome biome) => biome switch
    {
        Mech.Biome.Arctic => new(1800, 700, .1f),
        Mech.Biome.Highlands => new(2100, 700, .12f),
        Mech.Biome.Desert => new(550, 320, .3f),
        Mech.Biome.Tropical => new(18000, 800, .15f),
        Mech.Biome.Grassland => new(1300, 260, .4f),
        Mech.Biome.Archipelago => new(2300, 600, .15f),
        Mech.Biome.Toxic => new(1900, 600, .15f),
        Mech.Biome.Lunar or Mech.Biome.Volcanic => null,
        _ => new(10000, 900, .15f),
    };
    /// <summary>Whether a biome's battlefields carry trees.</summary>
    public static bool Forested(Biome biome) => ForestRules(biome) is not null;

    /// <summary>A hand-built grove: trees filling a disc evenly, about one per <paramref name="spacing"/>² square metres, as dense as the core
    /// of generated woods by default.</summary>
    public static TerrainTree[] Grove(Vector2 center, float radius, float spacing = 15.5f)
    {
        var count = Math.Max(1, (int)(MathF.PI * radius * radius / (spacing * spacing)));
        // Sunflower spacing fills the disc evenly.
        return Enumerable.Range(0, count)
            .Select(i => new TerrainTree(center + Vector2.FromAngle(i * 2.39996f) * (radius * MathF.Sqrt((i + .5f) / count) * .97f), 1)).ToArray();
    }

    /// <summary>Indexes the trees by cell. Hand-built vegetation patches become groves.</summary>
    private void IndexTrees(IEnumerable<TerrainTree> trees)
    {
        Trees = Array.AsReadOnly(trees.ToArray());
        var cells = new List<int>?[TreeCells * TreeCells];
        for (var i = 0; i < Trees.Count; i++)
        {
            var (x, z) = TreeCell(Trees[i].Position);
            (cells[z * TreeCells + x] ??= []).Add(i);
        }
        _treeCells = cells.Select(cell => cell?.ToArray() ?? []).ToArray();
    }
    private static (int X, int Z) TreeCell(Vector2 point) =>
        (Math.Clamp((int)MathF.Floor((point.X + CombatRules.ArenaHalfSize) / TreeCellSize), 0, TreeCells - 1),
         Math.Clamp((int)MathF.Floor((point.Y + CombatRules.ArenaHalfSize) / TreeCellSize), 0, TreeCells - 1));

    /// <summary>Generated trees: candidate sites on a jittered grid, each kept with the chance the biome's density field gives it there.
    /// The woods' threshold in noise is set so the forest holds about its rule's number of trees. Trees keep off roads, streets and
    /// settlement pads, rocks and buildings, liquid and river trenches (by <paramref name="dry"/>), impassable slopes and the arena's edge.</summary>
    private TerrainTree[] PlantForest(Biome biome, int seed, Func<Vector2, bool> dry)
    {
        if (ForestRules(biome) is not { } rule) return [];
        var sites = (int)(CombatRules.ArenaHalfSize * 2 / TreeSpacing);
        var densitySeed = seed ^ 0x3C6EF372; var siteSeed = seed ^ 0x1B873593;
        Vector2 Site(int x, int z) => new Vector2((x + .5f) * TreeSpacing - CombatRules.ArenaHalfSize, (z + .5f) * TreeSpacing - CombatRules.ArenaHalfSize)
            + new Vector2(Lattice(siteSeed, x, z) * 2 - 1, Lattice(siteSeed + 1, x, z) * 2 - 1) * TreeJitter;
        bool Fits(Vector2 point)
        {
            if (Math.Max(Math.Abs(point.X), Math.Abs(point.Y)) > CombatRules.ArenaHalfSize - 10 || OnRoad(point)
                || Streets.Any(street => street.Within(point, StreetWidth / 2 + 5)) || !dry(point) || LiquidAt(point) is not null
                || InLiquidBarrier(point) || FootingSlope(point) > MaxSlope) return false;
            foreach (var solid in SolidsNear(point)) if (_solids[solid].Contains(point, 3)) return false;
            return true;
        }
        // The woods' noise at every site where a tree could stand; NaN where none can.
        var noise = new float[sites * sites];
        Parallel.For(0, sites, z =>
        {
            for (var x = 0; x < sites; x++)
            {
                var point = Site(x, z);
                noise[z * sites + x] = Fits(point) ? Fbm(densitySeed, point / rule.Wavelength, 3) : float.NaN;
            }
        });
        var open = noise.Count(float.IsFinite);
        if (open == 0) return [];
        var scatter = Math.Min(MaxTreeShare, rule.Trees * rule.Scatter / open);
        float Woods(float value, float threshold) => MaxTreeShare * Mathf.SmoothStep(threshold, threshold + WoodsEdge, value);
        // Find the threshold at which the woods hold the rest of the trees.
        float low = 0, high = 1, wooded = rule.Trees * (1 - rule.Scatter);
        for (var i = 0; i < 24; i++)
        {
            var middle = (low + high) / 2;
            var expected = noise.Where(float.IsFinite).Sum(value => Woods(value, middle));
            if (expected > wooded) low = middle; else high = middle;
        }
        var trees = new List<TerrainTree>();
        for (var z = 0; z < sites; z++) for (var x = 0; x < sites; x++)
        {
            var value = noise[z * sites + x];
            if (!float.IsFinite(value) || Lattice(siteSeed + 2, x, z) >= Math.Min(MaxTreeShare, scatter + Woods(value, high))) continue;
            trees.Add(new(Site(x, z), .8f + .55f * Lattice(siteSeed + 3, x, z)));
        }
        return [.. trees];
    }

    /// <summary>The indices of trees whose trunk stands within <paramref name="radius"/> of a point.</summary>
    private IEnumerable<int> TreesNear(Vector2 point, float radius)
    {
        if (Trees.Count == 0) yield break;
        var (minX, minZ) = TreeCell(point - new Vector2(radius, radius));
        var (maxX, maxZ) = TreeCell(point + new Vector2(radius, radius));
        for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
            foreach (var tree in _treeCells[z * TreeCells + x])
                if (Trees[tree].Position.DistanceSquaredTo(point) <= radius * radius) yield return tree;
    }
    /// <summary>Standing trees within <paramref name="radius"/> of a point; <paramref name="fallen"/> marks trees knocked down.</summary>
    public int TreesWithin(Vector2 point, float radius, bool[]? fallen = null)
    {
        var count = 0;
        foreach (var tree in TreesNear(point, radius)) if (fallen is null || !fallen[tree]) count++;
        return count;
    }
    /// <summary>The vegetation around a point, from the standing trees within <see cref="VegetationRadius"/>.</summary>
    public VegetationLevel VegetationAt(Vector2 point, bool[]? fallen = null) => TreesWithin(point, VegetationRadius, fallen) switch
    {
        >= HeavyVegetation => VegetationLevel.Heavy,
        >= LightVegetation => VegetationLevel.Light,
        _ => VegetationLevel.None,
    };
    /// <summary>How wooded a point was when the battle began, 0–1: full at heavy vegetation. Ground and minimap tint by it.</summary>
    public float WoodlandAt(Vector2 point) => Math.Clamp(TreesWithin(point, VegetationRadius) / (float)HeavyVegetation, 0, 1);

    /// <summary>The cover standing trees give a target at <paramref name="to"/> against a shot from <paramref name="from"/>: every trunk within
    /// <see cref="CoverReach"/> of the line counts, in full within <see cref="CoverNear"/> of the target and less toward the shooter,
    /// down to <see cref="CoverAtShooter"/>, each worth <see cref="CoverPerTree"/>, capped at <see cref="MaxVegetationModifier"/>.</summary>
    public float VegetationModifier(Vector2 from, Vector2 to, bool[]? fallen = null)
    {
        var length = from.DistanceTo(to);
        if (Trees.Count == 0 || length < 1e-3f) return 0;
        var direction = (to - from) / length;
        // March along the line half a cell at a time. Each tree counts at the step its projection falls in, and every tree within
        // reach of that stretch lies in the cells around the step's start.
        const float step = TreeCellSize / 2;
        var weight = 0f;
        for (var start = 0f; start <= length; start += step)
        {
            var (cellX, cellZ) = TreeCell(from + direction * start);
            for (var z = Math.Max(0, cellZ - 1); z <= Math.Min(TreeCells - 1, cellZ + 1); z++)
                for (var x = Math.Max(0, cellX - 1); x <= Math.Min(TreeCells - 1, cellX + 1); x++)
                    foreach (var tree in _treeCells[z * TreeCells + x])
                    {
                        if (fallen is not null && fallen[tree]) continue;
                        var offset = Trees[tree].Position - from;
                        var along = offset.Dot(direction);
                        if (along < start || along >= start + step || along > length || Math.Abs(offset.Cross(direction)) > CoverReach) continue;
                        var distance = length - along;
                        weight += distance <= CoverNear ? 1 : 1 - (1 - CoverAtShooter) * (distance - CoverNear) / Math.Max(1, length - CoverNear);
                    }
        }
        return Math.Min(MaxVegetationModifier, weight * CoverPerTree);
    }

    /// <summary>The standing trees whose trunk a body of radius <paramref name="reach"/> meets on its way from <paramref name="from"/> to
    /// <paramref name="to"/>.</summary>
    public IEnumerable<int> TreesAlong(Vector2 from, Vector2 to, float reach, bool[]? fallen = null)
    {
        if (Trees.Count == 0) yield break;
        var widest = reach + TrunkRadius * 1.4f;
        var (minX, minZ) = TreeCell(new Vector2(Math.Min(from.X, to.X), Math.Min(from.Y, to.Y)) - new Vector2(widest, widest));
        var (maxX, maxZ) = TreeCell(new Vector2(Math.Max(from.X, to.X), Math.Max(from.Y, to.Y)) + new Vector2(widest, widest));
        var segment = to - from; var span = segment.LengthSquared();
        for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
            foreach (var tree in _treeCells[z * TreeCells + x])
            {
                if (fallen is not null && fallen[tree]) continue;
                var position = Trees[tree].Position;
                var t = span < 1e-10f ? 0 : Math.Clamp((position - from).Dot(segment) / span, 0, 1);
                var limit = reach + Trees[tree].Trunk;
                if (position.DistanceSquaredTo(from + segment * t) <= limit * limit) yield return tree;
            }
    }

    /// <summary>Whether the heightfield triangle under a point is too steep for any mech: a cliff.</summary>
    public bool Cliff(Vector2 point) => FootingSlope(point) > MaxSlope;
}
