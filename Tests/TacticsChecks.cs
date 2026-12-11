using Godot;

namespace Mech.Tests;

/// <summary>The enemy AI's group tactics: lances, route-search throttling, what the AI may know, focus fire and target switching,
/// movement, cohesion, pulling back and routing, roles, adaptive heat and ammo, and covering a mate. Engine-free; flat ground unless a check needs terrain.</summary>
internal static partial class TacticsChecks
{
    private static WarriorSpec Pilot(WarriorExperience rank = WarriorExperience.Lieutenant, int number = 1) => MissionTuning.EnemyPilot(rank, number);

    private static CombatUnit Mech(string id, string chassis, CombatSide side, Vector2 position, WarriorSpec? pilot = null, int? group = null, int? wave = null)
    {
        var spec = DraftCatalog.Mech(chassis);
        return new CombatUnit(id, spec, pilot ?? (side == CombatSide.Enemy ? Pilot() : TestPilots.Warriors[0]), side,
            spec.Locations.Select(part => new LocationCondition(part.Location, part.Armor, part.RearArmor, part.Structure)),
            spec.Weapons.Select(item => item.Id).Concat(spec.Components.Select(item => item.Id)).Concat(spec.Ammo.Select(item => item.Id))
                .Select(item => new EquipmentCondition(item, ComponentCondition.Operational)),
            spec.Ammo.Select(item => new AmmoCondition(item.Id, item.Shots)), position, side == CombatSide.Friendly ? 0 : null, group) { Wave = wave };
    }
    private static CombatUnit Enemy(string chassis, Vector2 position, WarriorExperience rank = WarriorExperience.Lieutenant, int number = 1) =>
        Mech($"enemy-{number}", chassis, CombatSide.Enemy, position, Pilot(rank, number));
    private static CombatUnit Friend(string chassis, Vector2 position, int number = 1) =>
        Mech($"mech-{number}", chassis, CombatSide.Friendly, position, TestPilots.Warriors[number - 1]);

    /// <summary>A running battle on flat ground with steady pilots, the company holding its fire.</summary>
    private static CombatSimulation Battle(params CombatUnit[] units) => BattleOn(null, units);
    private static CombatSimulation BattleOn(BattlefieldTerrain? terrain, params CombatUnit[] units)
    {
        foreach (var unit in units)
        {
            unit.Facing = (units.Where(other => other.Side != unit.Side).Select(other => other.Position).DefaultIfEmpty(Vector2.Zero).First() - unit.Position).Normalized();
            if (unit.Side == CombatSide.Friendly) unit.Firing = FiringMode.HoldFire;
        }
        var sim = new CombatSimulation(units, 41, terrain) { NerveChecksEnabled = false, Paused = false };
        sim.RefreshDetection();
        return sim;
    }

    public static void Run(Action<bool, string> check)
    {
        CheckGroups(check);
        CheckRouteThrottle(check);
        CheckKnowledge(check);
        CheckFocus(check);
        CheckSwitching(check);
        CheckMovement(check);
        CheckCohesion(check);
        CheckPullBack(check);
        CheckRout(check);
        CheckRanks(check);
        CheckRoles(check);
        CheckFireSupport(check);
        CheckScouts(check);
        CheckHeatLimit(check);
        CheckAmmoEconomy(check);
        CheckProtection(check);
        CheckVehicleTactics(check);
    }

    private static void CheckGroups(Action<bool, string> check)
    {
        // Heaviest first, dealt into as few lances of four as hold them: Awesome, Catapult, Griffin, Jenner, Locust go A, B, A, B, A.
        var dealt = Battle(Enemy("locust", new(0, 0), number: 1), Enemy("griffin", new(100, 0), number: 2), Enemy("awesome", new(200, 0), number: 3),
            Enemy("jenner", new(300, 0), number: 4), Enemy("catapult", new(400, 0), number: 5));
        var lances = dealt.Units.GroupBy(unit => unit.TacticalGroup).ToDictionary(lance => lance.Key!.Value, lance => lance.Select(unit => unit.Spec.Chassis).ToArray());
        check(lances.Count == 2 && lances[0].SequenceEqual(["Locust", "Griffin", "Awesome"]) && lances[1].SequenceEqual(["Jenner", "Catapult"]),
            $"five enemies make two lances, dealt heaviest first ({string.Join(" / ", lances.Values.Select(lance => string.Join(", ", lance)))})");
        check(dealt.Units.All(unit => unit.Group is null), "a standard battle's lances leave the patrol group unset, so its results keep one Opposition table");

        var patrol = Battle(Mech("enemy-1", "locust", CombatSide.Enemy, new(0, 0), group: 1), Mech("enemy-2", "jenner", CombatSide.Enemy, new(50, 0), group: 0),
            Mech("enemy-3", "griffin", CombatSide.Enemy, new(100, 0), group: 1));
        check(patrol.Units[0].TacticalGroup == patrol.Units[2].TacticalGroup && patrol.Units[1].TacticalGroup != patrol.Units[0].TacticalGroup
            && patrol.Units.All(unit => unit.Group is not null), "a patrol's enemy groups are its tactical groups, unchanged");

        var hold = Battle([.. Enumerable.Range(1, 5).Select(i => Mech($"enemy-{i}", "jenner", CombatSide.Enemy, new(i * 50, 0), Pilot(number: i), wave: 0)),
            Mech("enemy-6", "locust", CombatSide.Enemy, new(0, 400), Pilot(number: 6), wave: 1), Mech("enemy-7", "locust", CombatSide.Enemy, new(50, 400), Pilot(number: 7), wave: 1)]);
        var garrison = hold.Units.Where(unit => unit.Wave == 0).Select(unit => unit.TacticalGroup).Distinct().ToArray();
        var wave = hold.Units.Where(unit => unit.Wave == 1).Select(unit => unit.TacticalGroup).Distinct().ToArray();
        check(garrison.Length == 2 && wave.Length == 1 && !garrison.Contains(wave[0]), "a garrison of five forms two lances, and each wave its own");

        // A mission's opposition of six lands as two lances, each around its own drop site.
        var roster = ForceRoster.Create("Lances", [DraftCatalog.Mech("griffin")], TestPilots.Warriors.Take(1));
        roster.Assign(roster.Mechs[0].Id, roster.Warriors[0].Id);
        EnemyMech[] six = [.. new[] { "locust", "jenner", "griffin", "wolverine", "catapult", "awesome" }.Select(mech => new EnemyMech(mech, WarriorExperience.Sergeant))];
        var offer = new MissionOffer("offer-1", "Raid", "Briefing.", "Destroy", StarChart.Instance.StartingSystemId, Campaign.StartDate, six, 100_000, 0, 0,
            Party.Of(Faction.Steiner), Party.Pirates, MissionKind.Raid);
        var raid = CombatSimulation.DeployMissionOnTerrain(roster, [roster.Mechs[0].Id], offer, 5, 183, Biome.Grassland, terrain: BattlefieldTerrain.Flat);
        var landed = raid.Units.Where(unit => unit.Side == CombatSide.Enemy).GroupBy(unit => unit.TacticalGroup).ToArray();
        check(landed.Length == 2 && landed.All(lance => lance.All(unit => lance.All(other => other.Position.DistanceTo(unit.Position) <= CombatRules.DropSiteRadius * 2 + 1))),
            "each lance of a mission's opposition lands together on its own drop site");
    }

