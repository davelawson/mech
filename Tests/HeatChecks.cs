using Godot;
using System.Collections.Immutable;

namespace Mech.Tests;

internal static partial class CombatChecks
{
    private static WeaponSpec HeatGun(string id, int heat, int damage) =>
        new(id, id, MechLocation.RightArm, false, heat, new(DamageKind.Direct, damage, 1, 0), 0, 30, null, WeaponKind.Flamer);

    private static CombatSimulation HeatFixture(WeaponSpec[] weapons, int sinks = 0, HeatSinkKind sinkType = HeatSinkKind.Single,
        ComponentSpec[]? components = null, ComponentCondition sinkCondition = ComponentCondition.Operational,
        int seed = 41, int gunnery = -10, Biome? biome = null)
    {
        var spec = DraftCatalog.Mech("awesome") with
        { Weapons = weapons.ToImmutableArray(), HeatSinks = sinks, HeatSinkType = sinkType, Components = (components ?? []).ToImmutableArray(), Ammo = [] };
        var units = Enum.GetValues<CombatSide>().Select(side =>
        {
            var unit = new CombatUnit(side.ToString(), spec, TestPilots.Warriors[0] with { Gunnery = gunnery }, side,
                spec.Locations.Select(location => new LocationCondition(location.Location, location.Armor, location.RearArmor, location.Structure)),
                spec.Weapons.Select(weapon => new EquipmentCondition(weapon.Id, ComponentCondition.Operational))
                    .Concat(spec.Components.Select(component => new EquipmentCondition(component.Id, sinkCondition))),
                [], side == CombatSide.Friendly ? Vector2.Zero : new Vector2(60, 0));
            unit.Facing = side == CombatSide.Friendly ? Vector2.Right : Vector2.Left;
            return unit;
        });
        return new(units, seed, biome is null ? BattlefieldTerrain.Flat : new BattlefieldTerrain(0, [], [], biome: biome)) { EnemyAiEnabled = false };
    }

    private static void CheckHeat(Action<bool, string> check)
    {
        CheckHeatRates(check);
        CheckClimate(check);
        CheckHeatSelection(check);
        CheckWeaponPreviews(check);
        CheckHeatShutdown(check);
        CheckFlamerHeat(check);
    }

