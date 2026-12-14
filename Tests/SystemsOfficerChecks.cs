using Godot;

namespace Mech.Tests;

internal static partial class CombatChecks
{
    private static void CheckSystemsOfficer(Action<bool, string> check)
    {
        var specialist = new Officer("specialist", "Mara Vale", "mara-vale", OfficerPost.Systems, Officer.Pool(OfficerPost.Systems));
        var roster = Roster(2, "griffin");
        roster.Appoint(specialist);
        var ids = roster.Mechs.Select(item => item.Id).ToArray();
        var sim = Deploy(roster, ids);
        var friendly = Friendly(sim); var enemy = Enemy(sim);
        var skills = new SystemsSkills(true, true, true, true, true);
        void CheckSides(CombatSimulation battle) =>
            check(battle.Units.All(unit => unit.Systems == (unit.Side == CombatSide.Friendly ? skills : default)),
                "the company alone receives the Systems officer's skills on every deployment");
        CheckSides(sim);
        foreach (var offer in new[] { MissionGenerator.SimulatedPatrol(new MissionRandom(17), new Reputation()), TakeAndHoldChecks.Offer(),
            TakeAndHoldChecks.Offer() with { Kind = MissionKind.Raid } })
            CheckSides(CombatSimulation.DeployMissionOnTerrain(roster, ids, offer, 1, 4242, Biome.Grassland, terrain: BattlefieldTerrain.Flat));

        roster.DismissOfficer(specialist.Id);
        check(Deploy(roster, ids).Units.All(unit => unit.Systems == default) && friendly.Systems == skills,
            "dismissal affects future deployments without altering a battle already launched");
        roster.Appoint(specialist with { Expertise = ["Hot Start"] });
        check(Friendly(Deploy(roster, ids)).Systems == new SystemsSkills(false, true, false, false, false),
            "a single-skill officer grants only the listed bonus");

        // Two matching observers in each direction, all outside detailed range.
        var second = sim.Unit(ids[1]);
        friendly.Position = Vector2.Zero; second.Position = new(0, 70);
        enemy.Position = new(sim.DetectionRadius(friendly, enemy) * .75f, 0);
        sim.Unit("enemy-2").Position = enemy.Position + new Vector2(0, 70);
        sim.RefreshDetection();
        check(sim.DetailsVisible(CombatSide.Friendly, enemy.Id) && sim.Detected(CombatSide.Enemy, friendly.Id)
            && !sim.DetailsVisible(CombatSide.Enemy, friendly.Id), "Sensor Fusion upgrades two independent identifications only for the company");
        second.Position = new(-2000, 0); sim.RefreshDetection();
        check(sim.Detected(CombatSide.Friendly, enemy.Id) && !sim.DetailsVisible(CombatSide.Friendly, enemy.Id),
            "losing one observer immediately removes fused details");

        var baseRate = enemy.CoolingRate;
        foreach (var (heat, rate) in new[] { (0, 1.1), (20, 1.15), (40, 1.2), (60, 1.2) })
        {
            friendly.AddHeat(heat - friendly.Heat);
            check(Math.Abs(friendly.CoolingRate - baseRate * rate) < .00001, $"Thermodynamics at heat {heat}");
        }
        enemy.AddHeat(60); friendly.AddHeat(-30); enemy.AddHeat(-30);
        check(friendly.Shutdown && enemy.Shutdown, "Hot Start still requires cooling below 30");
        friendly.AdvanceHeat(.05); enemy.AdvanceHeat(.05);
        check(!friendly.Shutdown && enemy.Shutdown && friendly.Heat < enemy.Heat && friendly.HeatBand == "Warm",
            "Hot Start restarts warm and Thermodynamics removes extra heat");

        sim.PilotingRollOverride = () => 2;
        var brake = sim.RecordKnockdownDamage(second, 111);
        check(brake is { JumpBraked: true, Fell: false } && brake.Text.Contains("Jump Braking") && !second.Prone
            && second.Heat == 3 && second.JumpRecharge == 10 && second.Use.FootingKept == 0, "ready jets arrest a failed check without awarding pilot credit");
        check(sim.RecordKnockdownDamage(second, 1) is null && sim.RecordKnockdownDamage(second, 111) is { Fell: true }
            && second.Prone && second.Heat == 3, "braking clears the damage window and cannot repeat while charging");
        foreach (var jet in friendly.Spec.Components.Where(part => part.Kind == ComponentKind.JumpJet)) Hit(friendly, jet.Id);
        check(friendly.EffectiveJumpMp == 0 && sim.RecordKnockdownDamage(friendly, 111) is { Fell: true }, "lost jets cannot brake a fall");

        var arm = friendly.Locations[MechLocation.LeftArm]; var torso = friendly.Locations[MechLocation.LeftTorso];
        var armour = torso.Armor;
        friendly.ApplyDamage(MechLocation.LeftArm, arm.Armor + arm.Structure + 10);
        check(arm.Structure == 0 && torso.Armor == armour, "Damage Isolation stops overflow on the hit that destroys an arm");
        friendly.ApplyDamage(MechLocation.LeftArm, 10);
        check(torso.Armor == armour - 10, "later hits to the missing arm transfer normally");
        var center = friendly.Locations[MechLocation.CenterTorso]; armour = center.Armor;
        friendly.ApplyInternalDamage(MechLocation.RightLeg, 10000);
        check(!friendly.Intact(MechLocation.RightLeg) && center.Armor == armour, "Damage Isolation covers an explosion that destroys a leg");
        friendly.ApplyDamage(MechLocation.LeftTorso, torso.Armor + torso.Structure + 10);
        check(center.Armor == armour - 10, "torso overflow is unaffected");
    }