    private static void CheckRouteThrottle(Action<bool, string> check)
    {
        // Standing inside a rock, a mech can find no route anywhere.
        var rock = new BattlefieldTerrain(1, [new(TerrainKind.Rock, Vector2.Zero, 60, 120)], []);
        var stuck = Friend("griffin", Vector2.Zero);
        var sim = new CombatSimulation([stuck, Enemy("griffin", new(0, 2800))], 41, rock) { EnemyAiEnabled = false, NerveChecksEnabled = false, Paused = false };
        // A Move order resolves its goal to where the mech stands; the AI's goals are not resolved first.
        stuck.Order = CombatOrder.Move; stuck.Destination = new Vector2(500, 0);
        sim.Advance(10);
        check(stuck.PathPlans is >= 9 and <= 11, $"a mech that can find no route searches about once a second, not every step ({stuck.PathPlans} searches in 10 s)");
        var free = Friend("griffin", new(-500, 0));
        var open = new CombatSimulation([free, Enemy("griffin", new(0, 2800))], 41, rock) { EnemyAiEnabled = false, NerveChecksEnabled = false, Paused = false };
        open.Move([free.Id], new Vector2(500, 0)); open.Advance(.05);
        check(free.PathPlans == 1 && free.Route.Count > 0, "a mech with a route plans it at once");

        // Five mechs ordered round the rock at once: two searches run in each step, and the rest wait their turn.
        var lance = Enumerable.Range(1, 5).Select(i => Friend("griffin", new(-500, i * 40 - 120), i)).ToArray();
        var queued = new CombatSimulation([.. lance, Enemy("griffin", new(0, 2800))], 41, rock) { EnemyAiEnabled = false, NerveChecksEnabled = false, Paused = false };
        queued.Move(lance.Select(unit => unit.Id), new Vector2(500, 0)); queued.Advance(.05);
        var first = lance.Sum(unit => unit.PathPlans);
        queued.Advance(.1);
        check(first == CombatRules.RouteSearchesPerStep && lance.All(unit => unit.PathPlans == 1 && unit.Route.Count > 0),
            $"no more than {CombatRules.RouteSearchesPerStep} route searches run in a step; the others follow in the next steps ({first} in the first)");

        // A goal that keeps moving is replanned at most twice a second.
        var chaser = Friend("griffin", new(-500, 0));
        var chase = new CombatSimulation([chaser, Enemy("griffin", new(0, 2800))], 41, rock) { EnemyAiEnabled = false, NerveChecksEnabled = false, Paused = false };
        chase.Move([chaser.Id], new Vector2(500, 0)); chase.Advance(.05);
        for (var step = 1; step <= 40; step++) { chaser.Destination = new Vector2(500, step * 25); chase.Advance(.05); }
        check(chaser.PathPlans is >= 4 and <= 6, $"a mech whose goal keeps moving replans about twice a second, not every step ({chaser.PathPlans} searches in 2 s)");

        // Already as near a goal inside the rock as it can get, a mech whose goal shifts slightly does not search again every step.
        var near = rock.ReachableDestination(new Vector2(-500, 0), Vector2.Zero);
        var waiting = Friend("griffin", near);
        var still = new CombatSimulation([waiting, Enemy("griffin", new(0, 2800))], 41, rock) { EnemyAiEnabled = false, NerveChecksEnabled = false, Paused = false };
        waiting.Order = CombatOrder.Move;
        for (var step = 0; step < 40; step++) { waiting.Destination = new Vector2(0, step * .5f); still.Advance(.05); }
        check(waiting.PathPlans is >= 1 and <= 3 && waiting.Position.DistanceTo(near) < 6,
            $"a mech already as near its goal as it can get searches about once a second ({waiting.PathPlans} searches in 2 s)");
    }

    private static void CheckKnowledge(Action<bool, string> check)
    {
        // A Lieutenant's sensors identify a standing, cold Awesome out to about 1,530 m and see its condition within half that.
        var shooter = Enemy("griffin", new(0, 1300)); var target = Friend("awesome", Vector2.Zero);
        var sim = Battle(shooter, target); sim.EnemyAiEnabled = false;
        check(sim.Detected(CombatSide.Enemy, target.Id) && !sim.DetailsVisible(CombatSide.Enemy, target.Id), "the target is identified but not seen in detail");
        var score = sim.ViewOf(shooter).Score(shooter, target, null);
        target.ApplyDamage(MechLocation.LeftTorso, 400); target.Stress = StressLevel.Panicked;
        foreach (var bin in target.Ammo.ToArray()) while (target.AmmoRemaining(target.Spec.Ammo.Single(item => item.Id == bin.Id).AmmoKind) > 0 && target.ConsumeAmmo(target.Spec.Ammo.Single(item => item.Id == bin.Id).AmmoKind)) { }
        check(sim.ViewOf(shooter).Score(shooter, target, null) == score, "damage, stress and ammunition of an identified target do not change its score");
        shooter.Position = new Vector2(0, 700); sim.RefreshDetection();
        var detailed = sim.ViewOf(shooter).Score(shooter, target, null);
        var fresh = Friend("awesome", Vector2.Zero); var compare = Battle(Enemy("griffin", new(0, 700)), fresh); compare.EnemyAiEnabled = false;
        check(sim.DetailsVisible(CombatSide.Enemy, target.Id) && detailed > compare.ViewOf(compare.Units[0]).Score(compare.Units[0], fresh, null),
            "a target seen in detail scores higher for its damage");
    }

