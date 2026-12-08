using System.Collections.Concurrent;

namespace Mech.Tests;

internal static class TestTerrains
{
    private static readonly ConcurrentDictionary<(int Seed, Biome Biome, ArenaEdge Edge), Lazy<BattlefieldTerrain>> Cache = new();
    internal static BattlefieldTerrain Generated(int seed, Biome biome = Biome.Valley, ArenaEdge dropEdge = ArenaEdge.South) =>
        Cache.GetOrAdd((seed, biome, dropEdge), key => new(() => BattlefieldTerrain.Generate(key.Seed, key.Biome, dropEdge: key.Edge))).Value;
    internal static BattlefieldTerrain Flat(int seed, Biome biome) => new(seed, [], [], biome: biome);
}
