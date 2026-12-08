using Godot;

namespace Mech.Tests;

/// <summary>Queued Move and Follow orders, and mechs dropping defeated opponents as targets. Engine-free.</summary>
internal static partial class CombatChecks
{
    private static CombatSimulation Calm(int count = 1, string definition = "jenner")
    {
        var sim = Battle(count, definition); sim.EnemyAiEnabled = false;
        foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
        return sim;
    }
    private static void Disable(CombatUnit unit)
    {
        foreach (var leg in new[] { MechLocation.LeftLeg, MechLocation.RightLeg })
            unit.ApplyDamage(leg, unit.Locations[leg].Armor + unit.Locations[leg].Structure);
    }

    private static void CheckOrderQueue(Action<bool, string> check)
    {
        var sim = Calm(); var f = Friendly(sim); f.Position = Vector2.Zero; f.Facing = Vector2.Up;
        var (first, second, third) = (new Vector2(0, -300), new Vector2(0, -600), new Vector2(300, -600));
        // The enemy stands within sensor range; its pilot's Sensors may take a moment to see through.
        var enemy = Enemy(sim); enemy.Position = new Vector2(-700, -300);
        sim.Paused = false; sim.Advance(CombatRules.DetectionDelay(f, enemy) + .1); sim.Paused = true;
        sim.Execute(new MoveCommand([f.Id], first, true));
        check(f.Order == CombatOrder.Move && f.Destination == first && f.QueuedOrders.Count == 0, "an idle mech starts a queued Move at once, while paused");
        sim.Execute(new MoveCommand([f.Id], second, true)); sim.Execute(new MoveCommand([f.Id], third, true));
        check(f.Destination == first && f.QueuedOrders.Select(order => order.Point).SequenceEqual([second, third]),
            "further Moves wait behind the current one, in order");
        f.MaintainRange = true; f.PreferredDistance = 200; sim.SetPriority([f.Id], enemy.Id);
        check(f.QueuedOrders.Count == 2, "a priority target leaves the queue alone");
        sim.Paused = false;
        var slowest = float.MaxValue; var held = false; var reached = new List<Vector2>();
        for (var step = 0; step < 3000 && f.Destination != third; step++)
        {
            sim.Advance(.05); held |= f.Order == CombatOrder.Hold;
            if (f.Position.DistanceTo(first) < 60) slowest = Math.Min(slowest, f.CurrentSpeed);
            if (f.Position.DistanceTo(first) <= CombatRules.QueuedArrival + 3 && reached.Count == 0) reached.Add(first);
            if (f.Position.DistanceTo(second) <= CombatRules.QueuedArrival + 3 && reached.Count == 1) reached.Add(second);
        }
        check(reached.Count == 2 && f.Destination == third && f.QueuedOrders.Count == 0, "the mech visits each queued point in turn");
        check(!held && slowest > 2, $"it passes a queued point straight ahead without stopping or returning to Maintain Range (slowest {slowest:0.0} m/s)");
        for (var step = 0; step < 1500 && f.Order == CombatOrder.Move; step++) sim.Advance(.05);
        check(f.Order == CombatOrder.Hold && f.Position.DistanceTo(third) < 7, $"the last order ends at its point ({f.Position})");
        sim.Advance(5);
        check(f.Position.DistanceTo(enemy.Position) < third.DistanceTo(enemy.Position) - 20, "Maintain Range resumes once the queue is done");

        sim = Calm(); f = Friendly(sim); f.Position = Vector2.Zero;
        sim.Move([f.Id], first);
        for (var i = 0; i < 25; i++) sim.QueueMove([f.Id], new Vector2(i * 10, 600));
        check(f.QueuedOrders.Count == CombatRules.OrderQueueLimit && CombatRules.OrderQueueLimit == 20 && f.OrderQueueFull
            && f.QueuedOrders[^1].Point == new Vector2(190, 600) && f.Destination == first, "20 orders wait besides the current one; more are ignored");
        sim.Move([f.Id], second);
        check(f.QueuedOrders.Count == 0 && f.Destination == second, "a plain Move clears the queue");
        sim.QueueMove([f.Id], third); sim.Hold([f.Id]);
        check(f.QueuedOrders.Count == 0 && f.Order == CombatOrder.Hold, "Stop clears the queue");
        sim.Move([f.Id], first); sim.QueueMove([f.Id], third); sim.Jump([f.Id], new Vector2(0, 60));
        check(f.Airborne && f.QueuedOrders.Count == 0 && f.Order == CombatOrder.Hold, "a jump clears the queue");
        sim.QueueMove([f.Id], third); sim.Paused = false; sim.Advance(8);
        check(!f.Airborne && f.Order == CombatOrder.Move && f.Destination == third, "a Move queued in flight is carried out after landing");
        sim.QueueMove([f.Id], first); f.FallProne(sim.Elapsed); f.AddHeat(60); f.CheckShutdown(); sim.Advance(.1);
        check(f.Shutdown && f.Prone && f.QueuedOrders.Count == 1, "a shutdown or knockdown keeps the queue");
        Disable(f); sim.Advance(.1);
        check(f.Defeated && f.QueuedOrders.Count == 0, "a defeated mech's queue is cleared");

        sim = Calm(3); var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        sim.Move(friends.Select(unit => unit.Id), first); sim.QueueMove(friends.Select(unit => unit.Id), third);
        check(friends.Select(unit => unit.QueuedOrders.Single().Point).Distinct().Count() == 3, "a group gets separate spots at each queued point");
        sim.Execute(new MoveCommand([Enemy(sim).Id], Vector2.Zero, true));
        check(Enemy(sim).QueuedOrders.Count == 0, "a player queues only for their own lance");

        // Follow: a plain one gives way to the first queued order; a queued one lasts until the mech has caught up.
        sim = Calm(2); f = Friendly(sim); var leader = sim.Units.Last(unit => unit.Side == CombatSide.Friendly);
        f.Position = new Vector2(0, 500); leader.Position = Vector2.Zero; f.Facing = Vector2.Up;
        sim.Follow([f.Id], leader.Id); sim.QueueMove([f.Id], third);
        check(f.Order == CombatOrder.Move && f.Destination == third && f.FollowTarget is null, "a queued Move replaces a plain Follow at once");
        sim.Move([f.Id], new Vector2(100, 500)); sim.Execute(new FollowCommand([f.Id, leader.Id], leader.Id, true)); sim.QueueMove([f.Id], new Vector2(0, 600));
        check(f.Order == CombatOrder.Move && f.QueuedOrders.Count == 2 && f.QueuedOrders[0].Follow == leader.Id && leader.QueuedOrders.Count == 0
            && leader.Order == CombatOrder.Hold, "a Follow is queued behind a Move, and never of the mech itself");
        sim.Paused = false; var closest = float.MaxValue; var followed = false;
        for (var step = 0; step < 3000 && f.Order != CombatOrder.Hold; step++)
        {
            sim.Advance(.05); followed |= f.Order == CombatOrder.Follow && f.FollowTarget == leader.Id;
            closest = Math.Min(closest, f.Position.DistanceTo(leader.Position));
        }
        check(followed && closest <= CombatRules.FollowCaughtUp && f.Position.DistanceTo(new Vector2(0, 600)) < 7,
            $"a queued Follow with orders behind it ends once the mech has caught up (closest {closest:0})");
        sim.QueueFollow([f.Id], leader.Id); sim.Advance(60);
        check(f.Order == CombatOrder.Follow && f.FollowTarget == leader.Id, "a queued Follow with nothing behind it carries on");
        sim.Move([leader.Id], new Vector2(0, -1500)); sim.QueueMove([f.Id], new Vector2(600, 600));
        sim.Hold([f.Id]); sim.Move([f.Id], new Vector2(0, 700)); sim.QueueFollow([f.Id], leader.Id); sim.QueueMove([f.Id], third);
        Disable(leader); sim.Advance(.1);
        check(f.Order == CombatOrder.Move && f.QueuedOrders.Single().Point == third, "a queued Follow of a defeated mech is dropped, keeping the rest");
        sim.QueueFollow([f.Id], leader.Id);
        check(f.QueuedOrders.Count == 1, "a defeated mech cannot be queued to follow");
        sim = Calm(2); f = Friendly(sim); leader = sim.Units.Last(unit => unit.Side == CombatSide.Friendly);
        f.Position = new Vector2(0, 900); leader.Position = Vector2.Zero;
        sim.QueueFollow([f.Id], leader.Id); sim.QueueMove([f.Id], third); Disable(leader); sim.Paused = false; sim.Advance(.1);
        check(f.Order == CombatOrder.Move && f.Destination == third, "losing the leader starts the next queued order");

        sim = Calm(2); var replica = Calm(2); replica.BecomeReplica(); f = Friendly(sim); leader = sim.Units.Last(unit => unit.Side == CombatSide.Friendly);
        sim.Move([f.Id], first); sim.QueueMove([f.Id], second); sim.QueueFollow([f.Id], leader.Id);
        replica.Apply(((BattleStateMessage)NetProtocol.Decode(NetProtocol.Encode(new BattleStateMessage(sim.State())))!).State);
        check(Friendly(replica).QueuedOrders.SequenceEqual(f.QueuedOrders) && f.QueuedOrders.Count == 2, "a co-op replica takes on the queue");
    }