    private static void CheckFocus(Action<bool, string> check)
    {
        // Each enemy is nearest a different company mech; the lance still fires on one.
        var left = Enemy("griffin", new(-100, 0), number: 1); var right = Enemy("griffin", new(100, 0), number: 2);
        var near = Friend("awesome", new(-200, -600), 1); var far = Friend("awesome", new(200, -600), 2);
        var sim = Battle(left, right, near, far);
        sim.Advance(.05);
        check(left.AttackTarget is not null && left.AttackTarget == right.AttackTarget && sim.TacticalGroups[0].Focus == left.AttackTarget,
            $"a lance concentrates its fire on its focus target ({left.AttackTarget}, {right.AttackTarget})");
        check(sim.Events.Any(item => !item.Public && item.Text.Contains("leads its group onto")) && !sim.Events.Any(item => item.Public && item.Text.Contains("leads its group")),
            "the focus is noted in the debug log only");
    }

    private static void CheckSwitching(Action<bool, string> check)
    {
        CombatSimulation Duel(float current, float other, double since, out CombatUnit shooter)
        {
            shooter = Enemy("griffin", Vector2.Zero);
            var sim = Battle(shooter, Friend("awesome", new(0, -current), 1), Friend("awesome", new(0, other), 2));
            shooter.TacticalTarget = "mech-1"; shooter.TargetSince = since;
            sim.Advance(.05);
            return sim;
        }
        // Scores: 160 in reach + 8 for 80 tons − 4 per 100 m. 1000 m scores 128 and 300 m scores 156: under a quarter better.
        Duel(1000, 300, -100, out var steady);
        check(steady.TacticalTarget == "mech-1" && steady.AttackTarget == "mech-1", "a target less than a quarter better does not take over");
        Duel(1000, 100, -100, out var swapped);
        check(swapped.TacticalTarget == "mech-2", "a target more than a quarter better takes over");
        Duel(1000, 100, 0, out var held);
        check(held.TacticalTarget == "mech-1", "a target is kept for at least 8 s");
        Duel(2000, 600, 0, out var lost);
        check(lost.TacticalTarget == "mech-2", "a target leaving reach is dropped at once for one in reach");
    }

    private static void CheckMovement(Action<bool, string> check)
    {
        var strafer = Enemy("griffin", Vector2.Zero); var mark = Friend("awesome", new(0, -strafer.PreferredDistance));
        var sim = Battle(strafer, mark);
        sim.Advance(6);
        var lateral = Math.Abs(strafer.Position.X);
        check(strafer.AiMove == AiMovement.Point && lateral > 40 && Math.Abs(strafer.Position.DistanceTo(mark.Position) - strafer.PreferredDistance) <= CombatRules.RangeBand
            && strafer.Movement == MovementMode.Walk, $"in range and not under fire, a mech walks sideways around its target ({lateral:0} m)");

        mark.Firing = FiringMode.FireAtWill; sim.Attack([mark.Id], strafer.Id);
        sim.Advance(3);
        check(strafer.Movement == MovementMode.Run, "under fire it runs");
        strafer.HeatLimit = CombatRules.DefaultHeatLimit; strafer.AddHeat(CombatRules.DefaultHeatLimit + 5 - strafer.Heat); sim.Advance(.5);
        check(strafer.Movement == MovementMode.Walk, "too hot to run, it walks even under fire");

        var corporal = Enemy("griffin", Vector2.Zero, WarriorExperience.Corporal); var target = Friend("awesome", new(0, -corporal.PreferredDistance));
        var line = Battle(corporal, target); line.Advance(3);
        check(corporal.AiMove == AiMovement.Keep && Math.Abs(corporal.Position.X) < 5, "a Corporal holds its range rather than strafing");

        // A Catapult told to stand off 1,000 m from a Locust, whose longest weapon reaches 702 m, stands still to fire.
        // The Locust runs hot, so the Catapult sees it that far off.
        var sniper = Enemy("catapult", Vector2.Zero); sniper.PreferredDistance = 1000; var locust = Friend("locust", new(0, -1000)); locust.AddHeat(30);
        var range = Battle(sniper, locust); range.Advance(3);
        check(sniper.AiMove == AiMovement.Still && sniper.Position.Length() < 5 && sniper.ShotsFired > 0,
            "beyond every visible enemy's reach, a mech stands still to fire");

        var closer = Enemy("griffin", Vector2.Zero); var distant = Friend("awesome", new(0, -1500));
        var closing = Battle(closer, distant); closing.Advance(.5);
        check(closer.AiMove == AiMovement.Keep && closer.AiRangeGoal is not null && closer.Movement == MovementMode.Run, "closing on a distant target, it runs");
    }