    private static void CheckHeatRates(Action<bool, string> check)
    {
        var sim = HeatFixture([HeatGun("test", 7, 1)]);
        var f = Friendly(sim); var e = Enemy(sim); e.Firing = FiringMode.HoldFire;
        check(sim.Units.All(unit => unit.Heat == 0 && unit.HeatLimit == CombatRules.DefaultHeatLimit), "both sides deploy cold with a heat limit of 20");
        sim.Paused = false; sim.Advance(.05);
        check(f.Heat == 7 && f.ShotsFired == 1 && e.Heat == 0, "weapon adds stock heat immediately on discharge");
        sim.Paused = true; sim.Advance(20);
        check(f.Heat == 7 && sim.Elapsed == .05, "pause freezes heat and cooling");

        foreach (var (sinkType, expected) in new[] { (HeatSinkKind.Single, 14d), (HeatSinkKind.Double, 13d) })
        {
            sim = HeatFixture([HeatGun("test", 0, 1)], 10, sinkType);
            foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
            f = Friendly(sim); f.AddHeat(15); sim.Paused = false; sim.Advance(1);
            check(Math.Abs(f.Heat - expected) < .00001, $"{sinkType} sinks cool continuously on the ten-second clock");
            sim.Advance(20);
            check(f.Heat == 0, "cooling clamps heat to zero");
        }

        sim = HeatFixture([HeatGun("test", 0, 1)]); f = Friendly(sim);
        f.Moving = true; f.CurrentSpeed = f.UnheatedWalkingSpeed; f.Movement = MovementMode.Run;
        f.AdvanceHeat(10);
        check(f.Heat == 1, "walking-speed actual travel generates one heat per ten seconds despite Run selection");
        f.CurrentSpeed = -f.UnheatedWalkingSpeed; f.AdvanceHeat(10);
        check(f.Heat == 2, "reverse generates walking heat");
        f.CurrentSpeed = f.UnheatedRunningSpeed; f.Movement = MovementMode.Walk; f.AdvanceHeat(10);
        check(f.Heat == 4, "actual running speed generates running heat even while braking into Walk mode");
        f.Moving = false; f.AngularVelocity = 1; f.AdvanceHeat(10);
        check(f.Heat == 4, "stationary rotation produces no heat");

        var sink = new ComponentSpec("sinks", "Heat Sink", MechLocation.LeftArm, 3, ComponentKind.HeatSink, 3);
        foreach (var condition in Enum.GetValues<ComponentCondition>())
        {
            sim = HeatFixture([HeatGun("test", 0, 1)], 10, components: [sink], sinkCondition: condition); f = Friendly(sim);
            check(f.EffectiveHeatSinks == (condition == ComponentCondition.Destroyed ? 7 : 10), $"{condition} sink-group condition has agreed cooling output");
            f.ApplyDamage(MechLocation.LeftArm, f.Locations[MechLocation.LeftArm].Armor + f.Locations[MechLocation.LeftArm].Structure);
            check(f.EffectiveHeatSinks == 7 && Math.Abs(f.CoolingRate - .7) < .00001, "lost sink group subtracts grouped sinks once, preserving internal remainder");
        }
        sim = Battle(); f = Friendly(sim);
        var lostSinks = f.Spec.Components.Where(component => component.Kind == ComponentKind.HeatSink
            && component.Location is MechLocation.RightTorso or MechLocation.RightArm).Sum(component => component.HeatSinkCount);
        f.ApplyDamage(MechLocation.RightTorso, f.Locations[MechLocation.RightTorso].Armor + f.Locations[MechLocation.RightTorso].Structure);
        check(f.EffectiveHeatSinks == f.Spec.HeatSinks - lostSinks, "torso loss also removes heat sinks in the attached arm");
        sim = Battle(definition: "mauler");
        check(Friendly(sim).EffectiveHeatSinks == 11 && Math.Abs(Friendly(sim).CoolingRate - 2.2) < .00001, "Mauler internal double sinks cool without explicit component entries");

        sim = HeatFixture([HeatGun("test", 0, 1)], gunnery: 4); f = Friendly(sim); e = Enemy(sim); e.Position = new(CombatRules.PointBlankRange, 0);
        var speed = f.WalkingSpeed; var acceleration = f.Acceleration; var chance = CombatSimulation.HitChance(f, e, f.Weapons[0]);
        check(Math.Abs(chance - 26d / 36) < 1e-6 && !CombatScreen.HeatReadout(f).Contains("To hit"), "a cool mech has no heat penalties, in play or in its readout");
        foreach (var (heat, band, lost, modifier) in new[] { (16d, "Cool", 0d, 0d), (18, "Cool", .8 / 22, 0), (20, "Warm", 1.6 / 22, 0), (25, "Warm", 3.6 / 22, .5),
            (38, "Warm", .4, 1.8), (40, "Hot", 9.6 / 22, 2), (59, "Hot", 17.2 / 22, 3.9) })
        {
            f.AddHeat(heat - f.Heat);
            check(f.HeatBand == band && Math.Abs(f.WalkingSpeed - speed * (1 - lost)) < .0001 && Math.Abs(f.HeatAimModifier - modifier) < 1e-6
                && Math.Abs(CombatSimulation.HitChance(f, e, f.Weapons[0]) - CombatRules.RollChance(6 + modifier)) < 1e-6,
                $"{heat} heat takes {lost:P1} off a mech's speed and adds {modifier} to its target number");
        }
        f.AddHeat(38 - f.Heat);
        check(CombatScreen.HeatReadout(f).Contains("Speed −40% · To hit +1.8\n"), $"the heat readout gives heat's effect on speed and aim: {CombatScreen.HeatReadout(f)}");
        f.Airborne = true; f.AddHeat(75 - f.Heat);
        check(!f.Shutdown && f.HeatAimModifier == 4 && Math.Abs(f.HeatSpeedMultiplier - .2f) < 1e-6, "in flight past shutdown heat the penalties stay at their most");
        f.Airborne = false;
        check(f.Acceleration == acceleration, "heat speed limits preserve authored acceleration and braking");
    }

