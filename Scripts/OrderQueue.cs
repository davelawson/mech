using Godot;

namespace Mech;

/// <summary>An order waiting in a mech's queue: a Follow of a friendly mech, or a Move to a point when there is none.</summary>
public sealed record QueuedOrder(Vector2 Point, string? Follow = null);

public static partial class CombatRules
{
    /// <summary>How many orders a mech's queue holds, besides the one it is carrying out.</summary>
    public const int OrderQueueLimit = 20;
    /// <summary>A mech this near a point with more orders queued behind it goes straight on, as at a bend in its route.</summary>
    public const float QueuedArrival = 16.5f;
    /// <summary>A queued Follow with orders behind it ends once the mech is this near its leader.</summary>
    public const float FollowCaughtUp = FollowDistance * 1.5f;
}

public sealed partial class CombatUnit
{
    /// <summary>The orders waiting behind the current one, first to last. Empty whenever the mech holds.</summary>
    public IReadOnlyList<QueuedOrder> QueuedOrders { get; internal set; } = [];
    public bool OrderQueueFull => QueuedOrders.Count >= CombatRules.OrderQueueLimit;
    /// <summary>The current Follow came from the queue, so orders behind it wait until the mech has caught up. A plain Follow gives
    /// way to the first order queued.</summary>
    internal bool FollowQueued { get; set; }
}

public sealed partial class CombatSimulation
{
    /// <summary>Queues a Move behind each unit's other orders, or starts it at once when nothing is under way. A full queue ignores it.</summary>
    public void QueueMove(IEnumerable<string> ids, Vector2 destination)
    {
        var group = ids.Distinct().Select(Unit).Where(CanQueue).ToArray();
        var goals = SeparateGoals(group, destination, LastQueuedPoint);
        for (var i = 0; i < group.Length; i++) Queue(group[i], new QueuedOrder(goals[i]));
    }
    /// <summary>Queues a Follow, as <see cref="QueueMove"/> does a Move.</summary>
    public void QueueFollow(IEnumerable<string> ids, string targetId)
    {
        var target = Unit(targetId);
        if (target.Defeated) return;
        foreach (var unit in ids.Distinct().Select(Unit).Where(item => CanQueue(item) && item.Side == target.Side && item != target))
            Queue(unit, new QueuedOrder(target.Position, targetId));
    }
    private static bool CanQueue(CombatUnit unit) => !unit.Defeated && !unit.OrderQueueFull;
    private void Queue(CombatUnit unit, QueuedOrder order)
    {
        unit.QueuedOrders = [.. unit.QueuedOrders, order];
        if (unit.Order != CombatOrder.Move && !(unit.Order == CombatOrder.Follow && unit.FollowQueued)) StartNextOrder(unit);
    }
    /// <summary>Where a unit stands once its current and queued orders are done, as far as is known now.</summary>
    private Vector2 LastQueuedPoint(CombatUnit unit)
    {
        if (unit.QueuedOrders.Count > 0)
            return unit.QueuedOrders[^1] is { Follow: { } leader } ? Unit(leader).Position : unit.QueuedOrders[^1].Point;
        return unit.Order == CombatOrder.Move ? unit.Destination
            : unit.Order == CombatOrder.Follow && unit.FollowQueued && unit.FollowTarget is { } current ? Unit(current).Position : unit.Position;
    }
    /// <summary>Starts the first waiting order still possible; false with none left.</summary>
    private bool StartNextOrder(CombatUnit unit)
    {
        while (unit.QueuedOrders.Count > 0)
        {
            var next = unit.QueuedOrders[0]; unit.QueuedOrders = [.. unit.QueuedOrders.Skip(1)];
            if (next.Follow is { } leader && Unit(leader).Defeated) continue;
            unit.Order = next.Follow is null ? CombatOrder.Move : CombatOrder.Follow;
            unit.FollowTarget = next.Follow; unit.FollowQueued = next.Follow is not null; unit.AttackTarget = null;
            if (next.Follow is null) unit.Destination = next.Point;
            unit.Route = Array.Empty<Vector2>();
            return true;
        }
        return false;
    }
    /// <summary>Moves on from a reached point, or a caught-up leader, to the orders behind it without stopping.</summary>
    private void AdvanceQueue(CombatUnit unit)
    {
        while (unit.QueuedOrders.Count > 0
            && (unit.Order == CombatOrder.Move && unit.Position.DistanceTo(unit.Destination) < CombatRules.QueuedArrival
                || unit.Order == CombatOrder.Follow && unit.FollowQueued && unit.FollowTarget is { } leader
                && unit.Position.DistanceTo(Unit(leader).Position) <= CombatRules.FollowCaughtUp)
            && StartNextOrder(unit)) { }
    }
    /// <summary>No mech keeps its focus on a defeated opponent: it is dropped as priority, attack, aim and tactical target. A defeated
    /// mech's own targets and queue go too, and nobody queues a Follow of it.</summary>
    private void ForgetDefeated()
    {
        bool Gone(string? id) => id is not null && Unit(id).Defeated;
        foreach (var unit in Units)
        {
            if (unit.Defeated)
            {
                unit.SnapTarget = unit.PriorityTarget = unit.AttackTarget = unit.CurrentTarget = unit.CurrentRearTarget = unit.TacticalTarget = null;
                unit.QueuedOrders = [];
                continue;
            }
            if (Gone(unit.SnapTarget)) unit.SnapTarget = null;
            if (Gone(unit.PriorityTarget)) unit.PriorityTarget = null;
            if (Gone(unit.CurrentTarget)) unit.CurrentTarget = null;
            if (Gone(unit.CurrentRearTarget)) unit.CurrentRearTarget = null;
            if (Gone(unit.TacticalTarget)) unit.TacticalTarget = null;
            if (Gone(unit.AttackTarget))
            {
                unit.AttackTarget = null;
                if (unit.Order == CombatOrder.Attack) unit.Order = CombatOrder.Hold;
            }
            if (unit.QueuedOrders.Any(item => Gone(item.Follow))) unit.QueuedOrders = [.. unit.QueuedOrders.Where(item => !Gone(item.Follow))];
        }
        foreach (var group in _tacticalGroups) if (Gone(group.Focus)) group.Focus = null;
    }
}