    private static void CheckCohesion(Action<bool, string> check)
    {
        // The Awesome anchors the lance; a Wolverine has strayed 800 m from it. Their target is in sight but beyond their weapons.
        var anchor = Enemy("awesome", Vector2.Zero, number: 1); var stray = Enemy("wolverine", new(800, 0), number: 2);
        // The target runs hot, so they see it that far off.
        var target = Friend("awesome", new(0, -2100)); target.AddHeat(40);
        var sim = Battle(anchor, stray, target);
        sim.Advance(.05);
        check(stray.Order == CombatOrder.Move && stray.Destination.DistanceTo(anchor.Position) <= CombatRules.CohesionRadius / 2 && stray.Movement == MovementMode.Run
            && anchor.Order == CombatOrder.Attack, "a member separated from its group runs back to it rather than starting a fight of its own");
        for (var second = 0; second < 60; second++) { target.AddHeat(40 - target.Heat); sim.Advance(1); }
        check(stray.Order == CombatOrder.Attack && stray.Position.DistanceTo(anchor.Position) <= CombatRules.CohesionRadius,
            "back with its group, it engages again");

        // Out of contact, a lance of an Awesome and a Phoenix Hawk advances at the Awesome's walking speed.
        var slow = Enemy("awesome", new(0, 1500), number: 1); var fast = Enemy("phoenix-hawk", new(200, 1500), number: 2);
        var advance = Battle(slow, fast, Friend("locust", new(0, -1500)));
        advance.Advance(1);
        check(!advance.Detected(CombatSide.Enemy, "mech-1") && fast.Order == CombatOrder.Move && Math.Abs(fast.DesiredSpeed - slow.CurrentWalkingSpeed) < .01f
            && fast.Destination.Y == 0 && Math.Abs(fast.Destination.X - slow.Destination.X - CombatRules.AdvanceSpacing) < 1,
            "out of contact, a lance advances side by side in its anchor's lane, at its slowest member's walking speed");

        // Lances A (Awesome, Griffin, Locust) and B (Catapult, Jenner): with the Jenner gone, the Catapult joins A.
        var units = new[] { Enemy("awesome", new(0, 0), number: 1), Enemy("catapult", new(300, 0), number: 2), Enemy("griffin", new(-150, 0), number: 3),
            Enemy("jenner", new(450, 0), number: 4), Enemy("locust", new(-300, 0), number: 5), Friend("awesome", new(0, -900)) };
        var join = Battle(units);
        var lanceA = units[0].TacticalGroup; var lanceB = units[1].TacticalGroup;
        units[3].ApplyDamage(MechLocation.CenterTorso, 100_000);
        join.Advance(.05);
        check(lanceA != lanceB && units[1].TacticalGroup == lanceA && join.Events.Any(item => !item.Public && item.Text.Contains("joins another group")),
            "the last survivor of a lance joins the nearest other lance");
        var alone = new[] { Enemy("awesome", new(-2000, 0), number: 1), Enemy("catapult", new(2000, 0), number: 2), Enemy("griffin", new(-2000, 100), number: 3),
            Enemy("jenner", new(2000, 100), number: 4), Enemy("locust", new(-2000, 200), number: 5), Friend("awesome", new(0, -900)) };
        var apart = Battle(alone);
        alone[3].ApplyDamage(MechLocation.CenterTorso, 100_000); apart.Advance(.05);
        check(alone[1].TacticalGroup != alone[0].TacticalGroup, "a survivor with no other lance within reach fights on alone");
    }

    private static void CheckPullBack(Action<bool, string> check)
    {
        CombatSimulation Pair(WarriorExperience rank, out CombatUnit hurt, out CombatUnit mate, out CombatUnit foe)
        {
            hurt = Enemy("wolverine", new(-60, 0), rank, 1); mate = Enemy("wolverine", new(60, 0), rank, 2); foe = Friend("awesome", new(0, -600));
            return Battle(hurt, mate, foe);
        }
        var sim = Pair(WarriorExperience.Lieutenant, out var hurt, out var mate, out var foe);
        sim.Advance(.05);
        hurt.Stress = StressLevel.Stressed; sim.Advance(.5);
        check(hurt.PullingBack && hurt.Order == CombatOrder.Move && hurt.Destination.DistanceTo(foe.Position) >= mate.Position.DistanceTo(foe.Position) + CombatRules.PullBackDistance - 30
            && hurt.Movement == MovementMode.Run && hurt.PriorityTarget == foe.Id, "a Stressed pilot runs back behind its group's front and keeps firing");
        check(sim.Events.Any(item => !item.Public && item.Text.Contains("pulls back (stressed)")), "the pull-back is noted in the debug log only");
        hurt.Stress = StressLevel.Excited; sim.Advance(.5);
        check(hurt.PullingBack, "it stays back until 20 s pass without a hit");
        sim.Advance(CombatRules.PullBackQuietSeconds);
        check(!hurt.PullingBack && hurt.Order == CombatOrder.Attack && sim.Events.Any(item => item.Text.Contains("returns to the line")),
            "Excited or calmer after 20 s back without a hit, it returns to the line");

        var corporals = Pair(WarriorExperience.Corporal, out var corporal, out _, out _); corporals.Advance(.05);
        corporal.Stress = StressLevel.Stressed; corporals.Advance(.5);
        var stressedHolds = !corporal.PullingBack;
        corporal.Stress = StressLevel.Panicked; corporals.Advance(.5);
        check(stressedHolds && corporal.PullingBack, "a Corporal pulls back only once Panicked");

        // A Lieutenant pulls back after losing a quarter of what it had in 15 s.
        var damage = Pair(WarriorExperience.Lieutenant, out var battered, out _, out _); damage.Advance(.05);
        var light = (int)(battered.Toughness * .2f);
        battered.RecentDamage.Add((damage.Elapsed, light)); damage.Advance(.5);
        var holds = !battered.PullingBack;
        battered.RecentDamage.Add((damage.Elapsed, light)); damage.Advance(.5);
        check(holds && battered.PullingBack, "heavy damage in a short time pulls a mech back");

        var breach = Pair(WarriorExperience.Lieutenant, out var stripped, out _, out _); breach.Advance(.05);
        stripped.Locations[MechLocation.CenterTorso].RearArmor = 0; breach.Advance(.5);
        var rearIgnored = !stripped.PullingBack;
        stripped.Locations[MechLocation.CenterTorso].Armor = 0; breach.Advance(.5);
        check(rearIgnored && stripped.PullingBack && breach.Events.Any(item => item.Text.Contains("armor breached")),
            "a torso stripped on the side facing its attacker pulls the mech back; its far side does not");

        var solo = Battle(Enemy("griffin", Vector2.Zero), Friend("awesome", new(0, -600)));
        solo.Units[0].Stress = StressLevel.Panicked; solo.Advance(.5);
        check(!solo.Units[0].PullingBack, "the last of a group never pulls back");
    }

    private static void Destroy(CombatUnit unit, MechLocation location) =>
        unit.ApplyDamage(location, unit.Locations[location].Armor + unit.Locations[location].Structure);

