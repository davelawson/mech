using Godot;

namespace Mech;

/// <summary>A tree a mech knocked down at <see cref="Time"/>, toppling along <see cref="Direction"/>.</summary>
public sealed record FelledTree(int Tree, Vector2 Direction, double Time);

/// <summary>Trees in battle: a mech that meets a trunk knocks the tree down, losing speed as it walks into it; a mech landing from a
/// jump, falling or lying as a wreck flattens the trees beneath it. A fallen tree gives no cover and counts for no vegetation.
/// Numbers are recorded in docs/combat-tuning.md.</summary>
public sealed partial class CombatSimulation
{
    private bool[]? _fallen;
    private readonly List<FelledTree> _felled = [];
    /// <summary>Mechs lying on the ground, whose bodies have already flattened the trees beneath them.</summary>
    private readonly HashSet<string> _lying = [];

    /// <summary>Every tree knocked down so far, in order.</summary>
    public IReadOnlyList<FelledTree> FelledTrees => _felled;
    /// <summary>Knocked-down trees by index, or null while every tree stands.</summary>
    internal bool[]? Fallen => _fallen;
    public bool TreeStanding(int tree) => _fallen is null || !_fallen[tree];
    /// <summary>The standing vegetation around a mech.</summary>
    public VegetationLevel Vegetation(CombatUnit unit) => Terrain.VegetationAt(unit.Position, _fallen);
    /// <summary>The cover standing trees give a target at <paramref name="to"/> against a shot from <paramref name="from"/>.</summary>
    public float VegetationModifier(Vector2 from, Vector2 to) => Terrain.VegetationModifier(from, to, _fallen);

    /// <summary>Knocks down the standing trees a body of radius <paramref name="reach"/> meets between two points, each toppling along
    /// <paramref name="push"/> and away from the body's path. Returns how many fell.</summary>
    private int Fell(Vector2 from, Vector2 to, float reach, Vector2 push)
    {
        var count = 0;
        foreach (var tree in Terrain.TreesAlong(from, to, reach, _fallen).ToArray())
        {
            var position = Terrain.Trees[tree].Position;
            var segment = to - from;
            var nearest = segment.LengthSquared() < 1e-10f ? from : from + segment * Math.Clamp((position - from).Dot(segment) / segment.LengthSquared(), 0, 1);
            var away = position - nearest; away = away.LengthSquared() < 1e-6f ? Vector2.Zero : away.Normalized();
            var direction = push + away * .6f;
            if (direction.LengthSquared() < 1e-6f) direction = push.LengthSquared() > 1e-6f ? push : Vector2.Right;
            _fallen ??= new bool[Terrain.Trees.Count];
            _fallen[tree] = true;
            _felled.Add(new(tree, direction.Normalized(), Elapsed));
            count++;
        }
        return count;
    }

    /// <summary>The share of its speed a mech loses for each tree it walks into: a light mech is stopped short, an assault mech
    /// barely slowed.</summary>
    public static float TreeImpactLoss(int tonnage) => Math.Clamp(CombatRules.TreeImpactTons / Math.Max(1, tonnage), 0, 1);

    /// <summary>A mech moving on the ground from <paramref name="from"/> knocks down the trees in its way and loses speed for each.</summary>
    private float FellInPath(CombatUnit unit, Vector2 from, float speed)
    {
        if (Terrain.Trees.Count == 0) return speed;
        var travel = unit.Position - from;
        var hits = Fell(from, unit.Position, CombatRules.UnitRadius, travel.LengthSquared() < 1e-10f ? unit.Facing : travel.Normalized());
        return hits == 0 ? speed : speed * MathF.Pow(1 - TreeImpactLoss(unit.Spec.Tonnage), hits);
    }

    /// <summary>Flattens trees under mechs on the ground: under every standing mech's feet, such as one just dropped or landed from a
    /// jump, and along the body of a mech that has fallen or lies as a wreck.</summary>
    private void FellUnderfoot()
    {
        if (Terrain.Trees.Count == 0) return;
        foreach (var unit in Units)
        {
            if (unit.Airborne || unit.Status is CombatStatus.Inbound or CombatStatus.Extracted or CombatStatus.Fled) continue;
            var lying = unit.Prone || unit.Status == CombatStatus.Destroyed;
            if (!lying) { _lying.Remove(unit.Id); if (unit.Solid) Fell(unit.Position, unit.Position, CombatRules.UnitRadius, Vector2.Zero); continue; }
            if (_lying.Add(unit.Id)) Fell(unit.Position, unit.Position + unit.Facing * CombatRules.BodyLength, CombatRules.UnitRadius, unit.Facing);
        }
    }

    /// <summary>A replica takes on the trees the leader's battle has knocked down since <paramref name="start"/>.</summary>
    private void ApplyFelled(FelledTree[]? felled, int start)
    {
        foreach (var tree in (felled ?? []).Skip(_felled.Count - start))
        {
            if (tree.Tree < 0 || tree.Tree >= Terrain.Trees.Count) throw new ArgumentException("The battle state does not match this battle.", nameof(felled));
            _fallen ??= new bool[Terrain.Trees.Count];
            _fallen[tree.Tree] = true; _felled.Add(tree);
        }
    }
}
