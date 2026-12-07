using Godot;

namespace Mech.Tests;

internal static partial class CombatChecks
{
    private static void CheckToHit(Action<bool, string> check)
    {
        static string Text(ToHitReadout readout) => string.Join("; ",
            new[] { readout.Title, readout.Note }.OfType<string>().Concat(readout.Lines.Select(line => $"{line.Label} {line.Value}")).Append(readout.Result));
        static string Names(ToHitReadout readout) => string.Join(", ", readout.Lines.Select(line => $"{line.Label} {line.Value}"));
        void Agrees(CombatSimulation sim, CombatUnit unit, CombatUnit target, CombatWeapon weapon)
        {
            var shot = sim.ToHit(unit, target, weapon)!;
            check(Math.Abs(shot.Chance - sim.TerrainHitChance(unit, target, weapon)) < 1e-9
                && shot.Modifiers.Where(item => item.Source > ToHitSource.BaseAim).Sum(item => item.Value) is var penalty && Math.Abs(penalty - sim.TerrainPenalty(unit, target, weapon)) < 1e-9,
                $"the itemized target number is the one the shot rolls against: {string.Join(", ", shot.Modifiers)}");
        }

        // Whole target numbers keep the odds of rolling them or more on 2d6, and the curve between them is smooth.
        for (var number = 1; number <= 14; number++)
        {
            var rolls = 0;
            for (var a = 1; a <= 6; a++) for (var b = 1; b <= 6; b++) if (a + b >= number) rolls++;
            check(Math.Abs(CombatRules.RollChance(number) - rolls / 36d) < 1e-12, $"a target number of {number} has the odds of 2d6");
        }
        check(Math.Abs(CombatRules.RollChance(8.4) - 4.6 * 5.6 / 72) < 1e-12 && Math.Abs(CombatRules.RollChance(4.5) - (1 - 3.5 * 2.5 / 72)) < 1e-12
            && CombatRules.RollChance(12.9) is > 0 and < .01 && CombatRules.RollChance(1.5) == 1 && CombatRules.RollChance(13.1) == 0
            && Enumerable.Range(20, 110).All(tenth => CombatRules.RollChance(tenth / 10d) > CombatRules.RollChance((tenth + 1) / 10d)),
            "fractional target numbers follow the bell curve, falling all the way to nothing at 13");
        check(CombatRules.ModifierText(2) == "+2" && CombatRules.ModifierText(1.25) == "+1.3" && CombatRules.ModifierText(-1) == "−1"
            && CombatRules.ModifierText(.04) == "+0" && CombatRules.ModifierText(-.04) == "+0" && CombatRules.ChanceText(.002) == "<1%"
            && CombatRules.ChanceText(0) == $"{0:P0}" && CombatRules.ChanceText(.29) == $"{.29:P0}", "modifiers read to one decimal and slim chances as under 1%");
        CheckShooterMovement(check);

        var rifle = HeatGun("rifle", 0, 1) with { Minimum = 3, Maximum = 18 };
        var sim = LrmFixture(gunnery: 4); var f = Friendly(sim); var e = Enemy(sim); var rack = f.Weapons[0];
        e.Position = new(400, 0); sim.RefreshDetection();
        var readout = sim.ReadToHit(f, rack);
        check(readout.Title == $"Test LRM → {e.Spec.Chassis} · 400 m" && readout.Note is null
            && Names(readout) == "Gunnery (Veteran) 4, Base aim +3, Range 400 m (to 1890 m) +0, Inside minimum range (540 m) +0.8, Shooter stationary −1"
            && readout.Result == $"Needs 6.8 = {CombatRules.RollChance(4 + 3 + 3 * 140d / 540 - 1):P0} per missile", $"an LRM inside minimum range lists its penalty: {Text(readout)}");
        Agrees(sim, f, e, rack);
        e.Position = new(700, 0); sim.RefreshDetection();
        check(Names(sim.ReadToHit(f, rack)).EndsWith("Range 700 m (to 1890 m) +0, Shooter stationary −1"), "the range line gives the distance and reach, and minimum range is listed only inside it");
        Agrees(sim, f, e, rack);
        foreach (var distance in new[] { 540f, 877.5f, 1215, 1890 })
        {
            e.Position = new(distance, 0); sim.RefreshDetection();
            check(CombatRules.RangeModifier(rack, distance) == 0 && CombatRules.MinimumRangeModifier(rack, distance) == 0,
                $"an LRM's range adds nothing at {distance} m");
        }
        check(CombatRules.RangeModifierShare(WeaponFamily.Laser) == .5 && CombatRules.RangeModifierShare(WeaponFamily.Lrm) == 0
            && new[] { WeaponFamily.Ppc, WeaponFamily.Flamer, WeaponFamily.MachineGun, WeaponFamily.Autocannon, WeaponFamily.Srm }
                .All(family => CombatRules.RangeModifierShare(family) == 1), "lasers take half the range modifier, LRMs none, every other weapon all of it");
        var laserSim = HeatFixture([TestLaser() with { Maximum = 9 }]); var laserShooter = Friendly(laserSim); var laser = laserShooter.Weapons[0];
        foreach (var (distance, modifier) in new[] { (50f, 0d), (430, 1), (810, 2) })
            check(Math.Abs(CombatRules.RangeModifier(laser, distance) - modifier) < 1e-6, $"a laser's range adds {modifier} at {distance} m, half the usual");
        Enemy(laserSim).Position = new(430, 0); laserSim.RefreshDetection();
        check(Names(laserSim.ReadToHit(laserShooter, laser)).Contains("Range 430 m (to 810 m) +1"), "the laser's range line shows its halved modifier");
        Agrees(laserSim, laserShooter, Enemy(laserSim), laser);

        sim = HeatFixture([rifle], gunnery: 5); f = Friendly(sim); e = Enemy(sim); var gun = f.Weapons[0];
        e.Position = new(400, 0); sim.RefreshDetection();
        readout = sim.ReadToHit(f, gun);
        check(Names(readout) == "Gunnery (Regular) 5, Base aim +3, Range 400 m (to 1620 m) +0.4, Shooter stationary −1"
            && readout.Result == $"Needs 7.4 = {CombatRules.RollChance(5 + 3 + 4 * 130d / 1350 - 1):P0}",
            $"a plain shot lists gunnery, base aim, range and standing still, and only missiles are per missile: {Text(readout)}");
        f.Stress = StressLevel.Stressed; f.Moving = true; e.SpeedEvasiveness = 2.2; e.JankEvasiveness = .6; f.AddHeat(CombatRules.HotHeat);
        f.CurrentSpeed = -f.CurrentWalkingSpeed / 2;
        readout = sim.ReadToHit(f, gun);
        check(Names(readout) == $"Gunnery (Regular) 5, MechWarrior stressed +1, Base aim +3, Range 400 m (to 1620 m) +0.4, Heat (hot) +2, Shooter reversing ({f.GroundKmh} km/h) +1, Evasiveness +2.8"
            && readout.Result == "Needs 15.2 = cannot hit", $"stress, heat, the shooter's movement and the target's evasiveness have their own lines: {Text(readout)}");
        Agrees(sim, f, e, gun);
        f.Airborne = e.Airborne = true; e.JumpFrom = e.Position; e.JumpTo = e.Position + new Vector2(45, 0); e.JumpDuration = 2.25f;
        readout = sim.ReadToHit(f, gun);
        check(Names(readout).EndsWith("Shooter jumping +3, Evasiveness +2.8"), $"jumping replaces the shooter's ground movement, and the target's evasiveness is as last sampled: {Text(readout)}");
        Agrees(sim, f, e, gun);

        sim = HeatFixture([rifle with { Rear = true }], gunnery: 5); f = Friendly(sim); e = Enemy(sim); gun = f.Weapons[0];
        e.Position = new(400, 0); sim.RefreshDetection();
        readout = sim.ReadToHit(f, gun);
        check(readout is { Note: "Aim preview", Lines.Count: 0, Result: "Outside firing arc" } && readout.Title.StartsWith("rifle (rear) → "),
            $"a weapon with no target previews the nearest contact and says why there is no shot: {Text(readout)}");
        f.Facing = Vector2.Left;
        check(sim.ReadToHit(f, gun) is { Note: null, Lines.Count: 4 }, "a rear weapon reads its own rear target");
        e.Position = new(1700, 0); sim.RefreshDetection();
        check(sim.ToHit(f, e, gun) is null, "a shot beyond maximum range has no target number");
        f.ApplyDamage(MechLocation.CenterTorso, 100000);
        check(sim.ReadToHit(f, gun) is { Lines.Count: 0, Result: "Unavailable" } gone && gone.Title == "rifle (rear)", "a defeated mech's weapons read Unavailable");

        sim = HeatFixture([rifle], gunnery: 5); f = Friendly(sim); e = Enemy(sim); gun = f.Weapons[0]; e.Position = new(400, 0); sim.RefreshDetection();
        f.Firing = FiringMode.HoldFire;
        check(sim.ReadToHit(f, gun) is { Note: "Aim preview", Lines.Count: 4 }, "a mech holding fire previews its odds");
        e.ApplyDamage(MechLocation.CenterTorso, 100000); sim.RefreshDetection();
        check(sim.ReadToHit(f, gun) is { Lines.Count: 0, Result: "Hold fire", Title: "rifle" }, "with no contact the tooltip gives the weapon's status");

        // Indirect fire counts the spotter's line.
        var rock = new BattlefieldTerrain(1, [new(TerrainKind.Rock, new Vector2(360, 0), 60, 120)], []);
        sim = LrmFixture(terrain: rock, spotters: [new Vector2(750, 360)]); f = Friendly(sim); e = Enemy(sim); sim.RefreshDetection(); rack = f.Weapons[0];
        check(sim.ReadToHit(f, rack) is { Lines.Count: 0, Result: "Line of fire blocked" }, "a blocked shot says so");
        sim.SetPriority([f.Id], e.Id);
        readout = sim.ReadToHit(f, rack);
        check(Names(readout).EndsWith($"Indirect fire (spotted by {sim.SlotLabel(sim.Units[1])}) +1, Shooter stationary −1"), $"an indirect shot names its spotter: {Text(readout)}");
        Agrees(sim, f, e, rack);
        var woods = new BattlefieldTerrain(1, [new(TerrainKind.Vegetation, new Vector2(200, 0), 60, 120)], []);
        sim = LrmFixture(terrain: woods); f = Friendly(sim); e = Enemy(sim); sim.RefreshDetection(); rack = f.Weapons[0];
        var cover = sim.VegetationModifier(f.Position, e.Position);
        check(cover > 0 && Names(sim.ReadToHit(f, rack)).EndsWith($"Vegetation {CombatRules.ModifierText(cover)}, Shooter stationary −1"),
            $"vegetation has its own line, to a tenth: {Text(sim.ReadToHit(f, rack))}");
        Agrees(sim, f, e, rack);

        sim = Battle(1, "griffin"); Arrange(sim); f = Friendly(sim); e = Enemy(sim); e.Position = f.Position + new Vector2(400, 0); f.Facing = Vector2.Right; sim.RefreshDetection();
        var ppc = f.Weapons.Single(item => item.Spec.Kind == WeaponKind.PPC);
        Hit(f, ppc.Spec.Id);
        foreach (var kind in new[] { ComponentKind.LowerArmActuator, ComponentKind.Shoulder })
            Hit(f, f.Spec.Components.First(item => item.Kind == kind && item.Location == ppc.Spec.Location).Id);
        Hit(f, f.Spec.Components.First(item => item.Kind == ComponentKind.Sensors).Id);
        f.InterferenceRemaining = 5; sim.RefreshDetection();
        readout = sim.ReadToHit(f, ppc);
        check(Names(readout).EndsWith("Electro-interference +2, Weapon damaged +2, Sensors damaged +1, Shoulder damaged +2, Arm actuators damaged +1, Shooter stationary −1"),
            $"interference and critical damage are listed one by one: {Text(readout)}");
        Agrees(sim, f, e, ppc);
    }
    /// <summary>The shooter's movement counts against its own full walk and run, after damage, heat and the ground beneath it.</summary>
    private static void CheckShooterMovement(Action<bool, string> check)
    {
        var sim = HeatFixture([HeatGun("gun", 0, 1)], gunnery: 5); var f = Friendly(sim);
        void Expect(float groundSpeed, string state)
        {
            float walk = f.CurrentWalkingSpeed * groundSpeed, run = f.CurrentRunningSpeed * groundSpeed;
            foreach (var (speed, modifier) in new[] { (0f, 0d), (walk / 4, .25), (walk, 1), ((walk + run) / 2, 1.5), (run, 2), (run * 1.5f, 2),
                (-walk / 2, 1), (-walk, 2), (-walk * 1.1f, 2) })
            {
                f.CurrentSpeed = speed;
                check(Math.Abs(f.ShooterMovementModifier(groundSpeed) - modifier) < 1e-5, $"{state}, moving at {speed:0.0} m/s adds {modifier}: {f.ShooterMovementModifier(groundSpeed)}");
            }
        }
        f.AngularVelocity = 1; f.TorsoTurning = true;
        check(f.ShooterMovementModifier(1) == -1, "standing still takes 1 off, turning and twisting included");
        f.Moving = true;
        Expect(1, "cool on open ground"); Expect(.5f, "in water"); Expect(1.25f, "on a road");
        f.AddHeat(38); Expect(1, "at 38 heat"); Expect(.7f, "at 38 heat in vegetation");
        f.ApplyDamage(MechLocation.LeftLeg, f.Locations[MechLocation.LeftLeg].Armor + f.Locations[MechLocation.LeftLeg].Structure); Expect(1, "on one leg");
        f.Airborne = true;
        check(f.ShooterMovementModifier(1) == 3, "jumping adds 3 whatever the speed");

        // A shot uses the ground beneath the shooter.
        var water = new BattlefieldTerrain(1, [new(TerrainKind.Water, Vector2.Zero, 100, 0)], []);
        var units = HeatFixture([HeatGun("gun", 0, 1)], gunnery: 5).Units;
        sim = new(units, 41, water) { EnemyAiEnabled = false, Paused = false }; f = Friendly(sim); var e = Enemy(sim);
        e.Position = new(200, 0); sim.RefreshDetection();
        f.Moving = true; f.CurrentSpeed = f.CurrentWalkingSpeed * water.SpeedFactor(f.Position);
        check(water.SpeedFactor(f.Position) < 1 && sim.ToHit(f, e, f.Weapons[0]) is { } shot && Math.Abs(shot[ToHitSource.ShooterMovement] - 1) < 1e-5
            && Math.Abs(shot.Chance - sim.TerrainHitChance(f, e, f.Weapons[0])) < 1e-9, "a full walk through water costs as much as one on open ground");
    }
}