    private static void CheckRout(Action<bool, string> check)
    {
        // A Griffin missing an arm faces four Awesomes: some six times its strength.
        CombatSimulation Odds(int foes, out CombatUnit griffin, WarriorExperience rank = WarriorExperience.Lieutenant)
        {
            griffin = Enemy("griffin", new(0, 600), rank);
            var sim = Battle([griffin, .. Enumerable.Range(1, foes).Select(i => Friend("awesome", new(i * 100 - 250, -400), i))]);
            sim.NerveRollOverride = () => 2;
            return sim;
        }
        var whole = Odds(4, out var fresh); fresh.Stress = StressLevel.Panicked; whole.NerveCheck(fresh);
        check(!fresh.Fleeing, "an undamaged mech never routs, however outmatched");
        var losing = Odds(4, out var beaten); Destroy(beaten, MechLocation.LeftArm);
        losing.NerveCheck(beaten);
        check(beaten.Fleeing && beaten.Routed && !beaten.Fighting && !beaten.SurrenderOffered && beaten.Weapons.Any(beaten.WeaponIntact),
            "badly damaged and clearly outmatched, an armed mech routs and stops fighting");
        check(losing.Events.Any(item => !item.Public && item.Text.Contains("routs")) && losing.Events.Any(item => item.Public && item.Text.EndsWith("flees", StringComparison.Ordinal)),
            "the rout is noted in the debug log, and the combat log says it flees");
        var even = Odds(1, out var matched); Destroy(matched, MechLocation.LeftArm);
        even.NerveCheck(matched);
        var stays = !matched.Fleeing;
        // A roll that would push a Panicked pilot further, who holds on: the check leaves them Panicked.
        matched.Stress = StressLevel.Panicked; even.NerveRollOverride = () => 12; even.PanicEjectOverride = () => false; even.NerveCheck(matched);
        check(stays && matched.Fleeing, "a damaged Lieutenant facing 1.6 times its strength fights on, but routs once Panicked");

        // Its side has nobody left fighting, but the battle goes on until the router is off the map.
        losing.NerveChecksEnabled = false;
        losing.Advance(CombatRules.WindDownSeconds * 5);
        check(losing.Outcome == CombatOutcome.Ongoing && !losing.WindingDown && beaten.Fleeing && losing.OnlyFleeingLeft,
            "the last enemy fleeing does not end the battle");
        beaten.Position = new(0, CombatRules.ArenaHalfSize - 30); beaten.Facing = Vector2.Down;
        Escapes(check, losing, beaten);
        var report = losing.MissionReport();
        check(Salvage.Pool(report).All(option => option.UnitId != beaten.Id) && report.EnemyWarriorsSpared == 1,
            "a router that left the map is not salvaged, and its pilot is spared");

        // Ending the battle with only fleeing enemies left wins it, and they get away.
        var called = Odds(4, out var runner); Destroy(runner, MechLocation.LeftArm); called.NerveCheck(runner); called.Advance(1);
        called.End();
        check(called.Outcome == CombatOutcome.Victory && runner.Status == CombatStatus.Fled && called.MissionReport() is { EnemyWarriorsSpared: 1 } early
            && Salvage.Pool(early).All(option => option.UnitId != runner.Id), "ending a battle with only fleeing enemies left is a victory, and they escape");
        var left = Odds(4, out var standing); left.Advance(1); left.End();
        check(left.Outcome == CombatOutcome.Ended && !standing.Defeated, "ending a battle an enemy still fights is no victory");

        // It can be shot down as it runs, and is then left to be salvaged.
        var hunted = Odds(4, out var prey); Destroy(prey, MechLocation.LeftArm); hunted.NerveCheck(prey); hunted.Advance(CombatRules.WindDownSeconds * 2);
        foreach (var unit in hunted.Units) unit.Firing = FiringMode.FireAtWill;
        hunted.Advance(1);
        check(hunted.History.Any(entry => entry.Shot.AttackerId != prey.Id), "the company may go on firing at a fleeing enemy");
        if (!prey.Defeated) prey.ApplyDamage(MechLocation.CenterTorso, 10_000);
        hunted.Advance(CombatRules.WindDownSeconds + .2);
        check(hunted.Outcome == CombatOutcome.Victory && Salvage.Pool(hunted.MissionReport()).Any(option => option.UnitId == prey.Id),
            "a fleeing enemy shot down before it leaves ends the battle, and is left to be salvaged");

        // Losing the company while enemies flee still ends it.
        var lost = Odds(1, out var last); Destroy(last, MechLocation.LeftArm); last.Fleeing = true; lost.Advance(1);
        lost.Units[1].ApplyDamage(MechLocation.CenterTorso, 10_000); lost.Advance(CombatRules.WindDownSeconds + .2);
        check(lost.Outcome == CombatOutcome.Draw && last.Status == CombatStatus.Fled, "a company beaten while the enemy flees fights to a draw");

        // An unarmed last enemy holds the battle open while its offer is unanswered and, refused, until it has fled.
        CombatSimulation Unarmed(out CombatUnit disarmed)
        {
            var unarmed = Battle(Enemy("griffin", new(0, 600)), Friend("awesome", new(0, -400)));
            unarmed.PromptSurrender = true;
            var mech = disarmed = unarmed.Units[0];
            foreach (var location in mech.Weapons.Select(item => item.Spec.Location).Distinct().ToArray())
                mech.ApplyDamage(location, mech.Locations[location].Armor + mech.Locations[location].Structure);
            unarmed.Advance(.1);
            return unarmed;
        }
        var refused = Unarmed(out var flyer);
        check(refused.SurrenderOffers.Count == 1 && !refused.WindingDown && refused.OnlyFleeingLeft, "the last enemy's offer to surrender waits without winding the battle down");
        refused.AnswerSurrender(flyer.Id, false); refused.Advance(CombatRules.WindDownSeconds * 5);
        check(refused.Outcome == CombatOutcome.Ongoing && flyer.Fleeing && !flyer.Routed, "refused, an unarmed last enemy flees with the battle still going");
        Escapes(check, refused, flyer);
        check(Salvage.Pool(refused.MissionReport()).All(option => option.UnitId != flyer.Id), "an unarmed mech that fled is not left to be salvaged");
        var taken = Unarmed(out var captive); taken.AnswerSurrender(captive.Id, true); taken.Advance(CombatRules.WindDownSeconds + .2);
        check(taken.Outcome == CombatOutcome.Victory && captive.Surrendered, "accepted, the surrender of the last enemy ends the battle");
        var unanswered = Unarmed(out var waiting); unanswered.End();
        check(unanswered.Outcome == CombatOutcome.Victory && waiting.Status == CombatStatus.Fled && unanswered.SurrenderOffers.Count == 0,
            "ending the battle on the last enemy's unanswered offer wins it, and the mech escapes");

        // A wall of rock along the edge it runs toward: it leaves by the nearest stretch it can reach.
        var wall = new BattlefieldTerrain(1, [.. Enumerable.Range(-2, 5).Select(i => new TerrainPatch(TerrainKind.Rock, new(i * 100, 2840), 90, 120))], []);
        var cornered = Enemy("jenner", new(0, 2700));
        var barred = BattleOn(wall, cornered, Friend("awesome", new(0, 600)));
        cornered.Fleeing = true;
        check(!wall.Passable(new(0, CombatRules.ArenaHalfSize - CombatRules.UnitRadius)), "the rock bars the edge straight away from the company");
        Escapes(check, barred, cornered);
        check(cornered.FleeExit is { } exit && wall.Passable(exit), "a mech whose way off the map is barred finds another");

        // A wall across its way that leaves the edge beyond reachable: it walks around, without jumping.
        var across = new BattlefieldTerrain(1, [.. Enumerable.Range(-2, 5).Select(i => new TerrainPatch(TerrainKind.Rock, new(i * 100, 2600), 90, 40))], []);
        var walker = Enemy("griffin", new(0, 2450));
        var around = BattleOn(across, walker, Friend("awesome", new(0, 600)));
        walker.Fleeing = true;
        var jumped = false;
        for (var i = 0; i < 12_000 && !walker.Fled; i++) { around.Advance(.05); jumped |= walker.Airborne; }
        check(walker.Fled && !jumped, "a fleeing mech runs its route around an obstacle rather than jumping it");

        // Held in place for ten seconds, it picks another exit and keeps that one.
        var wedged = Enemy("jenner", new(0, 1500));
        var stall = Battle(wedged, Friend("awesome", new(0, -2000)));
        wedged.Fleeing = true; stall.Advance(.1);
        var (place, first) = (wedged.Position, wedged.FleeExit);
        for (var i = 0; i < 220; i++) { stall.Advance(.05); wedged.Position = place; }
        var second = wedged.FleeExit;
        check(first is not null && second is not null && second.Value.DistanceTo(first.Value) > 500 && wedged.FleeDetours == 1,
            $"a fleeing mech making no headway picks another exit ({first}, then {second})");
        stall.Advance(5);
        check(wedged.FleeExit == second, "a fleeing mech keeps to the exit it picked");
    }

