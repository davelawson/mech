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
                && shot.Modifiers.Where(item => item.Source > ToHitSource.BaseAim).Sum(item => item.Value) == sim.TerrainPenalty(unit, target, weapon),
                $"the itemized target number is the one the shot rolls against: {string.Join(", ", shot.Modifiers)}");
        }

        var rifle = HeatGun("rifle", 0, 1) with { Minimum = 3, Short = 6, Medium = 12, Long = 18 };
        var sim = LrmFixture(gunnery: 4); var f = Friendly(sim); var e = Enemy(sim); var rack = f.Weapons[0];
        e.Position = new(400, 0); sim.RefreshDetection();
        var readout = sim.ReadToHit(f, rack);
        check(readout.Title == $"Test LRM → {e.Spec.Chassis} · 400 m" && readout.Note is null
            && Names(readout) == "Gunnery (Veteran) 4, Base aim +3, Short range (to 630 m) +0, Inside minimum range (540 m) +2"
            && readout.Result == $"Needs 9+ on 2d6 = {10 / 36d:P0} per missile", $"an LRM inside minimum range lists its penalty: {Text(readout)}");
        Agrees(sim, f, e, rack);
        e.Position = new(700, 0); sim.RefreshDetection();
        check(Names(sim.ReadToHit(f, rack)).EndsWith("Medium range (to 1260 m) +2"), "the range line names the bracket, and minimum range is listed only inside it");
        e.Position = new(1300, 0);
        check(sim.ToHit(f, e, rack) is { } far && far[ToHitSource.Range] == 4 && far[ToHitSource.MinimumRange] == 0, "long range adds 4");

        sim = HeatFixture([rifle], gunnery: 5); f = Friendly(sim); e = Enemy(sim); var gun = f.Weapons[0];
        e.Position = new(400, 0); sim.RefreshDetection();
        readout = sim.ReadToHit(f, gun);
        check(Names(readout) == "Gunnery (Regular) 5, Base aim +3, Short range (to 540 m) +0" && readout.Result == $"Needs 8+ on 2d6 = {15 / 36d:P0}",
            $"a plain shot lists gunnery, base aim and range band, and only missiles are per missile: {Text(readout)}");
        f.Stress = StressLevel.Stressed; f.Moving = true; e.Moving = true; e.CurrentSpeed = e.UnheatedRunningSpeed; f.CurrentSpeed = -1;
        f.AddHeat(CombatRules.HotHeat);
        readout = sim.ReadToHit(f, gun);
        check(Names(readout) == $"Gunnery (Regular) 5, MechWarrior stressed +1, Base aim +3, Short range (to 540 m) +0, Heat (hot) +2, Shooter reversing +2, Target running ({e.GroundKmh} km/h) +{e.TargetMovementModifier}"
            && readout.Result == "Needs 15+ on 2d6 = cannot hit", $"stress, heat and both mechs' movement have their own lines: {Text(readout)}");
        Agrees(sim, f, e, gun);
        f.Airborne = e.Airborne = true; e.JumpFrom = e.Position; e.JumpTo = e.Position + new Vector2(45, 0); e.JumpDuration = 2.25f;
        readout = sim.ReadToHit(f, gun);
        check(Names(readout).EndsWith("Shooter jumping +3, Target jumping (72 km/h) +4"), $"jumping replaces the shooter's ground movement and adds one to the target's speed: {Text(readout)}");
        Agrees(sim, f, e, gun);

        sim = HeatFixture([rifle with { Rear = true }], gunnery: 5); f = Friendly(sim); e = Enemy(sim); gun = f.Weapons[0];
        e.Position = new(400, 0); sim.RefreshDetection();
        readout = sim.ReadToHit(f, gun);
        check(readout is { Note: "Aim preview", Lines.Count: 0, Result: "Outside firing arc" } && readout.Title.StartsWith("rifle (rear) → "),
            $"a weapon with no target previews the nearest contact and says why there is no shot: {Text(readout)}");
        f.Facing = Vector2.Left;
        check(sim.ReadToHit(f, gun) is { Note: null, Lines.Count: 3 }, "a rear weapon reads its own rear target");
        e.Position = new(1700, 0); sim.RefreshDetection();
        check(sim.ToHit(f, e, gun) is null, "a shot beyond long range has no target number");
        f.ApplyDamage(MechLocation.CenterTorso, 100000);
        check(sim.ReadToHit(f, gun) is { Lines.Count: 0, Result: "Unavailable" } gone && gone.Title == "rifle (rear)", "a defeated mech's weapons read Unavailable");

        sim = HeatFixture([rifle], gunnery: 5); f = Friendly(sim); e = Enemy(sim); gun = f.Weapons[0]; e.Position = new(400, 0); sim.RefreshDetection();
        f.Firing = FiringMode.HoldFire;
        check(sim.ReadToHit(f, gun) is { Note: "Aim preview", Lines.Count: 3 }, "a mech holding fire previews its odds");
        e.ApplyDamage(MechLocation.CenterTorso, 100000); sim.RefreshDetection();
        check(sim.ReadToHit(f, gun) is { Lines.Count: 0, Result: "Hold fire", Title: "rifle" }, "with no contact the tooltip gives the weapon's status");

        // Indirect fire counts the spotter's line.
        var rock = new BattlefieldTerrain(1, [new(TerrainKind.Rock, new Vector2(360, 0), 60, 120)], []);
        sim = LrmFixture(terrain: rock, spotters: [new Vector2(750, 360)]); f = Friendly(sim); e = Enemy(sim); sim.RefreshDetection(); rack = f.Weapons[0];
        check(sim.ReadToHit(f, rack) is { Lines.Count: 0, Result: "Line of fire blocked" }, "a blocked shot says so");
        sim.SetPriority([f.Id], e.Id);
        readout = sim.ReadToHit(f, rack);
        check(Names(readout).EndsWith($"Indirect fire (spotted by {sim.SlotLabel(sim.Units[1])}) +1"), $"an indirect shot names its spotter: {Text(readout)}");
        Agrees(sim, f, e, rack);
        var woods = new BattlefieldTerrain(1, [new(TerrainKind.Vegetation, new Vector2(200, 0), 60, 120)], []);
        sim = LrmFixture(terrain: woods); f = Friendly(sim); e = Enemy(sim); sim.RefreshDetection(); rack = f.Weapons[0];
        check(Names(sim.ReadToHit(f, rack)).EndsWith("Vegetation +1"), "vegetation has its own line");
        Agrees(sim, f, e, rack);

        sim = Battle(1, "griffin"); Arrange(sim); f = Friendly(sim); e = Enemy(sim); e.Position = f.Position + new Vector2(400, 0); f.Facing = Vector2.Right; sim.RefreshDetection();
        var ppc = f.Weapons.Single(item => item.Spec.Kind == WeaponKind.PPC);
        Hit(f, ppc.Spec.Id);
        foreach (var kind in new[] { ComponentKind.LowerArmActuator, ComponentKind.Shoulder })
            Hit(f, f.Spec.Components.First(item => item.Kind == kind && item.Location == ppc.Spec.Location).Id);
        Hit(f, f.Spec.Components.First(item => item.Kind == ComponentKind.Sensors).Id);
        f.InterferenceRemaining = 5; sim.RefreshDetection();
        readout = sim.ReadToHit(f, ppc);
        check(Names(readout).EndsWith("Electro-interference +2, Weapon damaged +2, Sensors damaged +1, Shoulder damaged +2, Arm actuators damaged +1"),
            $"interference and critical damage are listed one by one: {Text(readout)}");
        Agrees(sim, f, e, ppc);
    }
}