    private static void CheckClimate(Action<bool, string> check)
    {
        static bool Near(double actual, double expected) => Math.Abs(actual - expected) < 1e-6;
        // One heat per heat clock for every ten points between the mech and the ambient temperature.
        foreach (var (biome, ambient, efficiency) in new[] { (Biome.Valley, 20d, 1d), (Biome.Arctic, -40d, 1.5), (Biome.Lunar, -100d, .25),
            (Biome.Highlands, 0d, .75), (Biome.Desert, 40d, .85), (Biome.Tropical, 30d, .8), (Biome.Grassland, 20d, 1.1),
            (Biome.Archipelago, 10d, 1.2), (Biome.Volcanic, 60d, .8), (Biome.Toxic, 30d, .6) })
        {
            var sim = HeatFixture([HeatGun("test", 0, 1)], 10, biome: biome); var f = Friendly(sim);
            check(Biomes.Spec(biome).Ambient == ambient && Biomes.Spec(biome).CoolingEfficiency == efficiency, $"{biome} has the agreed climate");
            check(Near(f.AmbientHeatRate, ambient / 100) && Near(f.CoolingRate, efficiency), $"{biome} exchanges ambient heat at mech heat 0 and scales sinks by efficiency");
            f.AddHeat(20);
            check(Near(f.AmbientHeatRate, (ambient - 20) / 100), $"{biome} ambient exchange is proportional to the temperature difference");
            var sinkless = Friendly(HeatFixture([HeatGun("test", 0, 1)], 0, biome: biome)); sinkless.AddHeat(20);
            check(Near(sinkless.AmbientHeatRate, f.AmbientHeatRate) && sinkless.CoolingRate == 0, $"{biome} cooling efficiency does not change ambient exchange");
        }
        // Ten single sinks shed 1 heat/s, outpacing the valley's 0.2 heat/s pull at zero heat; without sinks a mech warms toward ambient.
        foreach (var (sinks, settled) in new[] { (10, 0d), (2, 0d), (1, 10d), (0, 20d) })
        {
            var valley = HeatFixture([HeatGun("test", 0, 1)], sinks, biome: Biome.Valley);
            foreach (var unit in valley.Units) unit.Firing = FiringMode.HoldFire;
            for (var step = 0; step < 1800 / CombatRules.StepSeconds; step++) Friendly(valley).AdvanceHeat(CombatRules.StepSeconds);
            check(Math.Abs(Friendly(valley).Heat - settled) < .01, $"valley mechs with {sinks} single sinks settle at {settled} heat: {Friendly(valley).Heat:0.000}");
        }
        // The harshest biome still lets a stock ten-sink mech cool below its default limit, so it can fire and restart.
        foreach (var biome in new[] { Biome.Lunar, Biome.Volcanic })
        {
            var idle = HeatFixture([HeatGun("test", 0, 1)], 10, biome: biome);
            foreach (var unit in idle.Units) unit.Firing = FiringMode.HoldFire;
            Friendly(idle).AddHeat(CombatRules.ShutdownHeat); for (var step = 0; step < 600 / CombatRules.StepSeconds; step++) Friendly(idle).AdvanceHeat(CombatRules.StepSeconds);
            check(!Friendly(idle).Shutdown && Friendly(idle).Heat < 1, $"{biome} lets a mech with ten single sinks restart and cool off: {Friendly(idle).Heat:0.000}");
        }
        var lunar = HeatFixture([HeatGun("test", 7, 1)], 10, biome: Biome.Lunar);
        var cold = Friendly(lunar); Enemy(lunar).Firing = FiringMode.HoldFire;
        lunar.Paused = false; lunar.Advance(.05);
        check(cold.Heat == 7 && cold.ShotsFired == 1, "climate leaves weapon heat at its stock value");
        // About 0.25 from quarter-efficiency sinks plus 1.07 from the −100 ambient over the first second.
        cold.Firing = FiringMode.HoldFire; lunar.Advance(1);
        check(cold.Heat is > 5.66 and < 5.72, $"lunar sinks and ambient cool together: {cold.Heat:0.000}");
        lunar.Advance(60);
        check(cold.Heat == 0, "heat never falls below zero, even in a sub-zero climate");
        var flat = Friendly(HeatFixture([HeatGun("test", 0, 1)], 10));
        check(flat.Climate is null && flat.AmbientHeatRate == 0 && flat.CoolingRate == 1, "hand-built test terrain has no climate");
    }