    /// <summary>Runs until <paramref name="unit"/> has left over the arena edge, after which the battle winds down to a victory.</summary>
    private static void Escapes(Action<bool, string> check, CombatSimulation sim, CombatUnit unit)
    {
        for (var i = 0; i < 12_000 && !unit.Fled && sim.Outcome == CombatOutcome.Ongoing; i++) sim.Advance(.05);
        var edge = CombatRules.ArenaHalfSize - CombatRules.UnitRadius - CombatRules.FleeEdge;
        check(unit.Fled && sim.Outcome == CombatOutcome.Ongoing && sim.WindingDown && (Math.Abs(unit.Position.X) >= edge || Math.Abs(unit.Position.Y) >= edge),
            $"the last fleeing enemy leaving the map begins the wind-down ({unit.Position}, {sim.Elapsed:0} s)");
        sim.Advance(CombatRules.WindDownSeconds + .1);
        check(sim.Outcome == CombatOutcome.Victory, "the battle is won once the last fleeing enemy is gone");
    }

    private static void CheckRanks(Action<bool, string> check)
    {
        check(Enum.GetValues<WarriorExperience>().Select(rank => CombatRules.TacticalRank(Pilot(rank))).SequenceEqual([WarriorExperience.Corporal,
                WarriorExperience.Corporal, WarriorExperience.Corporal, WarriorExperience.Sergeant, WarriorExperience.Lieutenant, WarriorExperience.Captain]),
            "enemy pilot ranks map onto the four tactical ranks, Private and Private First Class fighting as Corporals");
        var ranks = new[] { WarriorExperience.Corporal, WarriorExperience.Sergeant, WarriorExperience.Lieutenant, WarriorExperience.Captain }.Select(rank => Pilot(rank)).ToArray();
        check(ranks.Select(CombatRules.FocusFactor).SequenceEqual([.25f, .5f, 1, 1.25f]) && ranks.Select(CombatRules.PullBackShare).SequenceEqual([.35f, .3f, .25f, .2f])
            && ranks.Select(CombatRules.RoutRatio).SequenceEqual([2f, 2.5f, 3, 3.5f]), "the rank table: focus, pull-back share and rout ratio");
        check(CombatRules.TacticalRank(TestPilots.Warriors[0] with { Gunnery = 6, Piloting = 6, Sensors = 6, Grit = 6 }) == WarriorExperience.Corporal,
            "a pilot below Corporal fights as one");
    }

    private static void CheckRoles(Action<bool, string> check)
    {
        TacticalRole Role(string chassis) => CombatRules.Role(DraftCatalog.Mech(chassis));
        check(Role("catapult") == TacticalRole.FireSupport && Role("archer") == TacticalRole.FireSupport,
            "a mech whose LRMs give at least half its forward volley is fire support");
        check(Role("locust") == TacticalRole.Scout && Role("jenner") == TacticalRole.Scout && Role("firestarter") == TacticalRole.Line,
            "a mech of 35 t or less with a stock run of 97 km/h or more is a scout; a slower light mech is line");
        check(Role("awesome") == TacticalRole.Line && Role("wolverine") == TacticalRole.Line, "every other mech is line");
        var sim = Battle(Enemy("awesome", Vector2.Zero, number: 1), Enemy("catapult", new(150, 0), number: 2), Friend("awesome", new(0, -800)));
        sim.Advance(.05);
        check(sim.Units[1].AiRole == TacticalRole.FireSupport && sim.Units[2].AiRole == TacticalRole.Line, "roles go to AI mechs only");
        check(sim.Events.Any(item => !item.Public && item.Text.Contains("takes the fire-support role")) && !sim.Events.Any(item => item.Public && item.Text.Contains("role")),
            "roles are noted in the debug log only");
    }

