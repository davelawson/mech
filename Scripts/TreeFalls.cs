using Godot;

namespace Mech;

/// <summary>Knocked-down trees on the battlefield: each topples about its base away from the mech that felled it, with a crash and a
/// burst of leaves, and lies as a log for the rest of the battle (see docs/combat-design.md).</summary>
public partial class CombatViewport
{
    /// <summary>A felled tree takes this long to reach the ground.</summary>
    internal const float TreeFallSeconds = 1.1f;
    /// <summary>A fallen tree lies tilted this far from upright, resting on its crown.</summary>
    internal const float FallenTilt = Mathf.Pi / 2 - .08f;
    /// <summary>Where each tree is drawn, by the simulation's tree index: its shape's batch, its instance there and its standing transform.</summary>
    private Dictionary<int, (MultiMesh Mesh, int Instance, Transform3D Base)> _treeInstances = [];
    /// <summary>Felled trees already taken up from the simulation, and those still toppling.</summary>
    private int _treesSeen;
    private readonly List<FelledTree> _toppling = [];

    /// <summary>Takes up a new battle's trees: every tree the battle has already knocked down lies fallen at once.</summary>
    private void ResetTrees()
    {
        _treeInstances = [];
        var batches = (_terrainView?.FindChild("Trees", false, false) as Node3D)?.GetChildren().OfType<MultiMeshInstance3D>() ?? [];
        foreach (var batch in batches)
        {
            var trees = batch.GetMeta(BattlefieldTerrainView.TreeIndicesMeta).AsInt32Array();
            for (var i = 0; i < trees.Length; i++) _treeInstances[trees[i]] = (batch.Multimesh, i, batch.Multimesh.GetInstanceTransform(i));
        }
        _toppling.Clear(); _treesSeen = 0;
        UpdateTrees(quiet: true);
    }

    private void UpdateTrees(bool quiet = false)
    {
        if (Simulation is not { } battle) return;
        var felled = battle.FelledTrees;
        if (_treesSeen > felled.Count) _treesSeen = 0;
        var palette = BattlefieldTerrainView.For(battle.Terrain.Biome);
        var sounded = 0;
        for (; _treesSeen < felled.Count; _treesSeen++)
        {
            var tree = felled[_treesSeen];
            _toppling.Add(tree);
            if (quiet || battle.Clock - tree.Time > TreeFallSeconds) continue;
            var position = battle.Terrain.Trees[tree.Tree].Position; var scale = battle.Terrain.Trees[tree.Tree].Scale;
            // Leaves burst from the crown. A mech ploughing through woods sounds only a couple of crashes a frame.
            AddDust(position, 6 * scale, palette.Foliage, 9 * scale);
            if (sounded++ < 2) _audio.Play(Cue.TreeFall, World(position, battle.Terrain.HeightAt(position) + 4), 1.15f - .3f * (scale - .8f));
        }
        for (var i = _toppling.Count - 1; i >= 0; i--)
        {
            var tree = _toppling[i];
            var progress = Math.Clamp((float)(battle.Clock - tree.Time) / TreeFallSeconds, 0, 1);
            if (_treeInstances.TryGetValue(tree.Tree, out var drawn))
            {
                var start = drawn.Base;
                // Tips over about its base like a falling pole, quickening as it goes.
                var axis = Vector3.Up.Cross(new Vector3(tree.Direction.X, 0, tree.Direction.Y)).Normalized();
                var tilt = new Basis(axis, FallenTilt * progress * progress);
                drawn.Mesh.SetInstanceTransform(drawn.Instance, new Transform3D(tilt * start.Basis, start.Origin));
            }
            if (progress >= 1) _toppling.RemoveAt(i);
        }
    }
}