    private static void CheckHeatSelection(Action<bool, string> check)
    {
        var sim = HeatFixture([HeatGun("first", 10, 10), HeatGun("second", 10, 10), HeatGun("third", 10, 10)]);
        var f = Friendly(sim); var e = Enemy(sim); f.HeatLimit = 20;
        IEnumerable<string> Ids() => sim.SelectHeatVolley(f, e, null).Select(shot => shot.Weapon.Spec.Id);
        check(Ids().SequenceEqual(new[] { "first", "second", "third" }),
            "each weapon fires while heat so far is at or below the limit, so a limit of 20 lets the third reach 30; ties fall to mount order");
        f.HeatLimit = 10;
        check(Ids().Count() == 2, "a weapon fired earlier in the step counts against the next one checked");
        f.HeatLimit = 0;
        check(Ids().Count() == 1, "a limit of 0 fires one weapon from cold");
        f.AddHeat(.1);
        check(!Ids().Any(), "any heat above the limit holds fire until it dissipates");
        f.HeatLimit = 70; check(f.HeatLimit == CombatRules.MaxHeatLimit, "the limit is capped at the shutdown threshold");
        f.HeatLimit = -3; check(f.HeatLimit == 0, "the limit never falls below zero");
        f.HeatLimit = 20; f.AddHeat(19.9);
        check(Ids().Count() == 1, "heat exactly at the limit still fires once");

        sim = HeatFixture([HeatGun("expensive", 12, 11), HeatGun("efficient-a", 9, 9), HeatGun("efficient-b", 9, 9)]);
        f = Friendly(sim); e = Enemy(sim); f.HeatLimit = 10;
        check(Ids().SequenceEqual(new[] { "efficient-a", "efficient-b" }),
            "the best expected damage per heat is checked first, ahead of a heavier but less efficient weapon");
        sim.Paused = false; sim.Advance(.05);
        check(f.ShotsFired == 2 && f.Heat == 18 && f.Weapons[0].Remaining == 0, "withheld weapons stay ready and unspent while the fired weapons add heat");
        check(sim.WeaponStatus(f, f.Weapons[0], e) == CombatSimulation.TooHot, "a friendly weapon held by heat reads Too Hot!");
        e.Firing = FiringMode.FireAtWill; e.HeatLimit = 0; e.AddHeat(5); e.Weapons[0].Remaining = 0;
        check(sim.WeaponStatus(e, e.Weapons[0], f) == "Ready", "an enemy weapon held by heat never gives heat as the reason");

        sim = HeatFixture([HeatGun("more-heat", 9, 5), HeatGun("less-heat", 8, 5)]); f = Friendly(sim); e = Enemy(sim);
        f.AddHeat(5); f.HeatLimit = 10;
        check(Ids().SequenceEqual(new[] { "less-heat" }), "equal expected damage checks less heat first: it has more damage per heat");
        sim = HeatFixture([HeatGun("small", 5, 5), HeatGun("big", 10, 10)]); f = Friendly(sim); e = Enemy(sim); f.HeatLimit = 0;
        check(Ids().SequenceEqual(new[] { "big" }), "equal damage per heat checks the higher expected damage first, before mount order");
        sim = HeatFixture([HeatGun("hot", 1, 50), HeatGun("free-small", 0, 1), HeatGun("free-big", 0, 2)]); f = Friendly(sim); e = Enemy(sim);
        check(sim.HeatOrderedCandidates(f, e, null).Select(shot => shot.Weapon.Spec.Id).SequenceEqual(new[] { "free-big", "free-small", "hot" }),
            "weapons that generate no heat are checked before all others, best expected damage first");
        sim = HeatFixture([HeatGun("first", 12, 5), HeatGun("last", 12, 10)]);
        f = Friendly(sim); e = Enemy(sim); f.HeatLimit = 5;
        check(Ids().SequenceEqual(new[] { "last" }), "guaranteed-hit higher damage is checked first");
        sim = HeatFixture([HeatGun("accurate", 12, 5), HeatGun("inaccurate", 12, 10) with { Maximum = 2 }], gunnery: 4);
        f = Friendly(sim); e = Enemy(sim); f.HeatLimit = 5;
        e.Position = new(180, 0);
        check(Ids().SequenceEqual(new[] { "accurate" }), "check order accounts for range-dependent hit chance rather than raw damage");

        sim = HeatFixture([HeatGun("free-a", 0, 1), HeatGun("free-b", 0, 1), HeatGun("hot", 12, 1)]); f = Friendly(sim); e = Enemy(sim);
        f.HeatLimit = 20; f.AddHeat(19.5);
        check(Ids().Count() == 3, "below the limit every ready weapon may start, carrying heat past it");
        f.Weapons[0].Enabled = false; f.Weapons[1].Remaining = 1;
        check(Ids().SequenceEqual(new[] { "hot" }), "heat selection preserves weapon toggles and independent cooldowns");
        f.AddHeat(1);
        check(!Ids().Any(), "above the limit a heat-generating weapon waits to cool");
        f.Weapons[0].Enabled = true; f.Weapons[1].Remaining = 0;
        check(Ids().SequenceEqual(new[] { "free-a", "free-b" }), "above the limit weapons that generate no heat still fire");
        check(sim.WeaponStatus(f, f.Weapons[0], e) == "Ready" && sim.WeaponStatus(f, f.Weapons[2], e) == CombatSimulation.TooHot,
            "above the limit a zero-heat weapon reads Ready while a heat-generating one reads Too Hot!");
        sim.Paused = false; sim.Advance(.05);
        check(f.ShotsFired == 2 && f.Weapons[2].Remaining == 0, "a mech above its limit discharges only its zero-heat weapons");

        // Random loadouts: every zero-heat weapon fires, and each other weapon in check order fires while heat so far is within the limit.
        var random = new Random(173);
        var consistent = true;
        for (var sample = 0; sample < 40; sample++)
        {
            var weapons = Enumerable.Range(0, 8).Select(index => HeatGun($"gun-{index}", random.Next(0, 13), random.Next(1, 21))).ToArray();
            sim = HeatFixture(weapons); f = Friendly(sim); e = Enemy(sim);
            f.HeatLimit = random.Next(0, CombatRules.MaxHeatLimit + 1);
            f.AddHeat(random.Next(0, 122) / 2d);
            var order = sim.HeatOrderedCandidates(f, e, null);
            var ratios = order.Select(shot => shot.Weapon.Spec.Heat == 0 ? double.PositiveInfinity : (double)shot.Weapon.Damage / shot.Weapon.Spec.Heat).ToArray();
            consistent &= ratios.Zip(ratios.Skip(1)).All(pair => pair.First >= pair.Second - 1e-9);
            var expected = new List<CombatWeapon>(); var heat = f.Heat;
            foreach (var (weapon, _) in order)
            {
                if (weapon.Spec.Heat > 0 && heat > f.HeatLimit + 1e-9) continue;
                expected.Add(weapon); heat += weapon.Spec.Heat;
            }
            consistent &= sim.SelectHeatVolley(f, e, null).Select(shot => shot.Weapon).SequenceEqual(expected);
        }
        check(consistent, "random loadouts check weapons by damage per heat and hold heat-generating ones once heat so far passes the limit");
        sim = HeatFixture([HeatGun("impossible", 3, 1)], gunnery: 20); f = Friendly(sim); e = Enemy(sim);
        check(sim.SelectHeatVolley(f, e, null).Count == 0 && sim.WeaponStatus(f, f.Weapons[0], e) == "Cannot hit",
            "zero-probability weapons explain their firing solution rather than reporting Too Hot!");
    }