    private static void CheckFireSupport(Action<bool, string> check)
    {
        // A rock stands between the Catapult, behind its anchor, and the company's Awesome; the anchor, off to the side, sees past it.
        var screen = new BattlefieldTerrain(1, [new(TerrainKind.Rock, new Vector2(0, -150), 60, 120)], []);
        var anchor = Enemy("awesome", new(200, 0), number: 1); var support = Enemy("catapult", new(0, 150), number: 2); var mark = Friend("awesome", new(0, -700));
        var sim = BattleOn(screen, anchor, support, mark);
        sim.Advance(.05);
        var hidden = !sim.Sight(support, mark) && sim.Sight(anchor, mark);
        sim.Advance(4);
        var moved = support.Position.DistanceTo(new Vector2(0, 150));
        check(hidden && support.AiMove == AiMovement.Still && moved < 5 && support.AttackTarget == mark.Id,
            $"fire support a mate spots for stays put rather than seeking its own sight ({support.AiMove}, moved {moved:0} m)");
        check(sim.History.Any(entry => entry.Shot.AttackerId == support.Id && entry.Shot.Indirect), "and fires its LRMs indirectly");

        // Beyond its LRMs' reach of a target it cannot see, fire support looks for a firing position as any mech does.
        var spotter = Enemy("awesome", new(200, 0), number: 1); var seeker = Enemy("catapult", new(0, 150), number: 2); var remote = Friend("awesome", new(0, -1900));
        remote.AddHeat(30); // Hot enough for the spotter to see it that far off.
        var far = BattleOn(screen, spotter, seeker, remote);
        far.Advance(.05);
        var outranged = seeker.Weapons.Where(weapon => CombatRules.IsLrm(weapon.Spec.Kind)).All(weapon => weapon.MaximumRange < seeker.Position.DistanceTo(remote.Position));
        check(far.Detected(CombatSide.Enemy, remote.Id) && !far.Sight(seeker, remote) && outranged && seeker.AiMove == AiMovement.Keep && seeker.AiRangeGoal is not null,
            $"fire support out of LRM reach of a hidden target seeks a firing position ({seeker.AiMove})");

        // On open ground, the Catapult stands ahead of its anchor; its goals keep it 100 m farther from the target than the anchor.
        var lead = Enemy("awesome", Vector2.Zero, number: 1); var forward = Enemy("catapult", new(100, -200), number: 2); var foe = Friend("awesome", new(0, -900));
        var open = Battle(lead, forward, foe);
        open.Advance(.05);
        var goal = forward.AiMove switch { AiMovement.Point => forward.AiGoal, AiMovement.Keep => forward.AiRangeGoal ?? forward.Position, _ => forward.Position };
        check(goal.DistanceTo(foe.Position) >= lead.Position.DistanceTo(foe.Position) + CombatRules.FireSupportStandoff - 1,
            $"fire support keeps its goals 100 m farther from the focus target than its anchor ({goal.DistanceTo(foe.Position):0} m against {lead.Position.DistanceTo(foe.Position):0} m)");
        open.Advance(20);
        check(forward.Position.DistanceTo(foe.Position) > lead.Position.DistanceTo(foe.Position) + 50, "and drops back behind it");

        // Out of contact in a standard battle, fire support trails its anchor along the lane, which runs along y = 0 here.
        var heavy = Enemy("awesome", new(0, 2000), number: 1); var trailing = Enemy("catapult", new(200, 2000), number: 2);
        var advance = Battle(heavy, trailing, Friend("locust", new(0, -2700)));
        advance.Advance(1);
        var place = trailing.Order == CombatOrder.Move && Math.Abs(trailing.Destination.Y - CombatRules.FireSupportTrail) < 1;
        advance.Advance(40);
        check(!advance.Detected(CombatSide.Enemy, "mech-1") && place && trailing.Position.Y - heavy.Position.Y >= CombatRules.FireSupportTrail - 20,
            $"out of contact, fire support heads for a place 100 m short of the lane and keeps 100 m behind its anchor ({trailing.Position.Y - heavy.Position.Y:0} m)");
    }

    private static void CheckScouts(Action<bool, string> check)
    {
        var heavy = Enemy("awesome", new(0, 2000), number: 1); var scout = Enemy("jenner", new(200, 2000), number: 2);
        var advance = Battle(heavy, scout, Friend("locust", new(0, -2700)));
        advance.Advance(1);
        var place = scout.Order == CombatOrder.Move && Math.Abs(scout.Destination.Y + CombatRules.ScoutLead) < 1
            && Math.Abs(scout.DesiredSpeed - scout.CurrentWalkingSpeed) < .01f;
        advance.Advance(80);
        var lead = heavy.Position.Y - scout.Position.Y;
        check(!advance.Detected(CombatSide.Enemy, "mech-1") && place && lead is > CombatRules.ScoutLead - 60 and < CombatRules.ScoutLead + 60,
            $"out of contact, a scout heads for a place 600 m beyond the lane at its own walk, keeping about 600 m ahead of its anchor ({lead:0} m)");

        var ahead = Enemy("jenner", new(0, 900), number: 2); var anchor = Enemy("awesome", new(0, 1500), number: 1);
        var contact = Battle(anchor, ahead, Friend("awesome", new(0, 0)));
        contact.Advance(.05);
        check(contact.Detected(CombatSide.Enemy, "mech-1") && ahead.Regrouping, "once its group makes contact, a scout far ahead falls back to it");

    }

