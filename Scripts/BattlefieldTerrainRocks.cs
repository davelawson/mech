using Godot;

namespace Mech;

/// <summary>The formation a rock is drawn as. The simulation knows every rock as one cylinder, its footprint and its top; the shape
/// sets that cylinder's proportions and how the view fills it.</summary>
public enum RockShape { Crag, Boulder, SplitBoulder, BoulderPile, Tor, Slab, Mesa, Butte, Hoodoo, Spires, Columns, Fin, Ledge, Erratic }

/// <summary>Rocks: how many each biome carries, the formations it mixes and each formation's size. Numbers are recorded in
/// docs/combat-tuning.md.</summary>
public sealed partial class BattlefieldTerrain
{
    /// <summary>A formation's footprint radius in model units, which scale with the mechs, and its height as a share of that radius.</summary>
    public readonly record struct RockSize(float MinRadius, float MaxRadius, float MinAspect, float MaxAspect)
    {
        public float MinMetres => MinRadius * CombatRules.MetresPerModelUnit;
        public float MaxMetres => MaxRadius * CombatRules.MetresPerModelUnit;
    }

    public static RockSize SizeOf(RockShape shape) => shape switch
    {
        RockShape.Boulder => new(1.6f, 3, .7f, 1),
        RockShape.SplitBoulder => new(1.8f, 3.2f, .7f, .95f),
        RockShape.BoulderPile => new(2.4f, 4.2f, .6f, .9f),
        RockShape.Tor => new(2.4f, 4, 1, 1.5f),
        RockShape.Slab => new(2.6f, 4.6f, .8f, 1.3f),
        RockShape.Mesa => new(4.6f, 7.4f, .45f, .7f),
        RockShape.Butte => new(3, 4.6f, 1, 1.5f),
        RockShape.Hoodoo => new(1.4f, 2.4f, 2, 3),
        RockShape.Spires => new(2, 3.8f, 1.6f, 2.4f),
        RockShape.Columns => new(2.4f, 4.4f, .8f, 1.4f),
        RockShape.Fin => new(3, 5.2f, .7f, 1.1f),
        RockShape.Ledge => new(3.4f, 5.8f, .5f, .8f),
        RockShape.Erratic => new(1.8f, 3, 1, 1.4f),
        _ => new(2.6f, 5.8f, .9f, 1.4f),
    };

    /// <summary>Rocks generated on one of a biome's battlefields.</summary>
    public static int RockCount(Biome biome) => biome switch
    {
        Mech.Biome.Arctic => 56,
        Mech.Biome.Lunar => 84,
        Mech.Biome.Highlands => 64,
        Mech.Biome.Desert => 48,
        Mech.Biome.Tropical => 24,
        Mech.Biome.Grassland => 16,
        Mech.Biome.Archipelago => 20,
        Mech.Biome.Volcanic => 64,
        _ => 40,
    };

    /// <summary>The formations a biome's rocks are drawn from, with their weights.</summary>
    public static IReadOnlyList<(RockShape Shape, int Weight)> RockMix(Biome biome) => biome switch
    {
        Mech.Biome.Arctic => [(RockShape.Erratic, 3), (RockShape.Boulder, 3), (RockShape.BoulderPile, 2), (RockShape.Crag, 3),
            (RockShape.Fin, 2), (RockShape.Slab, 2), (RockShape.Tor, 1)],
        Mech.Biome.Lunar => [(RockShape.Boulder, 5), (RockShape.BoulderPile, 3), (RockShape.SplitBoulder, 2), (RockShape.Crag, 1)],
        Mech.Biome.Highlands => [(RockShape.Tor, 3), (RockShape.Crag, 3), (RockShape.Ledge, 2), (RockShape.Slab, 2), (RockShape.Erratic, 2),
            (RockShape.Boulder, 2), (RockShape.Fin, 1), (RockShape.Columns, 1)],
        Mech.Biome.Desert => [(RockShape.Mesa, 4), (RockShape.Butte, 3), (RockShape.Hoodoo, 2), (RockShape.Ledge, 2), (RockShape.Fin, 2),
            (RockShape.Spires, 1), (RockShape.Boulder, 1)],
        Mech.Biome.Tropical => [(RockShape.Boulder, 2), (RockShape.Crag, 2), (RockShape.Tor, 2), (RockShape.Ledge, 1), (RockShape.BoulderPile, 1),
            (RockShape.Spires, 1)],
        Mech.Biome.Grassland => [(RockShape.Boulder, 3), (RockShape.Erratic, 3), (RockShape.BoulderPile, 2), (RockShape.Tor, 2),
            (RockShape.SplitBoulder, 2), (RockShape.Slab, 1)],
        Mech.Biome.Archipelago => [(RockShape.Crag, 2), (RockShape.Boulder, 2), (RockShape.Ledge, 2), (RockShape.Spires, 1), (RockShape.Slab, 1),
            (RockShape.BoulderPile, 1), (RockShape.Columns, 1)],
        Mech.Biome.Volcanic => [(RockShape.Columns, 4), (RockShape.Crag, 3), (RockShape.Ledge, 2), (RockShape.BoulderPile, 2), (RockShape.Fin, 1),
            (RockShape.Spires, 1)],
        Mech.Biome.Toxic => [(RockShape.Crag, 2), (RockShape.Fin, 2), (RockShape.Ledge, 2), (RockShape.Spires, 1), (RockShape.Hoodoo, 1),
            (RockShape.BoulderPile, 1), (RockShape.Boulder, 1)],
        _ => [(RockShape.Boulder, 3), (RockShape.Crag, 3), (RockShape.SplitBoulder, 2), (RockShape.BoulderPile, 2), (RockShape.Tor, 2),
            (RockShape.Slab, 2), (RockShape.Ledge, 2), (RockShape.Erratic, 1)],
    };

    private static RockShape PickRock(Biome biome, Random random)
    {
        var mix = RockMix(biome);
        var roll = random.Next(mix.Sum(entry => entry.Weight));
        foreach (var (shape, weight) in mix)
            if ((roll -= weight) < 0) return shape;
        return mix[^1].Shape;
    }
}