    private static void CheckWeaponPreviews(Action<bool, string> check)
    {
        var weapons = Enumerable.Range(0, 12).Select(index => HeatGun($"preview-{index}", 2 + index % 6, 3 + index % 5)
            with { Rear = index >= 8 }).ToArray();
        var sim = HeatFixture(weapons, gunnery: 4);
        var f = Friendly(sim); var e = Enemy(sim);
        var rear = new CombatUnit("rear", e.Spec, e.Warrior, e.Side,
            e.Spec.Locations.Select(part => new LocationCondition(part.Location, part.Armor, part.RearArmor, part.Structure)),
            e.Equipment.Select(part => new EquipmentCondition(part.Key, part.Value)), [], new(-60, 0));
        sim = new CombatSimulation([f, e, rear], 41) { EnemyAiEnabled = false };
        void Equivalent(string scenario)
        {
            sim.RefreshDetection();
            var main = sim.SelectAimTarget(f); var back = sim.SelectRearTarget(f);
            var preview = main ?? (sim.Detected(f.Side, e.Id) ? e : null);
            var individual = f.Weapons.Select(weapon => sim.WeaponStatus(f, weapon,
                (weapon.Spec.Rear ? back : main) ?? preview)).ToArray();
            check(sim.WeaponStatuses(f, main, back, preview).SequenceEqual(individual),
                $"batched weapon previews match individual statuses: {scenario}");
        }
        Equivalent("independent front/rear targets share a heat budget");
        var statuses = sim.WeaponStatuses(f, e, rear, e);
        check(statuses.Any(status => status == "Ready") && statuses.Any(status => status == CombatSimulation.TooHot),
            "mixed loadout previews distinguish selected and withheld weapons");
        f.HeatLimit = 30; Equivalent("limit changes while paused");
        f.AddHeat(9); Equivalent("fractional remaining heat budget");
        f.Weapons[0].Enabled = false; f.Weapons[1].Remaining = 2; Equivalent("toggles and cooldowns");
        f.Weapons[0].Enabled = true; f.Weapons[1].Remaining = 0;
        rear.Position = new(6000, 0); Equivalent("rear mount falls back to the main preview");
        rear.Position = new(-60, 0);
        f.Firing = FiringMode.HoldFire; Equivalent("hold fire previews without a main aim target");
        sim.Attack([f.Id], e.Id); Equivalent("explicit Attack overrides hold fire");
        f.Firing = FiringMode.FireAtWill; sim.Hold([f.Id]);
        e.Position = new(60, 600); Equivalent("front aim rotates outside firing arc");
        e.Position = new(6000, 0); rear.Position = new(-6000, 0); Equivalent("no detected target");
        e.Position = new(60, 0); rear.Position = new(-60, 0);
        f.AddHeat(60); Equivalent("thermal shutdown");
        f.AddHeat(-f.Heat); sim.RefreshDetection();
        f.ApplyDamage(MechLocation.RightArm, 10000); Equivalent("lost weapon mount");

        sim = HeatFixture(weapons, gunnery: 4); f = Friendly(sim); e = Enemy(sim);
        // Warm both code paths before comparing allocation; no wall-clock timing assertion.
        for (var warm = 0; warm < 3; warm++)
        {
            sim.WeaponStatuses(f, e, null, e);
            foreach (var weapon in f.Weapons) sim.WeaponStatus(f, weapon, e);
        }
        var before = GC.GetAllocatedBytesForCurrentThread();
        foreach (var weapon in f.Weapons) sim.WeaponStatus(f, weapon, e);
        var individualBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        before = GC.GetAllocatedBytesForCurrentThread();
        sim.WeaponStatuses(f, e, null, e);
        var batchedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        check(batchedBytes * 2 < individualBytes, "weapon preview batch allocates less than half of independent status queries");
        var control = HeatFixture(weapons, gunnery: 4);
        sim.Paused = control.Paused = false;
        sim.Advance(.05); control.Advance(.05);
        check(sim.History.Select(entry => entry.DebugText).SequenceEqual(control.History.Select(entry => entry.DebugText)),
            "preview queries preserve random draws, damage and simultaneous firing");
    }