    private static void CheckHeatLimit(Action<bool, string> check)
    {
        CombatSimulation Pair(Vector2 foeAt, out CombatUnit first, out CombatUnit second, out CombatUnit foe)
        {
            first = Enemy("wolverine", new(-60, 0), number: 1); second = Enemy("wolverine", new(60, 0), number: 2); foe = Friend("awesome", foeAt);
            first.HeatLimit = second.HeatLimit = CombatRules.MaxHeatLimit; foe.HeatLimit = 50;
            return Battle(first, second, foe);
        }
        var steady = Pair(new(0, -600), out var one, out var two, out var mark);
        steady.Advance(.05);
        check(one.HeatLimit == CombatRules.DefaultHeatLimit && two.HeatLimit == CombatRules.DefaultHeatLimit && mark.HeatLimit == 50,
            "an AI mech's heat limit is 20 in an even fight, and a company mech's own setting is left alone");

        one.Stress = StressLevel.Stressed; steady.Advance(.5);
        one.AddHeat(16 - one.Heat); steady.Advance(.1);
        check(one.PullingBack && one.HeatLimit == CombatRules.RecoveryHeatLimit && one.Movement == MovementMode.Run,
            "pulling back, it drops its heat limit to 12 and still runs while cooler than 20");

        var finishing = Pair(new(0, -600), out var hunter, out _, out var wounded);
        wounded.Locations[MechLocation.LeftArm].Armor = 0;
        finishing.Advance(.05);
        var close = finishing.DetailsVisible(CombatSide.Enemy, wounded.Id) && hunter.HeatLimit == CombatRules.FinishingHeatLimit;
        var far = Pair(new(0, -1200), out var distant, out _, out var stripped);
        stripped.Locations[MechLocation.LeftArm].Armor = 0;
        far.Advance(.05);
        check(close && far.Detected(CombatSide.Enemy, stripped.Id) && !far.DetailsVisible(CombatSide.Enemy, stripped.Id) && distant.HeatLimit == CombatRules.DefaultHeatLimit,
            "a focus target seen in detail with a location stripped of armor raises the limit to 28; one only identified does not");

        var last = Pair(new(0, -600), out var survivor, out var lost, out _);
        Destroy(lost, MechLocation.CenterTorso); last.Advance(.05);
        check(survivor.HeatLimit == CombatRules.FinishingHeatLimit, "the last of its group runs hot at 28");

        var odds = Battle([Enemy("griffin", new(0, 600)), .. Enumerable.Range(1, 4).Select(i => Friend("awesome", new(i * 100 - 250, -400), i))]);
        var runner = odds.Units[0]; Destroy(runner, MechLocation.LeftArm); odds.NerveRollOverride = () => 2; odds.NerveCheck(runner); odds.Advance(.05);
        check(runner.Fleeing && runner.HeatLimit == CombatRules.RecoveryHeatLimit, "fleeing, it keeps its heat limit at 12");
        check(steady.Events.Any(item => !item.Public && item.Text.Contains("sets its heat limit to 12")) && !steady.Events.Any(item => item.Public && item.Text.Contains("heat limit")),
            "heat limit changes are noted in the debug log only");
    }

    private static void CheckAmmoEconomy(Action<bool, string> check)
    {
        // A Catapult carries 16 LRM 15 shots in two bins of 8, one in each side torso.
        var catapult = Enemy("catapult", Vector2.Zero); var player = Friend("catapult", new(0, -2600)); player.AmmoEconomy = 3;
        var sim = Battle(catapult, player);
        sim.Advance(.05);
        var full = catapult.AmmoEconomy == 0;
        var kind = catapult.Spec.Ammo[0].AmmoKind;
        Destroy(catapult, MechLocation.RightTorso); sim.Advance(.05);
        var half = catapult.AmmoRemaining(kind) == 8 && catapult.AmmoEconomy == 0;
        catapult.ConsumeAmmo(kind); sim.Advance(.05);
        var low = catapult.AmmoEconomy == CombatRules.LowAmmoEconomy;
        while (catapult.AmmoRemaining(kind) > 3) catapult.ConsumeAmmo(kind);
        sim.Advance(.05);
        check(full && half && low && catapult.AmmoEconomy == CombatRules.ScarceAmmoEconomy && player.AmmoEconomy == 3,
            "an AI mech's ammo economy is 0 with a full load, 4 below half (a lost bin's shots count as spent) and 8 below a fifth; a company mech's is left alone");

        // A Wolverine's most-spent kind decides: its SRM 6 ammunition, at a third, outweighs a full AC/5 bin.
        var wolverine = Enemy("wolverine", Vector2.Zero); var other = Battle(wolverine, Friend("awesome", new(0, -2600)));
        var srm = wolverine.Spec.Ammo.Single(bin => bin.Name.StartsWith("SRM", StringComparison.Ordinal)).AmmoKind;
        while (wolverine.AmmoRemaining(srm) > 5) wolverine.ConsumeAmmo(srm);
        other.Advance(.05);
        check(wolverine.AmmoEconomy == CombatRules.LowAmmoEconomy && other.Events.Any(item => !item.Public && item.Text.Contains("sets its ammo economy to 4")),
            "the ammunition kind with the least left decides, noted in the debug log");
    }

    private static void CheckProtection(Action<bool, string> check)
    {
        // The Wolverine on the right is fighting the nearer Awesome; the farther one is hitting its mate as the mate pulls back.
        CombatSimulation Cover(bool hurt, out CombatUnit guard, out CombatUnit near, out CombatUnit attacker)
        {
            var wounded = Enemy("wolverine", new(-100, 0), number: 1); guard = Enemy("wolverine", new(100, 0), number: 2);
            near = Friend("awesome", new(100, -500), 1); attacker = Friend("awesome", new(-400, -700), 2);
            var sim = Battle(wounded, guard, near, attacker);
            sim.Advance(.05);
            guard.TacticalTarget = near.Id; guard.TargetSince = sim.Elapsed;
            if (hurt) { wounded.Stress = StressLevel.Stressed; wounded.LastAttackerId = attacker.Id; wounded.LastHitAt = sim.Elapsed; }
            sim.Advance(.5);
            return sim;
        }
        var covered = Cover(true, out var guard, out var held, out var attacker);
        // With the nearer Awesome as the focus, the attacker outscores it by less than the usual quarter.
        var view = covered.ViewOf(guard);
        var (protect, keep) = (view.Score(guard, attacker, held.Id), view.Score(guard, held, held.Id));
        check(protect > keep && protect < keep * CombatRules.TargetSwitchMargin, $"the attacker scores higher, by less than a quarter ({protect:0} against {keep:0})");
        check(guard.TacticalTarget == attacker.Id && covered.Events.Any(item => !item.Public && item.Text.Contains("to cover")),
            "a mate turns on whoever is hitting a mate that pulled back, waiting out neither its hold nor the switching margin, noted in the debug log");
        Cover(false, out var steady, out var near, out _);
        check(steady.TacticalTarget == near.Id, "with no mate to cover, it keeps its target");
    }
}
