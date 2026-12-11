using Godot;

namespace Mech.Tests;

/// <summary>The enemy tactics for combat vehicles (docs/combat/tactics.md#vehicles): shuttling with the front toward the target,
/// aiming with the hull, backing away in reverse, turning the front to an attacker, and hovercraft seeking water the company cannot
/// cross.</summary>
internal static partial class TacticsChecks
{
    private static CombatUnit Vehicle(string id, Vector2 position, int number = 1)
    {
        var spec = VehicleCatalog.Vehicle(id);
        return new CombatUnit($"enemy-{number}", spec, Pilot(number: number), CombatSide.Enemy,
            spec.Locations.Select(part => new LocationCondition(part.Location, part.Armor, part.RearArmor, part.Structure)),
            spec.Weapons.Select(item => item.Id).Concat(spec.Components.Select(item => item.Id)).Concat(spec.Ammo.Select(item => item.Id))
                .Select(item => new EquipmentCondition(item, ComponentCondition.Operational)),
            spec.Ammo.Select(item => new AmmoCondition(item.Id, item.Shots)), position, null);
    }
    /// <summary>How squarely a unit's nose points at another: 1 dead ahead.</summary>
    private static float Nose(CombatUnit unit, CombatUnit at) => unit.Facing.Dot((at.Position - unit.Position).Normalized());

    private static void CheckVehicleTactics(Action<bool, string> check)
    {
        CheckShuttling(check);
        CheckHullAim(check);
        CheckVehiclePullBack(check);
        CheckFrontToAttacker(check);
        CheckHoverRefuge(check);
    }

    private static void CheckShuttling(Action<bool, string> check)
    {
        // In range, a tank drives forward and back along the line to its target rather than strafing round it, its front toward it.
        var tank = Vehicle("scorpion", Vector2.Zero); var mark = Friend("awesome", new(0, -tank.PreferredDistance));
        var sim = Battle(tank, mark);
        var (reversed, worst, nearest, farthest) = (false, 1f, float.MaxValue, 0f);
        for (var i = 0; i < 400; i++)
        {
            sim.Advance(.05);
            reversed |= tank.Gait == Gait.Reverse;
            if (i > 60) worst = Math.Min(worst, Nose(tank, mark));
            var distance = tank.Position.DistanceTo(mark.Position);
            nearest = Math.Min(nearest, distance); farthest = Math.Max(farthest, distance);
        }
        check(tank.Shuttles && tank.AiMove == AiMovement.Point && Math.Abs(tank.Position.X) < 15 && farthest - nearest > 40 && reversed,
            $"in range, a tank shuttles forward and back along the line to its target ({nearest:0}–{farthest:0} m, {Math.Abs(tank.Position.X):0} m aside)");
        check(worst > .95f, $"and keeps its front toward it all the while (worst {Mathf.RadToDeg(Mathf.Acos(Math.Clamp(worst, -1, 1))):0}° off)");
        check(nearest >= tank.PreferredDistance - CombatRules.RangeBand && farthest <= tank.PreferredDistance + CombatRules.RangeBand,
            "within the range band of its preferred distance");

        // A hovercraft whose guns ride a turret strafes as a mech does.
        var hover = Vehicle("condor", Vector2.Zero); mark = Friend("awesome", new(0, -hover.PreferredDistance));
        sim = Battle(hover, mark); sim.Advance(6);
        check(!hover.Shuttles && hover.AiMove == AiMovement.Point && Math.Abs(hover.Position.X) > 40,
            $"a turreted hovercraft strafes round its target ({Math.Abs(hover.Position.X):0} m aside)");
    }

    private static void CheckHullAim(Action<bool, string> check)
    {
        // Guns that turn only with the hull: no turret, a jammed or lost turret, or no usable gun left on it.
        var hetzer = Vehicle("hetzer", Vector2.Zero); var scorpion = Vehicle("scorpion", Vector2.Zero, 2);
        var harasser = Vehicle("harasser-lrm", Vector2.Zero, 3); var condor = Vehicle("condor", Vector2.Zero, 4);
        check(hetzer.AimsWithHull && harasser.AimsWithHull && harasser.Shuttles && !scorpion.AimsWithHull && !condor.AimsWithHull,
            "turretless vehicles aim with the hull, and even a turretless hovercraft shuttles");
        condor.TurretJammed = true;
        check(condor.AimsWithHull && condor.Shuttles, "a jammed turret leaves a hovercraft aiming with its hull");
        scorpion.Locations[MechLocation.Turret].Armor = 0; scorpion.Locations[MechLocation.Turret].Structure = 0;
        check(scorpion.AimsWithHull, "so does a turret blown off");

        // A turretless assault gun brings its bow gun to bear as it shuttles, and fires.
        var mark = Friend("awesome", new(0, -hetzer.PreferredDistance));
        hetzer.Facing = Vector2.Right; mark.Facing = Vector2.Down;
        var sim = new CombatSimulation([hetzer, mark], 41, null) { NerveChecksEnabled = false, Paused = false };
        mark.Firing = FiringMode.HoldFire; sim.RefreshDetection();
        sim.Advance(12);
        check(Nose(hetzer, mark) > .95f && CombatRules.InFiringArc(hetzer, mark, hetzer.Weapons[0]) && hetzer.ShotsFired > 0,
            $"an assault gun turns its hull onto its target and fires ({hetzer.ShotsFired} shots)");
    }