    private static void CheckSpecialistBonuses(Action<bool, string> check)
    {
        // Copy the test loadout, giving the benefits to the friendly side only.
        static CombatSimulation Equipped(CombatSimulation fixture, Specialty benefits)
        {
            var units = fixture.Units.Select(source => new CombatUnit(source.Id, source.Spec, source.Warrior, source.Side,
                source.Locations.Values.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure)),
                source.EquipmentState(), source.Ammo, source.Position, benefits: source.Side == CombatSide.Friendly ? benefits : default)
                { Facing = source.Facing, Firing = source.Firing });
            return new(units, 41, BattlefieldTerrain.Flat) { EnemyAiEnabled = false, Paused = false };
        }

        var laser = Equipped(LaserFixture(), Specialty.LaserOptics | Specialty.BeamStabilization);
        Friendly(laser).Weapons[1].Enabled = false;
        var beam = Friendly(laser).Weapons[0];
        laser.LaserSecondLocationOverride = _ => MechLocation.RightLeg;
        laser.HitLocationOverride = () => MechLocation.LeftArm;
        Steps(laser, 1);
        check(beam.DamageAt(beam.MaximumRange) == 38 && Enemy(laser).Weapons[0].DamageAt(beam.MaximumRange) == 25
            && laser.History[0].Shot.SecondLocation == MechLocation.LeftArm, "laser optics and stabilization affect only friendly burns");

        var cannon = Equipped(AutocannonFixture(), Specialty.Ballistics | Specialty.WalkingFire | Specialty.Snap);
        var shooter = Friendly(cannon); var gun = shooter.Weapons[0]; var target = Enemy(cannon);
        shooter.Moving = true; shooter.CurrentSpeed = shooter.CurrentRunningSpeed;
        var movingPenalty = CombatSimulation.PenaltyModifier(shooter, target, gun);
        cannon.SetPriority([shooter.Id], target.Id);
        check(shooter.SnapTarget == target.Id && CombatSimulation.PenaltyModifier(shooter, target, gun) == movingPenalty - CombatRules.RunningAimModifier,
            "assigning a new target removes the shooter movement penalty");
        shooter.LastLrmTarget = target.Id;
        cannon.HitRollOverride = () => 1;
        Steps(cannon, 1);
        check(Math.Abs(gun.Remaining - CombatRules.Cooldown(gun.Spec) * .8) < .001 && gun.Misses == 1 && shooter.SnapTarget is null
            && shooter.LastLrmTarget is null, "even a missed autocannon shot spends Snap Shot and replaces the previous LRM attack");
        cannon.SetPriority([shooter.Id], target.Id);
        check(shooter.SnapTarget is null, "repeating the same priority does not renew Snap Shot");
        cannon.SetPriority([shooter.Id], null);
        cannon.SetPriority([shooter.Id], target.Id);
        var copy = Equipped(AutocannonFixture(), shooter.Benefits);
        Friendly(copy).Apply(shooter.State());
        check(Friendly(copy).Weapons[0].MissTarget == target.Id && Friendly(copy).SnapTarget == target.Id,
            "a replica knows walking fire and a renewed Snap Shot on a previously attacked target");
        gun.Remaining = 0; cannon.HitRollOverride = () => 0; Steps(cannon, 1);
        check(gun.Misses == 0 && gun.MissTarget is null, "an autocannon hit resets walking fire");

        var rockets = Equipped(LrmFixture(), Specialty.Lrm | Specialty.Salvos);
        var rack = Friendly(rockets).Weapons[0];
        check(rack.IndirectPenalty == 0 && Math.Abs(rack.MaximumRange / Enemy(rockets).Weapons[0].MaximumRange - 1.1) < .001,
            "specialist LRMs have more reach and waive only the indirect penalty");
        var rocketeer = Friendly(rockets); var foe = Enemy(rockets);
        var unassisted = CombatSimulation.PenaltyModifier(rocketeer, foe, rack);
        rocketeer.FireTeam = Enumerable.Range(0, 4).Select(_ => Friendly(LrmFixture())).ToArray();
        foreach (var ally in rocketeer.FireTeam) ally.LastLrmTarget = foe.Id;
        check(CombatSimulation.PenaltyModifier(rocketeer, foe, rack) == unassisted - 3, "Fire for Effect caps four contributing allies at +3");
        rocketeer.FireTeam[0].LastLrmTarget = null; rocketeer.FireTeam[1].LastLrmTarget = "other";
        check(CombatSimulation.PenaltyModifier(rocketeer, foe, rack) == unassisted - 2, "only the last attack against this target contributes");
        Steps(rockets, 1);
        check(rocketeer.State().LastLrmTarget == foe.Id, "a discharged LRM salvo records its target before impact");
        var close = Equipped(LrmFixture(srm: true), Specialty.Srm);
        var victim = Enemy(close); victim.SpeedEvasiveness = 1.5; victim.JankEvasiveness = 2;
        var shortRack = Friendly(close).Weapons[0];
        var penalty = CombatSimulation.PenaltyModifier(Friendly(close), victim, shortRack);
        victim.JankEvasiveness = 0;
        check(penalty == CombatSimulation.PenaltyModifier(Friendly(close), victim, shortRack), "guided SRMs ignore jank");
        victim.SpeedEvasiveness = 0;
        check(Math.Abs(penalty - CombatSimulation.PenaltyModifier(Friendly(close), victim, shortRack) - 1.5) < .001, "guided SRMs still account for speed");

        var ppc = Equipped(PpcFixture(), Specialty.Capacitor | Specialty.EmpBlast);
        var bolt = Friendly(ppc).Weapons[0]; var observer = Enemy(ppc);
        bolt.Enabled = false; bolt.Remaining = 1;
        var fullRange = CombatRules.DetectionRadius(observer, Friendly(ppc));
        Steps(ppc, 119);
        check(bolt.Damage == 100, "time spent recharging does not count toward the five-second capacitor bonus");
        bolt.Enabled = true; Steps(ppc, 1);
        check(ppc.History[0].Shot is { Damage: 125, Splash: 62 } && bolt.Damage == 100 && observer.SensorRangeMultiplier == 1,
            "five fully charged seconds boost the next PPC bolt and its splash, spending the charge on discharge");
        bolt.Enabled = false; Steps(ppc, 10);
        check(CombatRules.DetectionRadius(observer, Friendly(ppc)) == fullRange / 2 && observer.InterferenceAimModifier == 2,
            "EMP Blast halves sensor range during ordinary PPC interference");
        var ppcCopy = Equipped(PpcFixture(), Specialty.Capacitor | Specialty.EmpBlast);
        Enemy(ppcCopy).Apply(observer.State());
        check(Enemy(ppcCopy).SensorRangeMultiplier == .5f, "replicas see EMP sensor loss");
        Steps(ppc, 100);
        check(CombatRules.DetectionRadius(observer, Friendly(ppc)) == fullRange, "sensor range returns when interference expires");

        var mg = Equipped(MachineGunFixture(), Specialty.ExplosiveRounds);
        mg.HitLocationOverride = () => MechLocation.LeftArm;
        var plating = Enemy(mg).Locations[MechLocation.LeftArm];
        plating.Armor = 5;
        var machineGun = Friendly(mg).Weapons[0];
        Steps(mg, 10);
        var internalDamage = 2 * (machineGun.Damage - 5);
        check(plating.Armor == 0 && plating.InitialStructure - plating.Structure == internalDamage
            && machineGun.Tally.InternalDealt == internalDamage && mg.History.Any(entry => entry.Shot.Impact && entry.Shot.Damage == 5 + internalDamage),
            "only damage reaching structure doubles, even on the burst that breaches armor");

        var focused = Equipped(MachineGunFixture(), Specialty.ConcentratedFire);
        var rolls = new Queue<MechLocation>([MechLocation.LeftArm, MechLocation.RightLeg, MechLocation.LeftLeg]);
        focused.HitLocationOverride = () => rolls.Dequeue();
        Steps(focused, 1);
        check(rolls.Count == 2, "no reroll against an intact target");
        Enemy(focused).Locations[MechLocation.RightArm].Armor = 0;
        Friendly(focused).Weapons[0].Remaining = 0;
        Steps(focused, 1);
        check(rolls.Count == 0 && focused.History[^1].Shot.Location == MechLocation.LeftLeg,
            "the second location stands even when still armored");

        var roster = Roster(2, "griffin");
        var ids = roster.Mechs.Select(mech => mech.Id).ToArray();
        roster.Appoint(new("med", "Test", "mara-vale", OfficerPost.Medical,
            ["Combat Medicine", "Rehabilitation", "Psychological Conditioning", "Survivor's Grit", "Trauma Surgery"]));
        roster.Appoint(new("maint", "Test", "mara-vale", OfficerPost.Maintenance, ["Preventative Maintenance", "Component Recovery"]));
        var battle = Deploy(roster, ids); var first = Friendly(battle);
        check(first.Has(Specialty.Medicine) && Enemy(battle).Benefits == Specialty.None, "a mirror does not copy specialists");
        var baseline = battle.NerveModifiers(first).Modifier;
        first.Injuries = 1;
        check(battle.NerveModifiers(first).Modifier == baseline, "first injury adds no persistent or immediate stress");
        first.Injuries = 2;
        check(battle.NerveModifiers(first).Modifier == baseline + 2 && battle.InjuryDays(first) is >= 10 and <= 20, "second wound counts normally but heals concurrently");
        first.Stress = StressLevel.Panicked; battle.NerveRollOverride = () => 12; battle.PanicEjectOverride = () => false;
        check(battle.NerveCheck(first) is { HeldOn: true, After: StressLevel.Stressed }, "holding on with conditioning drops panic one level");
        var gyro = Id(first, ComponentKind.Gyro);
        check(Hit(first, gyro) == "" && first.ItemHits(gyro) == 0 && first.Equipment[gyro] == ComponentCondition.Operational,
            "the first critical in the center torso is ignored immediately");
        var engine = Id(first, ComponentKind.FusionEngine);
        check(Hit(first, engine) != "" && first.ReportedEquipment().Single(item => item.Id == engine).Hits == 1,
            "a different component in the same location takes the next critical and keeps it after battle");
        var store = first.Spec.Ammo.First();
        var rounds = first.Shots(store.Id);
        foreach (var (slot, block) in first.UnstruckSlots(store.Location)) if (block.ItemId != store.Id) first.StrikeSlot(store.Location, slot);
        battle.CriticalRollOverride = () => 7; battle.AmmoExplosionOverride = () => false;
        first.Locations[store.Location].Armor = 0;
        check(battle.DamageWithCriticals(first, store.Location, 1).Count == 0 && first.Shots(store.Id) == rounds,
            "a different location ignores its first critical, including ammunition damage");
        check(battle.DamageWithCriticals(first, store.Location, 1).Count == 1 && first.Shots(store.Id) == 0,
            "an ignored critical leaves the same slot eligible for the next hit");
        var arm = first.Locations[MechLocation.RightArm];
        first.ApplyDamage(arm.Location, arm.Armor + arm.Structure);
        check(first.RecoveredItems().Length == 1, "a lost equipped arm yields one spare");
        first.ApplyInternalDamage(MechLocation.CenterTorso, 10000);
        check(first.Ejected && battle.SkillGains(first).Count(skill => skill == WarriorSkill.Grit) == 1, "surviving mech destruction guarantees a single Grit success");
        var pilot = battle.Unit(ids[1]); pilot.TraumaSave = true;
        check(Hit(pilot, Id(pilot, ComponentKind.Cockpit)) == "" && !pilot.Defeated && pilot.Injuries == 0,
            "the first cockpit critical is prevented before any injury or defeat");
        Hit(pilot, Id(pilot, ComponentKind.Cockpit));
        check(!pilot.WarriorKilled && pilot.Defeated && battle.InjuryDays(pilot) == 40, "trauma surgery saves the pilot without restoring the mech");
        pilot.ApplyInternalDamage(MechLocation.Head, 10000);
        check(pilot.WarriorKilled, "a destroyed head remains fatal");

        var reserves = Equipped(MachineGunFixture(), Specialty.Conservation);
        var loader = Friendly(reserves); var bin = loader.Weapons[0].Spec.AmmoKind!.Value;
        reserves.HitRollOverride = () => 1;
        var ammoBefore = loader.AmmoRemaining(bin);
        for (var shot = 0; shot < 100; shot++) { loader.Weapons[0].Remaining = 0; Steps(reserves, 1); }
        check(loader.ShotsFired == 100 && ammoBefore - loader.AmmoRemaining(bin) is > 30 and < 70,
            "Ammo Conservation saves about half the shots, including misses");
        while (loader.ConsumeAmmo(bin)) { }
        loader.Weapons[0].Remaining = 0; Steps(reserves, 5);
        check(loader.ShotsFired == 100, "an empty bin cannot fire through Ammo Conservation");

        var flameSpec = HeatGun("flamer", 0, 1) with { DamageProfile = new(DamageKind.Direct, 1, 1, 2) };
        var flames = Equipped(HeatFixture([flameSpec]), Specialty.Incendiary);
        Enemy(flames).Firing = FiringMode.HoldFire;
        Steps(flames, 1); Friendly(flames).Firing = FiringMode.HoldFire;
        Steps(flames, (int)Math.Round(3 / CombatRules.StepSeconds));
        check(Math.Abs(Enemy(flames).Heat - 5) < .001, "an incendiary flamer adds exactly three more heat after impact");

        var repeat = Roster(2, "griffin");
        repeat.Appoint(new("trainer", "Test", "mara-vale", OfficerPost.Training, ["Chassis Familiarity", "Lance Cohesion"]));
        repeat.Appoint(new("doc", "Test", "mara-vale", OfficerPost.Medical, ["Rescue Coordinator", "Buddy System", "Ejection Specialist"]));
        foreach (var mech in repeat.Mechs)
        {
            repeat.Pilot(mech)!.LastMech = mech.Id;
            repeat.Pilot(mech)!.LastLance = mech.Lance;
        }
        var team = Deploy(repeat, repeat.Mechs.Select(item => item.Id));
        var lead = Friendly(team); var mate = team.Unit(repeat.Mechs[1].Id);
        mate.Position = lead.Position + new Vector2(70, 0);
        check(lead.Piloting == Math.Max(2, lead.Warrior.Piloting - 1) && lead.Sensors == Math.Max(2, lead.Warrior.Sensors - 1)
            && team.NerveModifiers(lead).Text.Contains("Buddy System"), "returning pilots gain proficiency and composure beside their lancemates");
        mate.SafeEjection = false; team.EjectOrdered(mate); var days = team.InjuryDays(mate);
        team.EnemyAiEnabled = false; team.Paused = false; Steps(team, 2);
        check(mate.Use.Rescued && team.InjuryDays(mate) == (days + 1) / 2 && lead.Sensors == lead.Warrior.Sensors,
            "nearby rescue halves recovery, and an ejected pilot no longer boosts Sensors");
        lead.SafeEjection = true; team.EjectOrdered(lead);
        check(lead.Ejected && lead.Injuries == 0, "a successful voluntary ejection avoids the injury");

        var novice = pilot.Warrior with { Gunnery = 2, Piloting = 7, Sensors = 2, Grit = 2 };
        check(SkillGrowth.Roll(new Random(1), novice, [1, 0, 0, 0], [0, 0, 0, 0], crossTraining: true).SequenceEqual([WarriorSkill.Piloting]),
            "cross-training redirects a Legendary check to a skill with room to improve");
    }
}