    private static void CheckHeatShutdown(Action<bool, string> check)
    {
        var sim = HeatFixture([HeatGun("free", 0, 1)], 10); var f = Friendly(sim); var e = Enemy(sim);
        foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
        f.Facing = Vector2.Left; f.CurrentSpeed = 30; f.Moving = true; f.AddHeat(CombatRules.ShutdownHeat - .5); check(!f.Shutdown, "a mech keeps fighting just below 60 heat"); f.AddHeat(5.5); sim.RefreshDetection();
        check(f.Shutdown && f.Status == CombatStatus.Shutdown && !f.Active && !f.Defeated
            && f.CurrentSpeed == 0 && !f.Moving && f.WalkingSpeed == 0, "shutdown stops travel and is distinct from physical defeat");
        check(!sim.Detected(f.Side, e.Id) && sim.Detected(e.Side, f.Id), "shutdown removes sensor contribution but remains detectable and targetable");
        e.Firing = FiringMode.FireAtWill;
        check(sim.SelectTarget(e) == f && sim.CanFire(e, f, e.Weapons[0]), "active enemies can target and fire on a thermal shutdown");
        e.Firing = FiringMode.HoldFire;
        sim.Move([f.Id], new Vector2(-300, 0));
        check(f.Order == CombatOrder.Move && f.Destination == new Vector2(-300, 0), "shutdown accepts queued movement orders");
        sim.Paused = false; sim.Advance(44.9);
        check(f.Shutdown && f.Position == Vector2.Zero && f.Heat > 20 && sim.Outcome == CombatOutcome.Ongoing, "shutdown persists above restart threshold without counting as defeat");
        sim.Advance(.2);
        check(f.Active && f.Heat < 20 && f.Position != Vector2.Zero && f.Order == CombatOrder.Move, "automatic restart below twenty resumes retained movement");

        sim = HeatFixture([HeatGun("free", 0, 1)], 10); f = Friendly(sim);
        foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
        f.AddHeat(65); sim.Paused = false; sim.Advance(45);
        check(f.Heat == 20 && f.Shutdown, "exactly twenty heat does not restart due to numerical drift");
        sim.Advance(.05);
        check(f.Active && Math.Abs(f.Heat - 19.95) < .000001, "restart occurs on the first step strictly below twenty");

        sim = HeatFixture([HeatGun("free", 0, 1)], 10);
        foreach (var unit in sim.Units) { unit.AddHeat(70); unit.Firing = FiringMode.HoldFire; }
        f = Friendly(sim); f.AddHeat(15); sim.Paused = false; sim.Advance(1);
        check(sim.Outcome == CombatOutcome.Ongoing && f.Heat > 83.9 && sim.Units.All(unit => unit.Shutdown), "both sides can shut down without a draw and excess heat extends cooling");
        f.ApplyDamage(MechLocation.CenterTorso, 1000); sim.Advance(.05 + CombatRules.WindDownSeconds);
        check(sim.Outcome == CombatOutcome.Defeat && f.Status == CombatStatus.Destroyed, "physical defeat still ends combat during a thermal shutdown");

        sim = Battle(2); sim.EnemyAiEnabled = false;
        foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        friends[0].AddHeat(CombatRules.ShutdownHeat + 5); sim.Follow([friends[1].Id], friends[0].Id);
        sim.Paused = false; sim.Advance(.05);
        check(friends[1].Order == CombatOrder.Follow && friends[1].FollowTarget == friends[0].Id, "temporary shutdown preserves Follow leaders and orders");
    }