    private static void CheckDefeatedFocus(Action<bool, string> check)
    {
        foreach (var how in new[] { "ejected", "disabled", "destroyed", "surrendered" })
        {
            var sim = Battle(2); Arrange(sim); var f = Friendly(sim); var e = Enemy(sim);
            foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
            sim.SetPriority([f.Id], e.Id); sim.Attack([e.Id], f.Id); e.PriorityTarget = f.Id; e.TacticalTarget = f.Id;
            sim.Paused = false; sim.Advance(.05);
            check(f.CurrentTarget == e.Id && e.CurrentTarget == f.Id && e.Order == CombatOrder.Attack, "both mechs track each other first");
            var victim = how == "surrendered" ? e : f; var other = victim == e ? f : e;
            if (how == "ejected")
            {
                // Orders take effect while paused, before another step.
                sim.Paused = true; sim.Execute(new EjectCommand([f.Id]));
            }
            else if (how == "surrendered") sim.AnswerSurrender(e.Id, true);
            else { if (how == "disabled") Disable(victim); else victim.ApplyDamage(MechLocation.CenterTorso, 10000); sim.Advance(.05); }
            check(victim.Defeated && other.PriorityTarget is null && other.AttackTarget is null && other.CurrentTarget is null
                && other.CurrentRearTarget is null && other.TacticalTarget is null && other.Order != CombatOrder.Attack,
                $"an opposing mech loses focus on a mech that was {how}");
        }
        // Maintain Range no longer carries a mech to a defeated priority target it cannot see.
        var lost = Battle(); Arrange(lost, 900); var hunter = Friendly(lost); var prey = Enemy(lost);
        hunter.Firing = prey.Firing = FiringMode.HoldFire; hunter.PreferredDistance = 200; lost.SetPriority([hunter.Id], prey.Id);
        prey.Position = new Vector2(-2700, 2700); lost.RefreshDetection(); prey.Fled = true; lost.Paused = false;
        var from = hunter.Position; lost.Advance(3);
        check(hunter.PriorityTarget is null && hunter.Position.DistanceTo(from) < 1, "Maintain Range ends with its priority target's defeat, seen or not");
        var moving = Battle(2); Arrange(moving); var mover = Friendly(moving); moving.SetPriority([mover.Id], Enemy(moving).Id);
        moving.Move([mover.Id], new Vector2(0, -600)); moving.Paused = false; Disable(Enemy(moving)); moving.Advance(.1);
        check(mover.PriorityTarget is null && mover.Order == CombatOrder.Move, "a Move carries on when its mech's priority target is defeated");
    }
}