    private static void CheckVehiclePullBack(Action<bool, string> check)
    {
        // A tank pulling back backs away in reverse, its front toward the enemy; a hovercraft turns and runs.
        foreach (var (id, reverse) in new[] { ("bulldog", true), ("condor", false) })
        {
            var hurt = Vehicle(id, Vector2.Zero); var mate = Vehicle(id, new(120, 0), 2);
            var mark = Friend("awesome", new(0, -hurt.PreferredDistance));
            var sim = Battle(hurt, mate, mark);
            sim.Advance(1);
            hurt.PullingBack = true; hurt.PulledBackAt = sim.Elapsed;
            sim.Advance(4);
            var backed = hurt.Position.DistanceTo(mark.Position) > hurt.PreferredDistance + 10;
            check(hurt.PullingBack && hurt.Order == CombatOrder.Move && backed && (hurt.ReverseTo == hurt.Destination) == reverse
                && (hurt.Gait == Gait.Reverse) == reverse && (reverse ? Nose(hurt, mark) > .5f : Nose(hurt, mark) < 0),
                (reverse ? "a tank pulling back reverses away, front toward the enemy" : "a hovercraft pulling back turns and runs")
                + FormattableString.Invariant($" ({Nose(hurt, mark):0.00} nose to the enemy)"));
            if (!reverse) continue;
            sim.Move([hurt.Id], new(0, 300));
            check(hurt.ReverseTo is null, "any other Move order drives forward");
        }
    }

    private static void CheckFrontToAttacker(Action<bool, string> check)
    {
        // A stopped tank turns its front armour to whoever just hit it, while its turret tracks its target; a turretless one faces
        // its target.
        foreach (var id in new[] { "bulldog", "hetzer" })
        {
            var tank = Vehicle(id, Vector2.Zero); var target = Friend("awesome", new(0, -250)); var shooter = Friend("griffin", new(250, 0), 2);
            var sim = Battle(tank, target, shooter); sim.EnemyAiEnabled = false;
            tank.Facing = Vector2.Down; tank.PriorityTarget = target.Id;
            tank.LastAttackerId = shooter.Id; tank.LastHitAt = 0;
            sim.Advance(4);
            var turret = tank.TorsoFacing.Dot((target.Position - tank.Position).Normalized());
            check(id == "bulldog" ? Nose(tank, shooter) > .95f && turret > .95f : Nose(tank, target) > .95f,
                id == "bulldog" ? "a stopped tank turns its front to its attacker, its turret on its target" : "a turretless tank faces its target");
        }
    }

    private static void CheckHoverRefuge(Action<bool, string> check)
    {
        var lake = new BattlefieldTerrain(3, [new(TerrainKind.DeepWater, Vector2.Zero, 150)], []);
        check(lake.Refuge(new(-400, 0), new(-200, 0), 100) is { } water && !lake.Passable(water) && lake.Passable(water, Mobility.Hover)
            && water.DistanceTo(new(-200, 0)) <= 100, "deep water within reach is a hovercraft's refuge");
        check(lake.Refuge(new(-400, 0), new(-400, 0), 100) is null && BattlefieldTerrain.Flat.Refuge(Vector2.Zero, Vector2.Zero, 100) is null,
            "dry ground far from water is none");

        // In range of a mech on the shore, a hovercraft strafes onto the water, where the mech cannot follow.
        var hover = Vehicle("condor", new(200, 0)); var mark = Friend("awesome", new(200 + hover.PreferredDistance, 0));
        var sim = BattleOn(lake, hover, mark);
        var onWater = !lake.Passable(hover.Position);
        check(!onWater, "the hovercraft starts on the shore");
        for (var i = 0; i < 160 && !onWater; i++) { sim.Advance(.05); onWater = !lake.Passable(hover.Position); }
        check(onWater, $"a hovercraft near its target strafes out over water the company cannot cross ({hover.Position})");
        var (stayed, travelled) = (true, 0f);
        for (var i = 0; i < 300; i++)
        {
            var before = hover.Position; sim.Advance(.05);
            stayed &= lake.OnRefuge(hover.Position); travelled += before.DistanceTo(hover.Position);
        }
        check(stayed && travelled > 60 && hover.AiMove == AiMovement.Point,
            $"and keeps strafing on it, turning back at the shore ({travelled:0} m in 15 s, now {hover.Position})");

        // Its routes run along such water where it is about as quick.
        var bay = new BattlefieldTerrain(3, [new(TerrainKind.DeepWater, new(0, -260), 220)], []);
        static bool Wet(BattlefieldTerrain terrain, Vector2 from, IReadOnlyList<Vector2> route) => route.Prepend(from).Zip(route)
            .Any(leg => Enumerable.Range(0, 20).Any(step => !terrain.Passable(leg.First.Lerp(leg.Second, step / 20f))));
        var route = bay.FindPath(new(-500, 0), new(500, 0), Mobility.Hover);
        var legged = bay.FindPath(new(-500, 0), new(500, 0));
        check(Wet(bay, new(-500, 0), route) && legged.Count == 1, "a hovercraft's route crosses a bay a mech's way skirts, where that is little longer");
    }
}