    private static void CheckFlamerHeat(Action<bool, string> check)
    {
        foreach (var reverse in new[] { false, true })
        {
            var flamers = Enumerable.Range(0, 4).Select(index => HeatGun($"flamer-{index}", 3, 2) with { Name = "Flamer", Kind = WeaponKind.Flamer, DamageProfile = new(DamageKind.Direct, 20, 1, 2) }).ToArray();
            var fixture = HeatFixture([.. flamers, HeatGun("return", 0, 1)]);
            var sim = reverse ? new CombatSimulation(fixture.Units.Reverse(), 41, BattlefieldTerrain.Flat) { EnemyAiEnabled = false } : fixture;
            var f = Friendly(sim); var e = Enemy(sim);
            f.Weapons[^1].Enabled = false;
            foreach (var weapon in e.Weapons.Take(4)) weapon.Enabled = false;
            e.HeatLimit = 60; e.AddHeat(58);
            var shots = new List<CombatShot>(); sim.ShotFired += shots.Add;
            sim.Paused = false; sim.Advance(.05);
            check(f.ShotsFired == 4 && e.ShotsFired == 1 && e.Heat == 66 && e.Shutdown && f.Heat == 12,
                $"four flamers stack eight heat above shutdown while preserving simultaneous return fire, reversed={reverse}");
            check(shots.Where(shot => shot.AttackerId == f.Id).All(shot => shot.Hit && shot.Damage == 20 && shot.TargetHeat == 2), "flamers retain ordinary damage and heat through armor");
        }
        const int missSeed = 1;
        var miss = HeatFixture([HeatGun("flamer", 3, 2) with { Name = "Flamer", Kind = WeaponKind.Flamer, DamageProfile = new(DamageKind.Direct, 20, 1, 2) }], seed: missSeed, gunnery: 4);
        miss.HitRollOverride = () => 1; Enemy(miss).Firing = FiringMode.HoldFire; miss.Paused = false; miss.Advance(.05);
        check(Friendly(miss).ShotsFired == 1 && Friendly(miss).Hits == 0 && Friendly(miss).Heat == 3 && Enemy(miss).Heat == 0,
            "missed flamer generates firing heat but no target heat");

        var snapshotAccuracy = true;
        for (var seed = 0; seed < 1; seed++)
        {
            var heated = HeatFixture([HeatGun("a", 6, 1), HeatGun("b", 6, 1)], seed: seed, gunnery: 4);
            var control = HeatFixture([HeatGun("a", 0, 1), HeatGun("b", 0, 1)], seed: seed, gunnery: 4);
            foreach (var battle in new[] { heated, control })
            {
                Friendly(battle).AddHeat(19); Friendly(battle).HeatLimit = 30;
                Enemy(battle).Firing = FiringMode.HoldFire;
                battle.Paused = false; battle.Advance(.05);
            }
            snapshotAccuracy &= Friendly(heated).Heat == 31 && Friendly(heated).ShotsFired == 2
                && Friendly(heated).Hits == Friendly(control).Hits;
        }
        check(snapshotAccuracy, "crossing into the penalties in one volley preserves start-of-exchange accuracy for every shot");

        var a = HeatFixture([HeatGun("hot", 12, 1), HeatGun("warm", 7, 1)], 10);
        var b = HeatFixture([HeatGun("hot", 12, 1), HeatGun("warm", 7, 1)], 10);
        a.Paused = b.Paused = false; a.Advance(5);
        for (var i = 0; i < 50; i++) b.Advance(.1);
        check(a.Units.Zip(b.Units).All(pair => Math.Abs(pair.First.Heat - pair.Second.Heat) < .000001
            && pair.First.ShotsFired == pair.Second.ShotsFired && pair.First.Shutdown == pair.Second.Shutdown), "heat and limit selection remain independent of frame partitioning");
    }
}
