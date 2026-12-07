using Godot;
using System.Text.Json;

namespace Mech.Tests;

internal static partial class CombatChecks
{
    private static ForceRoster Roster(int count = 1, string definition = "awesome")
    {
        var roster = ForceRoster.Create("Tactical checks", Enumerable.Repeat(DraftCatalog.Mech(definition), count), TestPilots.Warriors.Take(count));
        for (var i = 0; i < count; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        return roster;
    }
    // Existing combat checks isolate combat/locomotion on flat ground; TerrainChecks exercises production terrain.
    private static CombatSimulation Deploy(ForceRoster roster, IEnumerable<string> selected, int seed = 41) =>
        CombatSimulation.DeployOnTerrain(roster, selected, BattlefieldTerrain.Flat, seed);
    private static CombatSimulation Battle(int count = 1, string definition = "awesome", int seed = 41)
    { var roster = Roster(count, definition); return Deploy(roster, roster.Mechs.Select(item => item.Id), seed); }
    private static CombatUnit Friendly(CombatSimulation sim) => sim.Units.First(item => item.Side == CombatSide.Friendly);
    private static CombatUnit Enemy(CombatSimulation sim) => sim.Units.First(item => item.Side == CombatSide.Enemy);
    private static void Arrange(CombatSimulation sim, float distance = 240)
    {
        sim.EnemyAiEnabled = false;
        Friendly(sim).Position = Vector2.Zero; Enemy(sim).Position = new Vector2(distance, 0);
        Friendly(sim).Facing = Vector2.Right; Enemy(sim).Facing = Vector2.Left;
        sim.RefreshDetection();
    }
    private static void CheckLances(Action<bool, string> check, Action<Action, string> reject)
    {
        var pooled = Roster(4); pooled.SetLance("mech-4", null);
        check(CombatSimulation.UnavailableReason(pooled, pooled.Mechs[3]) == "In reserve", "reserve mechs cannot deploy");
        reject(() => Deploy(pooled, ["mech-1", "mech-4"]), "a deployment with a reserve mech is rejected");

        var roster = ForceRoster.Create("Two lances", Enumerable.Repeat(DraftCatalog.Mech("awesome"), 5), TestPilots.Warriors.Take(5), lances: 2);
        for (var i = 0; i < 5; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var sim = Deploy(roster, roster.Mechs.Select(item => item.Id));
        var (leader, player) = (sim.Unit("mech-1"), sim.Unit("mech-5"));
        check(sim.Players.SequenceEqual([0, 1]) && leader.Lance == 0 && player.Lance == 1 && sim.Units.Where(item => item.Side == CombatSide.Enemy).All(item => item.Lance is null),
            "each lance deploys under its own player slot");
        check(sim.Paused && sim.PauseHolds.SetEquals([0, 1]), "every player's pause toggle starts on");
        sim.Execute(new PauseCommand(false), 0);
        check(sim.Paused && sim.PauseHolds.SetEquals([1]), "the battle stays paused while any player holds a pause");
        sim.Execute(new PauseCommand(false), 1);
        check(!sim.Paused, "the battle runs once every player releases their pause");
        sim.Execute(new PauseCommand(true), 1);
        check(sim.Paused && sim.PauseHolds.SetEquals([1]), "any player pauses the battle");
        sim.Execute(new MovementCommand(["mech-1", "mech-5"], MovementMode.Run), 1);
        check(leader.Movement == MovementMode.Walk && player.Movement == MovementMode.Run, "a player's orders reach only their own lance");
        sim.Execute(new HoldCommand(["mech-1"]), 1);
        sim.Execute(new MoveCommand(["mech-1"], new Vector2(0, 100)), 0);
        check(leader.Order == CombatOrder.Move, "the leader orders their own lance");
        reject(() => sim.Execute(new PauseCommand(false), 2), "a player with no lance in the battle sends no commands");
        reject(() => Deploy(roster, roster.Mechs.Take(4).Append(roster.Mechs[4]).Select(item => item.Id).Prepend("mech-1")), "duplicates stay rejected across lances");
        sim.Paused = false;
        check(!sim.Paused && sim.PauseHolds.Count == 0, "unpausing outright releases every player's toggle");
    }
    public static void Run(Action<bool, string> check)
    {
        void Reject(Action action, string message)
        {
            var rejected = false;
            try { action(); } catch (ArgumentException) { rejected = true; }
            check(rejected, message);
        }
        var roster = Roster(4); var before = JsonSerializer.Serialize(roster.Snapshot());
        var sim = Deploy(roster, roster.Mechs.Select(item => item.Id), 12);
        check(sim.Paused && sim.Units.Count == 8 && sim.Units.All(item => item.Weapons.All(weapon => weapon.Remaining == 0)), "deployment starts paused with ready independent weapons and mirrored force");
        check(sim.Units.All(item => item.Movement == MovementMode.Walk) && sim.Contacts(CombatSide.Friendly).Count == 0, "deployment starts walking outside detection");
        check(sim.Units.Where(item => item.Side == CombatSide.Enemy).Zip(sim.Units.Where(item => item.Side == CombatSide.Friendly))
            .All(pair => pair.First.Spec == pair.Second.Spec && pair.First.Warrior == pair.Second.Warrior), "opposition mirrors definitions and warrior skills");
        Reject(() => Deploy(roster, []), "empty deployment rejected");
        CheckLances(check, Reject);
        CheckTimeScale(check, Reject);
        Reject(() => Deploy(roster, ["mech-1", "mech-1"]), "duplicate deployment rejected");
        Reject(() => Deploy(roster, ["unknown"]), "unknown deployment rejected");
        var tooMany = Roster(5);
        Reject(() => Deploy(tooMany, tooMany.Mechs.Select(item => item.Id)), "more than four rejected");
        roster.Assign("mech-1", null);
        check(CombatSimulation.UnavailableReason(roster, roster.Mechs[0])!.Contains("No assigned"), "uncrewed mech explains exclusion");
        Reject(() => Deploy(roster, ["mech-1"]), "uncrewed deployment rejected");
        roster.Assign("mech-1", roster.Warriors[0].Id);
        roster.SetHealth(roster.Warriors[0].Id, WarriorHealth.Injured, new DateOnly(3025, 1, 3), Campaign.StartDate);
        check(CombatSimulation.UnavailableReason(roster, roster.Mechs[0])!.Contains("Injured"), "injured assignment explains exclusion");
        Reject(() => Deploy(roster, ["mech-1"]), "injured pilot deployment rejected");
        roster.SetHealth(roster.Warriors[0].Id, WarriorHealth.Healthy, null, Campaign.StartDate);
        var saved = roster.Snapshot(); var stock = saved.Mechs[0];
        var damaged = stock with
        {
            Locations = stock.Locations.Select(loc => loc.Location == MechLocation.CenterTorso ? loc with { Armor = loc.Armor - 3 } : loc).ToArray(),
            Equipment = stock.Equipment.Select(item => item.Id == roster.Mechs[0].Spec.Weapons[0].Id ? item with { Condition = ComponentCondition.Destroyed } : item).ToArray(),
            Ammo = stock.Ammo.Select(item => item with { Shots = item.Shots / 2 }).ToArray()
        };
        var damagedRoster = ForceRoster.Restore(saved with { Mechs = [damaged] }, Campaign.StartDate);
        var copied = Deploy(damagedRoster, [damaged.Id]);
        check(copied.Units.All(unit => unit.Locations[MechLocation.CenterTorso].Armor == stock.Locations.Single(loc => loc.Location == MechLocation.CenterTorso).Armor
            && unit.Equipment.Values.All(condition => condition == ComponentCondition.Operational)
            && unit.Ammo.All(bin => bin.Shots == unit.Spec.Ammo.Single(item => item.Id == bin.Id).Shots)), "mirror restores armor, equipment and ammo on both sides");
        var damagedBefore = JsonSerializer.Serialize(damagedRoster.Snapshot());
        var randomized = CombatSimulation.DeployOnTerrain(damagedRoster, [damaged.Id], BattlefieldTerrain.Flat, opponent: SimulationOpponent.Randomized);
        check(Friendly(randomized).Locations[MechLocation.CenterTorso].Armor + 3 == Friendly(copied).Locations[MechLocation.CenterTorso].Armor
            && !Friendly(randomized).WeaponUsable(Friendly(randomized).Weapons[0]), "randomized battle retains friendly campaign condition");
        foreach (var battle in new[] { copied, randomized })
        {
            foreach (var unit in battle.Units) unit.ApplyDamage(MechLocation.CenterTorso, 10000);
            battle.End();
        }
        check(JsonSerializer.Serialize(damagedRoster.Snapshot()) == damagedBefore, "neither simulation mode repairs or damages the campaign roster");
        CheckRandomizedOpposition(check);
        CheckMissionDeployment(check);
        CheckSkillUse(check);
        CheckDropPhase(check);
        var nonoperational = ForceRoster.Restore(saved with { Mechs = [stock with { Locations = stock.Locations.Select(loc => loc.Location == MechLocation.LeftLeg ? loc with { Structure = 0 } : loc).ToArray() }] }, Campaign.StartDate);
        check(CombatSimulation.UnavailableReason(nonoperational, nonoperational.Mechs[0])!.Contains("not operational"), "nonoperational mech explains exclusion");

        var f = Friendly(sim); var e = Enemy(sim);
        var group = sim.Units.Where(item => item.Side == CombatSide.Friendly).Select(item => item.Id).ToArray();
        sim.Move(group, new Vector2(2880, 2880));
        var destinations = group.Select(id => sim.Unit(id).Destination).ToArray();
        check(destinations.All(point => CombatRules.Clamp(point) == point) && destinations.SelectMany((point, i) => destinations.Skip(i + 1).Select(other => point.DistanceTo(other))).All(distance => distance >= CombatRules.UnitRadius * 2), "group destinations remain separated at arena corner");
        var original = f.Position; sim.Advance(1);
        check(f.Position == original && sim.Elapsed == 0, "paused commands do not advance combat");
        f.Movement = MovementMode.Run; sim.Move([f.Id], new Vector2(-300, 750));
        check(f.Destination == new Vector2(-300, 750) && f.Movement == MovementMode.Run, "new Move replaces order and preserves run mode");
        sim.Paused = false; sim.Advance(.5);
        check(f.Position != original && f.Moving, "resume executes queued movement");

        sim = Battle(); Arrange(sim); f = Friendly(sim); e = Enemy(sim);
        check(!f.MaintainRange && !e.MaintainRange, "every mech starts out not maintaining range");
        sim.SetPriority([f.Id], e.Id); sim.Paused = false; sim.Advance(.1);
        check(f.Position == Vector2.Zero && f.PriorityTarget == e.Id && f.Order == CombatOrder.Hold, "without Maintain Range a priority target does not cause pursuit");
        sim.Paused = true; f.MaintainRange = true; f.PreferredDistance = 90;
        f.Facing = Vector2.Down; // Already aligned: this check isolates order/target independence.
        sim.Move([f.Id], new Vector2(0, 240));
        check(f.Order == CombatOrder.Move && f.PriorityTarget == e.Id, "Move takes over from Maintain Range and keeps the priority target");
        sim.Paused = false; sim.Advance(.1);
        check(f.Position.Y > 0 && Math.Abs(f.Position.X) < .03 && f.ShotsFired > 0, "Move fires opportunistically without diverting");
        sim.Hold([f.Id]); sim.Advance(.5);
        check(f.Position.X > 0 && f.Order == CombatOrder.Hold, "an idle mech closes to its preferred distance from its priority target");
        sim.Move([f.Id], f.Position); sim.Advance(.1);
        check(f.Order == CombatOrder.Hold, "completed Move holds position");
        CheckMaintainRange(check);
        CheckDesiredSpeed(check);
        CheckAmmoEconomy(check);

        CheckTargeting(check);
        CheckExtendedRanges(check);
        CheckEvasiveness(check);
        CheckToHit(check);
        CheckReadouts(check);
        CheckDetection(check);
        CheckSensors(check);
        CheckDamage(check);
        CheckNavigation(check);
        CheckFollowing(check);
        CheckOrderQueue(check);
        CheckDefeatedFocus(check);
        CheckLocomotion(check);
        CheckTorsoTwisting(check);
        CheckHeat(check);
        CheckCombatLog(check);
        CheckOutcomes(check);
        CheckLasers(check);
        CheckAutocannons(check);
        CheckMachineGuns(check);
        CheckLrms(check);
        CheckPpcs(check);

        sim = Deploy(roster, roster.Mechs.Select(item => item.Id), 12);
        foreach (var unit in sim.Units.Where(item => item.Side == CombatSide.Friendly)) unit.ApplyDamage(MechLocation.CenterTorso, 5000);
        sim.Paused = false; sim.Advance(.1); sim.End();
        check(JsonSerializer.Serialize(roster.Snapshot()) == before, "deployment, damage and completion never mutate source roster or equipment");
        check(CombatRules.Damage(DraftCatalog.Mech("jenner").Weapons.Single(item => item.Name == "SRM 4")) == 80, "missile rack delivers one full damage packet");
        check(CombatRules.Damage(DraftCatalog.Mech("catapult").Weapons.First(item => item.Name == "LRM 15")) == 150, "LRM packet retains stock per-missile damage");
        var a = Battle(seed: 73); var b = Battle(seed: 73); Arrange(a); Arrange(b); a.Paused = b.Paused = false;
        a.Advance(10); for (var i = 0; i < 100; i++) b.Advance(.1);
        check(a.Units.Zip(b.Units).All(pair => pair.First.Hits == pair.Second.Hits && pair.First.ArmorLost == pair.Second.ArmorLost), "fixed-step combat is independent of frame partitioning");
        CheckJumping(check);
        CheckCriticalHits(check);
        CheckKnockdowns(check);
        CheckStress(check);
        CheckBattleSummary(check);
        RunEngagements(check);
    }
    /// <summary>Fast-forward steps the same fixed steps four times as fast, and the battle state carries the speed.</summary>
    /// <summary>Maintain Range: the slider's steps, backing off, searching where the target was last seen, unchecking, and Hold fire.</summary>
    private static void CheckMaintainRange(Action<bool, string> check)
    {
        check(CombatRules.LowestPreferredStep == 200 && CombatRules.HighestPreferredStep == 1800, "the slider runs from 200 m to 1800 m");
        check(CombatRules.RoundPreferredDistance(90) == 200 && CombatRules.RoundPreferredDistance(249) == 200
            && CombatRules.RoundPreferredDistance(250) == 300 && CombatRules.RoundPreferredDistance(1890) == 1800, "defaults round to the nearest slider step");

        var sim = Battle(); Arrange(sim, 150); var f = Friendly(sim); var e = Enemy(sim);
        f.Firing = FiringMode.HoldFire; f.PreferredDistance = 400; f.MaintainRange = true;
        sim.SetPriority([f.Id], e.Id); sim.Paused = false; sim.Advance(10);
        check(f.Position.X < -50 && f.Order == CombatOrder.Hold, $"a mech too close backs away to its preferred distance ({f.Position})");
        check(f.ShotsFired == 0, "Hold fire fires at nothing, not even the priority target");

        sim.Execute(new MaintainRangeCommand([f.Id], false));
        var stopped = f.Position; sim.Advance(3);
        check(!f.MaintainRange && f.Position.DistanceTo(stopped) < 5, "unchecking Maintain Range leaves the mech where it is");
        sim.Execute(new DistanceCommand([f.Id], 200));
        check(f.MaintainRange && f.PreferredDistance == 200, "choosing a distance turns Maintain Range back on");

        // Lost contact: head for the last-known position, keep the priority target, and wait there.
        sim = Battle(); Arrange(sim, 600); f = Friendly(sim); e = Enemy(sim);
        f.Firing = FiringMode.HoldFire; f.PreferredDistance = 200; f.MaintainRange = true;
        sim.SetPriority([f.Id], e.Id);
        e.Position = new Vector2(-2700, 2700); sim.RefreshDetection();
        check(!sim.Detected(CombatSide.Friendly, e.Id), "the priority target slips out of detection");
        sim.Paused = false; sim.Advance(90);
        check(f.Position.DistanceTo(new Vector2(600, 0)) < 20 && f.PriorityTarget == e.Id && f.Order == CombatOrder.Hold,
            $"a mech goes to its lost priority target's last-known position and keeps the target ({f.Position})");
    }
    /// <summary>The speed gauge's desired speed: a fixed km/h for the selection, capped by the current running speed (walking in
    /// reverse), at least 10 km/h, with Walk and Run as presets.</summary>
    private static void CheckDesiredSpeed(Action<bool, string> check)
    {
        static float Kmh(float speed) => speed * CombatRules.KmhPerMetrePerSecond;
        var sim = Battle(); Arrange(sim, 3000); var f = Friendly(sim);
        f.Firing = FiringMode.HoldFire;
        check(Math.Abs(f.DesiredSpeed - f.UnheatedWalkingSpeed) < .001f && f.Movement == MovementMode.Walk, "a mech starts with its walking speed desired");
        sim.Execute(new SpeedCommand([f.Id], 20 / CombatRules.KmhPerMetrePerSecond));
        sim.Move([f.Id], new Vector2(0, 2500)); sim.Paused = false; sim.Advance(15);
        check(Math.Abs(Kmh(f.CurrentSpeed) - 20) < .5f && f.Gait == Gait.Walking, $"a mech travels at its desired 20 km/h ({Kmh(f.CurrentSpeed):0.0})");
        sim.Execute(new SpeedCommand([f.Id], 1));
        check(Math.Abs(Kmh(f.DesiredSpeed) - 10) < .01f, "the desired speed is at least 10 km/h");
        sim.Execute(new SpeedCommand([f.Id], 500));
        check(Math.Abs(f.DesiredSpeed - f.UnheatedRunningSpeed) < .001f && f.Movement == MovementMode.Run, "the desired speed is capped at the running speed");
        f.AddHeat(CombatRules.HotHeat + 2);
        check(Math.Abs(f.Speed - f.UnheatedRunningSpeed * f.HeatSpeedMultiplier) < .001f && f.HeatSpeedMultiplier is > .5f and < .6f, "a hot mech's lower running speed caps its desired speed");
        f.Movement = MovementMode.Walk;
        check(Math.Abs(f.DesiredSpeed - f.CurrentWalkingSpeed) < .001f && f.Movement == MovementMode.Walk, "Walk sets the current walking speed");
        f.Movement = MovementMode.Run;
        check(Math.Abs(f.DesiredSpeed - f.CurrentRunningSpeed) < .001f, "Run sets the current running speed");
        sim.Advance(15);
        check(f.Gait == Gait.Running == (f.CurrentSpeed > f.UnheatedWalkingSpeed + .00001f) && f.MovementHeatRate == (f.Gait == Gait.Running
            ? CombatRules.RunningHeatRate : CombatRules.WalkingHeatRate), "running heat follows actual speed above the walking speed");

        // Backing away to the preferred distance reverses at no more than the desired speed.
        sim = Battle(); Arrange(sim, 150); f = Friendly(sim); var e = Enemy(sim);
        f.Firing = FiringMode.HoldFire; f.PreferredDistance = 400; f.MaintainRange = true;
        sim.Execute(new SpeedCommand([f.Id], 10 / CombatRules.KmhPerMetrePerSecond));
        sim.SetPriority([f.Id], e.Id); sim.Paused = false;
        var slowest = 0f;
        for (var i = 0; i < 40; i++) { sim.Advance(.25); slowest = Math.Min(slowest, f.CurrentSpeed); }
        check(slowest < 0 && Kmh(-slowest) <= 10.01f, $"reverse is capped by the desired speed ({Kmh(slowest):0.0} km/h)");
    }
    /// <summary>Ammo economy holds back ammo-fed weapons whose shots carry more penalty modifiers than its step allows; energy
    /// weapons and heat are untouched.</summary>
    private static void CheckAmmoEconomy(Action<bool, string> check)
    {
        check(CombatRules.AmmoAllowance(0) == 10 && CombatRules.AmmoAllowance(10) == 0 && CombatRules.AmmoAllowance(4) == 6
            && CombatRules.AmmoAllowance(-3) == 10 && CombatRules.AmmoAllowance(99) == 0, "each economy step accepts one less modifier, +10 down to +0");
        var sim = Battle(definition: "thunderbolt");
        var f = Friendly(sim); var e = Enemy(sim);
        var gun = f.Weapons.Where(item => item.Spec.AmmoKind is not null && item.Spec.Minimum == 0 && !item.Spec.Rear)
            .OrderByDescending(item => item.MaximumRange).First();
        var energy = f.Weapons.Where(item => item.Spec.AmmoKind is null && !item.Spec.Rear).OrderByDescending(item => item.MaximumRange).First();
        check(f.AmmoEconomy == 0 && e.AmmoEconomy == 0, "every mech starts with no ammo restriction");
        bool Chosen(CombatWeapon weapon) => sim.HeatOrderedCandidates(f, e, null).Any(shot => shot.Weapon == weapon);
        void Place(float distance) { Arrange(sim, distance); f.Moving = e.Moving = false; f.CurrentSpeed = e.CurrentSpeed = 0; }

        // Standing still takes 1 off, so the whole penalty is 0 a quarter of the way from 50 m to the maximum range.
        Place(CombatRules.PointBlankRange + (gun.MaximumRange - CombatRules.PointBlankRange) / 4);
        check(Math.Abs(sim.TerrainPenalty(f, e, gun)) < 1e-6, "standing still offsets the first quarter of a gun's range penalty");
        Place(200);
        check(sim.TerrainPenalty(f, e, gun) < 0 && Combat(sim, f, e, gun), "a still shooter closer than that has a bonus against a still target");
        sim.Execute(new AmmoEconomyCommand([f.Id], 10));
        check(f.AmmoEconomy == 10 && Chosen(gun), "at full economy an ammo weapon still takes a perfect shot");
        Place(241);
        check(!Chosen(gun) && sim.WeaponStatus(f, gun, e).StartsWith("Saving ammo (+0.1 over +0)"),
            $"a penalty of a hundredth over the allowance holds an ammo weapon back, and reads as more than it: {sim.WeaponStatus(f, gun, e)}");
        Place(600);
        check(Math.Abs(sim.TerrainPenalty(f, e, gun) - (4 * (600d - 50) / (gun.MaximumRange - 50) - 1)) < 1e-5 && !Chosen(gun)
            && sim.WeaponStatus(f, gun, e).StartsWith("Saving ammo (+1.9 over +0)"),
            $"at full economy range holds an ammo weapon back: {sim.WeaponStatus(f, gun, e)}");
        check(Chosen(energy), "energy weapons ignore ammo economy");
        sim.Execute(new AmmoEconomyCommand([f.Id], 9));
        check(!Chosen(gun), "economy 9 accepts only +1");
        sim.Execute(new AmmoEconomyCommand([f.Id], 8));
        check(Chosen(gun), "economy 8 accepts a penalty just under +2");

        // A held weapon spends neither ammunition nor heat.
        sim.Execute(new AmmoEconomyCommand([f.Id], 10));
        var kind = gun.Spec.AmmoKind!.Value; var shots = f.AmmoRemaining(kind);
        foreach (var weapon in f.Weapons) weapon.Enabled = weapon == gun;
        var heat = f.Heat; sim.EnemyAiEnabled = false; e.Firing = FiringMode.HoldFire;
        sim.Paused = false; sim.Advance(.05); sim.Paused = true;
        check(f.AmmoRemaining(kind) == shots && gun.Remaining == 0 && f.Heat <= heat + .001, "a weapon saving ammo does not fire, spend shots or add heat");
        foreach (var weapon in f.Weapons) weapon.Enabled = true;

        Place(200);
        f.AddHeat(CombatRules.WarmHeat + 10);
        check(f.HeatAimModifier == 1 && sim.TerrainPenalty(f, e, gun) > 0 && !Chosen(gun),
            "the shooter's own heat counts against full economy");
        sim.Execute(new AmmoEconomyCommand([f.Id], 0));
        Place(gun.MaximumRange * .95f); f.Moving = true; f.CurrentSpeed = f.UnheatedRunningSpeed;
        check(sim.TerrainPenalty(f, e, gun) >= 6 && Chosen(gun) == (sim.TerrainHitChance(f, e, gun) > 0),
            "with no restriction an ammo weapon fires at maximum range on the run whenever it can hit");
        sim.Execute(new AmmoEconomyCommand([f.Id], 42));
        check(f.AmmoEconomy == 10, "the economy command clamps to 10");
    }
    private static bool Combat(CombatSimulation sim, CombatUnit f, CombatUnit e, CombatWeapon weapon) =>
        sim.HeatOrderedCandidates(f, e, null).Any(shot => shot.Weapon == weapon);
    private static void CheckTimeScale(Action<bool, string> check, Action<Action, string> reject)
    {
        CombatSimulation Moving()
        {
            var sim = Battle(2); Arrange(sim); sim.Paused = false;
            var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).Select(unit => unit.Id).ToArray();
            sim.Execute(new MoveCommand(friends, new Vector2(0, 600)));
            return sim;
        }
        var normal = Moving(); var fast = Moving();
        check(fast.TimeScale == 1 && fast.State().FastPicks is [], "a battle starts at 1x");
        fast.TimeScale = CombatSimulation.FastTimeScale;
        for (var i = 0; i < 4; i++) normal.Advance(1);
        fast.Advance(1);
        check(Math.Abs(fast.Elapsed - 4) < 1e-6 && Math.Abs(normal.Elapsed - fast.Elapsed) < 1e-6
            && normal.Units.Zip(fast.Units).All(pair => pair.First.Position.DistanceTo(pair.Second.Position) < 1e-3),
            "one second at 4x is the same battle as four seconds at 1x");
        check(fast.State().FastPicks is [Campaign.LeaderSlot], "the battle state carries every player's speed pick");
        reject(() => fast.TimeScale = 2, "only 1x and 4x are battle speeds");
        fast.Paused = true; fast.Advance(1);
        check(Math.Abs(fast.Elapsed - 4) < 1e-6, "a paused battle stays still at 4x");
    }
    private static void CheckRandomizedOpposition(Action<bool, string> check)
    {
        foreach (var definitions in new[]
        {
            new[] { "jenner" }, new[] { "awesome", "wolverine" },
            new[] { "wolverine", "catapult", "wolverine" }, new[] { "awesome", "awesome", "awesome", "awesome" },
            new[] { "awesome", "jenner", "catapult", "wolverine" }
        })
        {
            var roster = ForceRoster.Create("Random opposition checks", definitions.Select(DraftCatalog.Mech), TestPilots.Warriors.Take(definitions.Length));
            for (var i = 0; i < definitions.Length; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
            var before = JsonSerializer.Serialize(roster.Snapshot());
            var signatures = new HashSet<string>();
            for (var seed = 0; seed < 12; seed++)
            {
                var sim = CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Reverse().Select(mech => mech.Id), BattlefieldTerrain.Flat,
                    seed, SimulationOpponent.Randomized);
                var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
                var enemies = sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
                check(enemies.Length == definitions.Length && friends.Zip(enemies).All(pair => pair.First.Spec.WeightClass == pair.Second.Spec.WeightClass),
                    "random opposition matches count and each selected weight category, including repeats");
                check(enemies.All(unit => unit.Equipment.Values.All(condition => condition == ComponentCondition.Operational)
                    && unit.Locations.Values.All(loc => loc.Armor == unit.Spec.Locations.Single(stock => stock.Location == loc.Location).Armor)
                    && unit.Ammo.All(bin => bin.Shots == unit.Spec.Ammo.Single(stock => stock.Id == bin.Id).Shots)
                    && PilotGenerator.Valid(unit.Warrior)
                    && unit.Warrior.SkillPoints <= WarriorSkills.Bracket(unit.Spec.WeightClass == MechWeightClass.Assault ? WarriorExperience.Sergeant : WarriorExperience.Corporal).Max),
                    "drafted enemies are pristine with legal pilots assigned by draft column");
                signatures.Add(string.Join(",", enemies.Select(unit => $"{unit.Spec.Id}/{unit.Warrior.Id}")));
                foreach (var unit in sim.Units) unit.ApplyDamage(MechLocation.CenterTorso, 10000);
                sim.End();
            }
            check(signatures.Count > 1, "fresh enemy drafts vary across simulation seeds");
            check(JsonSerializer.Serialize(roster.Snapshot()) == before, "random drafting and combat preserve the player's roster");
        }
        var fullRoster = InitialDraft.CreateRandom(new Random(73)).Establish();
        var expected = InitialDraft.CreateRandom(new Random(91)).Establish();
        var battle = CombatSimulation.DeployOnTerrain(fullRoster, fullRoster.Mechs.Select(mech => mech.Id), BattlefieldTerrain.Flat, 91, SimulationOpponent.Randomized);
        check(battle.Units.Where(unit => unit.Side == CombatSide.Enemy).Zip(expected.Mechs)
            .All(pair => pair.First.Spec == pair.Second.Spec && pair.First.Warrior == expected.Pilot(pair.Second)!.Spec),
            "random opposition uses the same fresh candidate pools and random selections as a player draft");
    }
    private static void CheckMissionDeployment(Action<bool, string> check)
    {
        var chart = StarChart.Instance;
        var system = chart.Systems.First(item => item.Biome is not null && item.Biome != Biome.Valley);
        var offer = new MissionOffer("offer-1", "Checks", "Briefing", "Objective", system.Id, new DateOnly(3025, 1, 1),
            [new("locust", WarriorExperience.Corporal), new("atlas", WarriorExperience.Sergeant), new("jenner", WarriorExperience.Lieutenant), new("awesome", WarriorExperience.Captain)],
            100_000, 0, 0, Party.Pirates, new(PartyKind.LocalForces, null, "Checks Guard"), MissionKind.Raid);
        var roster = Roster(1);
        var sim = CombatSimulation.DeployMission(roster, [roster.Mechs[0].Id], offer, 5, 183);
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        var enemies = sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
        check(friends.Length == 1 && enemies.Select(unit => unit.Spec.Id).SequenceEqual(offer.Opposition.Select(item => item.MechId))
            && enemies.Select(unit => unit.Id).SequenceEqual(["enemy-1", "enemy-2", "enemy-3", "enemy-4"]) && friends[0].Id == roster.Mechs[0].Id,
            "a mission deploys the selected force against its exact opposition");
        check(enemies.Zip(offer.Opposition).All(pair => pair.First.Warrior.Gunnery == MissionTuning.EnemySkill[(int)pair.Second.Rank]
                && pair.First.Warrior.Piloting == pair.First.Warrior.Gunnery && pair.First.Warrior.Sensors == pair.First.Warrior.Gunnery)
            && MissionTuning.EnemySkill.SequenceEqual([7, 6, 5, 4, 3, 2]),
            "enemy pilots without rolled skills are skilled by rank: Private 7, Private First Class 6, Corporal 5, Sergeant 4, Lieutenant 3, Captain 2");
        var rolled = CombatSimulation.DeployMission(roster, [roster.Mechs[0].Id], offer with { Opposition = [EnemyMech.Piloted("locust", new EnemySkills(3, 5, 6, 4))] }, 5, 183)
            .Units.Single(unit => unit.Side == CombatSide.Enemy).Warrior;
        check(rolled is { Gunnery: 3, Piloting: 5, Sensors: 6, Grit: 4 } && rolled.Callsign == $"{WarriorSkills.RankName(rolled.Rank)} 1",
            "a mission deploys enemy pilots with their rolled skills");
        check(enemies.All(unit => unit.ArmorLost == 0 && unit.StructureLost == 0 && unit.Equipment.Values.All(item => item == ComponentCondition.Operational)
            && unit.Ammo.All(bin => bin.Shots == unit.Spec.Ammo.Single(stock => stock.Id == bin.Id).Shots)), "mission opposition starts pristine");
        check(sim.Terrain.Biome == system.Biome && sim.Terrain.Seed == 183, "a mission is fought on its system's biome");
        check(sim.FriendlyZone is { } zone && sim.EnemyZone is { } enemyZone && enemyZone.Edge == DropZone.Opposite(zone.Edge)
            && friends.All(unit => zone.Depth(unit.Position) >= CombatRules.DropEdgePadding - CombatRules.DropSiteRadius
                && zone.Depth(unit.Position) <= CombatRules.DropZoneDepth + CombatRules.DropSiteRadius && unit.Facing.IsEqualApprox(zone.Inward))
            && enemies.All(unit => enemyZone.Depth(unit.Position) <= CombatRules.DropZoneDepth + CombatRules.DropSiteRadius
                && unit.Facing.IsEqualApprox(enemyZone.Inward)),
            "each side drops in its own zone on opposite edges, facing into the arena");
        check(enemies.All(unit => enemies.All(other => other == unit || other.Position.DistanceTo(unit.Position) >= CombatRules.DropMechSpacing - 1e-3f))
            && enemies.Max(unit => unit.Position.X) - enemies.Min(unit => unit.Position.X) <= CombatRules.DropSiteRadius * 2,
            "an enemy lance scatters across one drop site, its mechs apart");
        var company = ForceRoster.Create("Eight lances", Enumerable.Repeat(DraftCatalog.Mech("jenner"), 32), TestPilots.Warriors.Take(32), lances: 8);
        for (var i = 0; i < 32; i++) company.Assign(company.Mechs[i].Id, company.Warriors[i].Id);
        var crowd = Deploy(company, company.Mechs.Select(item => item.Id));
        var lanceCentres = crowd.Units.Where(unit => unit.Side == CombatSide.Friendly).GroupBy(unit => unit.Lance)
            .Select(lance => lance.Aggregate(Vector2.Zero, (sum, unit) => sum + unit.Position) / lance.Count()).ToArray();
        check(crowd.Units.Count == 64 && crowd.Units.All(unit => Math.Abs(unit.Position.X) < CombatRules.ArenaHalfSize && Math.Abs(unit.Position.Y) < CombatRules.ArenaHalfSize)
            && lanceCentres.Length == 8 && crowd.Units.Where(unit => unit.Side == CombatSide.Friendly).All(unit => crowd.FriendlyZone!.Depth(unit.Position) <= CombatRules.DropZoneDepth)
            && crowd.Units.Where(unit => unit.Side == CombatSide.Enemy).All(unit => crowd.EnemyZone!.Depth(unit.Position) <= CombatRules.DropZoneDepth),
            "eight lances on each side all drop inside their zones and the arena");

        var worn = Roster(1);
        var source = Deploy(worn, [worn.Mechs[0].Id]); source.Units[0].ApplyDamage(MechLocation.LeftArm, 30); source.End();
        worn.Mechs[0].ApplyBattle(source.MissionReport().Mechs[0].Locations, source.MissionReport().Mechs[0].Equipment);
        var rematch = CombatSimulation.DeployMission(worn, [worn.Mechs[0].Id], offer, 5, 183);
        check(rematch.Units[0].Locations[MechLocation.LeftArm].Armor == worn.Mechs[0].Locations.Single(loc => loc.Location == MechLocation.LeftArm).Armor
            && worn.Mechs[0].Damaged, "the force deploys to a mission as it stands, damage included");
    }

    private static void CheckTargeting(Action<bool, string> check)
    {
        var sim = Battle(2); sim.EnemyAiEnabled = false;
        var f = Friendly(sim); var enemies = sim.Units.Where(item => item.Side == CombatSide.Enemy).ToArray();
        f.Position = Vector2.Zero; enemies[0].Position = new Vector2(240, 0); enemies[1].Position = new Vector2(300, 0); sim.RefreshDetection();
        sim.SetPriority([f.Id], enemies[1].Id);
        check(sim.SelectTarget(f) == enemies[1], "priority wins over nearest target");
        sim.Attack([f.Id], enemies[0].Id);
        check(sim.SelectTarget(f) == enemies[0], "explicit Attack wins over priority");
        sim.Hold([f.Id]); f.PriorityTarget = null; f.CurrentTarget = enemies[1].Id;
        check(sim.SelectTarget(f) == enemies[1], "valid current target retained over nearer equivalent target");
        f.CurrentTarget = null;
        check(sim.SelectTarget(f) == enemies[0], "nearest target selected without higher preference");
        f.Firing = FiringMode.HoldFire;
        check(sim.SelectTarget(f) is null, "Hold fire suppresses opportunity and priority targets");
        sim.Attack([f.Id], enemies[0].Id);
        check(sim.SelectTarget(f) == enemies[0], "explicit Attack permits fire during Hold fire");
        foreach (var weapon in f.Weapons) weapon.Enabled = false;
        check(f.Active && sim.SelectTarget(f) is null, "weapon toggles do not disable mech but suppress shots");
        f.Weapons[0].Enabled = true; f.PreferredDistance = 240;
        f.Facing = Vector2.Right;
        sim.Paused = false; sim.Advance(.05);
        check(f.ShotsFired == 1 && f.Weapons[0].Remaining > 0 && f.Weapons[1].Remaining == 0, "only enabled ready weapons fire and receive cooldown");
        var remaining = f.Weapons[0].Remaining;
        sim.Paused = true; sim.Advance(5);
        check(f.Weapons[0].Remaining == remaining, "cooldowns stop while paused");
        f.Weapons[1].Enabled = true; sim.Paused = false; sim.Advance(.05);
        check(f.ShotsFired == 2 && f.Weapons[0].Remaining < f.Weapons[1].Remaining, "newly enabled weapon fires on its independent clock");
        var walking = CombatSimulation.HitChance(f, enemies[0], f.Weapons[0]);
        f.Moving = true; f.Movement = MovementMode.Run; f.CurrentSpeed = 1;
        var walkingPace = CombatSimulation.HitChance(f, enemies[0], f.Weapons[0]);
        check(walkingPace < walking && f.Gait == Gait.Walking, "moving at walking pace reduces accuracy, whatever the desired speed");
        f.Movement = MovementMode.Walk; f.CurrentSpeed = f.UnheatedWalkingSpeed + 1;
        check(CombatSimulation.HitChance(f, enemies[0], f.Weapons[0]) < walkingPace && f.Gait == Gait.Running,
            "actual speed above walking speed counts as running for aim, even with a walking desired speed");
        f.CurrentSpeed = f.UnheatedRunningSpeed;
        var running = CombatSimulation.HitChance(f, enemies[0], f.Weapons[0]);
        f.CurrentSpeed = -f.UnheatedWalkingSpeed;
        check(CombatSimulation.HitChance(f, enemies[0], f.Weapons[0]) == running && f.Gait == Gait.Reverse, "reversing at a full walk aims as badly as running");
        f.CurrentSpeed = 0; f.Moving = false;
        var facing = enemies[0].Facing; enemies[0].Facing = Vector2.Left;
        var reply = enemies[0].Weapons.First(weapon => !weapon.Spec.Rear);
        var shotAtStill = CombatSimulation.HitChance(enemies[0], f, reply);
        f.SpeedEvasiveness = 1.5; f.JankEvasiveness = .5;
        check(CombatSimulation.HitChance(enemies[0], f, reply) < shotAtStill, "an evasive target is harder to hit than a standing one");
        f.SpeedEvasiveness = f.JankEvasiveness = 0; enemies[0].Facing = facing;
    }
    /// <summary>The rules and worked examples of docs/evasiveness.md.</summary>
    private static void CheckEvasiveness(Action<bool, string> check)
    {
        static bool Near(double a, double b, double tolerance = .01) => Math.Abs(a - b) < tolerance;
        check(Near(CombatRules.ReferenceJank, 208.33), $"the reference jank is 150 km/h for 5 seconds: {CombatRules.ReferenceJank:0.00} m");
        foreach (var (kmh, evs) in new[] { (0d, 0d), (50, 1), (110, 2.2), (150, 3), (200, 3) })
            check(Near(CombatRules.SpeedEvasiveness(kmh), evs, 1e-6), $"an average of {kmh} km/h is +{evs} speed evasiveness");
        foreach (var (share, airborne, evj) in new[] { (0d, false, 0d), (1d / 3, false, 1), (1, false, 3), (2, false, 3), (0, true, 1), (.5, true, 2.5), (1, true, 3) })
            check(Near(CombatRules.JankEvasiveness(share * CombatRules.ReferenceJank, airborne), evj, 1e-6),
                $"jank of {share:0.##} of the reference{(airborne ? ", airborne," : "")} is +{evj} jank evasiveness");
        foreach (var (value, icons) in new[] { (0d, 0), (.49, 0), (.5, 1), (1.4, 1), (2.6, 3), (3, 3) })
            check(CombatRules.EvasivenessIcons(value) == icons, $"{value} evasiveness shows {icons} icons");

        // The worked examples sample a Jenner directly every 0.1 s, moving it by hand as the simulation would.
        var jenner = Friendly(Battle(1, "jenner"));
        var run = 110 / CombatRules.KmhPerMetrePerSecond;
        void Sample(int count, float speed, Vector2 heading)
        {
            for (var i = 0; i < count; i++)
            {
                jenner.Facing = heading; jenner.CurrentSpeed = speed;
                jenner.Position += heading * speed * (float)CombatRules.EvasivenessSampleSeconds;
                jenner.SampleEvasiveness();
            }
        }
        jenner.Position = Vector2.Zero; jenner.ResetEvasiveness();
        Sample(1, 0, Vector2.Right);
        check(jenner.Evasiveness == 0, "a mech's first sample is standing still where it is");
        Sample(60, run, Vector2.Right);
        check(Near(jenner.SpeedEvasiveness, 2.2) && Near(jenner.JankEvasiveness, 0, 1e-3), $"a steady straight run at 110 km/h is +2.2 and no jank: {jenner.SpeedEvasiveness:0.00}, {jenner.JankEvasiveness:0.00}");
        Sample(25, run, Vector2.Up);
        check(Near(jenner.Jank, 108, .1) && Near(jenner.JankEvasiveness, 1.56) && Near(jenner.SpeedEvasiveness, 2.2),
            $"2.5 s after a sharp turn at speed, jank is 108 m (+1.56): {jenner.Jank:0.0} m, +{jenner.JankEvasiveness:0.00}");
        Sample(25, run, Vector2.Up);
        check(jenner.JankEvasiveness == 3, $"5 s after the turn, jank evasiveness peaks at +3: {jenner.JankEvasiveness:0.00}");
        Sample(1, run, Vector2.Up);
        check(Near(jenner.JankEvasiveness, 0, 1e-3), "once the predictions made after the turn come due, jank is gone");
        Sample(60, -run / 2, Vector2.Up);
        check(Near(jenner.SpeedEvasiveness, 1.1) && Near(jenner.JankEvasiveness, 0, 1e-3), "reversing in a straight line counts its speed and has no jank");
        Sample(60, 0, Vector2.Up);
        check(jenner.Evasiveness == 0, "a mech standing still for 5 seconds has no evasiveness");

        jenner.Airborne = true; jenner.JumpFrom = jenner.Position; jenner.JumpTo = jenner.Position + new Vector2(45, 0); jenner.JumpDuration = 2.25f;
        jenner.CurrentSpeed = 0; jenner.SampleEvasiveness();
        check(Near(jenner.JankEvasiveness, 1) && Near(jenner.SpeedEvasiveness, 3 * 72d / 150 / 50, 1e-4),
            $"an airborne mech adds 1 to its jank evasiveness and counts its jump's speed: +{jenner.JankEvasiveness:0.00}, +{jenner.SpeedEvasiveness:0.000}");
        jenner.Airborne = false;

        // In a battle every mech on the field samples every second step, and the hit roll reads it.
        var sim = Battle(1, "jenner"); Arrange(sim, 600);
        foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
        var mover = Friendly(sim); var shooter = Enemy(sim);
        var laser = shooter.Weapons.First(weapon => weapon.Spec.Kind == WeaponKind.MediumLaser);
        var still = sim.ToHit(shooter, mover, laser)!;
        mover.Movement = MovementMode.Run; sim.Move([mover.Id], mover.Position + new Vector2(0, -400));
        // Samples fall on the odd steps: after a second's 20 steps, the 21st samples, the 22nd holds and the 23rd samples again.
        sim.Paused = false; sim.Advance(1);
        sim.Advance(.05); var sampled = mover.Evasiveness;
        sim.Advance(.05); var held = mover.Evasiveness;
        sim.Advance(.05);
        check(sampled > 0 && held == sampled && mover.Evasiveness != held, $"evasiveness is sampled every 0.1 s and holds between samples: {sampled}, {held}, {mover.Evasiveness}");
        sim.Advance(2);
        var moving = sim.ToHit(shooter, mover, laser)!;
        check(still[ToHitSource.Evasiveness] == 0 && moving[ToHitSource.Evasiveness] == mover.Evasiveness && mover.SpeedEvasiveness > .5 && mover.JankEvasiveness > .5,
            $"a mech that ran off is evasive, from its speed and from starting to move: +{mover.SpeedEvasiveness:0.00} speed, +{mover.JankEvasiveness:0.00} jank");
        check(sim.State().Units.Single(unit => unit.Id == mover.Id) is { } state && state.SpeedEvasiveness == mover.SpeedEvasiveness && state.JankEvasiveness == mover.JankEvasiveness,
            "the battle state carries each mech's evasiveness to other players");
    }
    private static void CheckExtendedRanges(Action<bool, string> check)
    {
        var stock = DraftCatalog.Mech("jenner").Weapons.First(weapon => weapon.Name == "Medium Laser");
        check(stock.Minimum == 0 && stock.Maximum == 9, "imported catalog retains the stock longest range");
        var sim = HeatFixture([stock], gunnery: 4); var f = Friendly(sim); var e = Enemy(sim);
        var weapon = f.Weapons[0];
        // Gunnery 4, the base 3 and −1 for standing still, plus up to 2 for a laser's halved range modifier: 6 to 8.
        foreach (var (distance, chance) in new[] { (20f, 26d / 36), (50f, 26d / 36), (145f, 1 - 5.25 * 4.25 / 72), (240f, 1 - 5.5 * 4.5 / 72),
            (335f, 1 - 5.75 * 4.75 / 72), (430f, 21d / 36), (620f, 5.5 * 6.5 / 72), (810f, 15d / 36), (810.3f, 0d) })
        {
            e.Position = Vector2.Right * distance; sim.RefreshDetection();
            check(Math.Abs(CombatSimulation.HitChance(f, e, weapon) - chance) < .000001,
                $"range at {distance} m has the expected exact hit chance");
            check((sim.SelectTarget(f) == e) == (distance <= 810) && sim.CanFire(f, e, weapon) == (distance <= 810),
                "target selection and discharge use the same tripled maximum range");
            check(Math.Abs(CombatSimulation.HitChance(e, f, e.Weapons[0]) - chance) < .000001,
                "both sides use identical range penalties");
        }
        sim = HeatFixture([stock with { Rear = true }], gunnery: 4); f = Friendly(sim); e = Enemy(sim);
        f.Facing = Vector2.Left; e.Position = new(810, 0); sim.RefreshDetection();
        check(sim.SelectRearTarget(f) == e && sim.CanFire(f, e, f.Weapons[0]), "rear mounts acquire and fire at the extended range boundary");
        e.Position = new(810.3f, 0); sim.RefreshDetection();
        check(sim.SelectRearTarget(f) is null && sim.WeaponStatus(f, f.Weapons[0], e) == "Out of range", "rear targeting and readouts reject shots beyond extended range");

        sim = HeatFixture([HeatGun("minimum", 0, 1) with { Minimum = 3, Maximum = 18 }], gunnery: 4);
        f = Friendly(sim); e = Enemy(sim);
        foreach (var (distance, chance) in new[] { (45f, 4.5 * 5.5 / 72), (90f, 15d / 36), (180f, 21d / 36), (270f, 26d / 36) })
        {
            e.Position = Vector2.Right * distance;
            check(Math.Abs(CombatSimulation.HitChance(f, e, f.Weapons[0]) - chance) < .000001,
                $"minimum range costs up to 3, evenly, at {distance} m");
        }
        check(new CombatWeapon(DraftCatalog.Mech("crusader").Weapons.First(weapon => weapon.Kind == WeaponKind.LRM15)).PreferredRange == 630
            && new CombatWeapon(stock with { Minimum = 6 }).PreferredRange == 540, "a weapon's preferred range is a third of its reach, outside its minimum range");
        var jenner = Battle(definition: "jenner");
        check(jenner.Units.All(unit => unit.PreferredDistance == 300), "both sides prefer a third of the medium laser's range, rounded to 300 m");
        var griffin = Battle(definition: "griffin");
        check(griffin.Units.All(unit => unit.PreferredDistance == 600), "mixed long-range loadouts use expanded preferences beyond the old cap, rounded to 600 m");
        check(jenner.Units[0].Position.DistanceTo(jenner.Units[1].Position) >= CombatRules.ArenaHalfSize * 2 - CombatRules.DropZoneDepth * 2,
            "the sides drop at least three fifths of the arena apart");
        jenner.EnemyAiEnabled = false;
        foreach (var unit in jenner.Units) unit.Firing = FiringMode.HoldFire;
        f = Friendly(jenner); e = Enemy(jenner); f.Position = Vector2.Zero; e.Position = new(720, 0);
        f.Facing = Vector2.Right; jenner.RefreshDetection(); jenner.Attack([f.Id], e.Id); jenner.Paused = false; jenner.Advance(30);
        check(Math.Abs(f.Position.DistanceTo(e.Position) - 300) < 15, "Attack settles at the extended stand-off distance rather than the original crowded range");
    }
    private static void CheckDetection(Action<bool, string> check)
    {
        var sim = new CombatSimulation(new[]
        {
            SensorUnit("shooter", "awesome", 6, CombatSide.Friendly, Vector2.Zero),
            SensorUnit("scout", "awesome", 2, CombatSide.Friendly, new Vector2(720, 180)),
            SensorUnit("target", "locust", 6, CombatSide.Enemy, new Vector2(1020, 0))
        }, 41);
        sim.EnemyAiEnabled = false;
        var friends = sim.Units.Where(item => item.Side == CombatSide.Friendly).ToArray(); var enemy = Enemy(sim);
        friends[0].Position = Vector2.Zero; friends[0].Facing = Vector2.Right;
        friends[1].Position = new Vector2(720, 180); enemy.Position = new Vector2(1020, 0);
        sim.RefreshDetection();
        check(friends[0].Position.DistanceTo(enemy.Position) > CombatRules.DetectionRadius(friends[0], enemy)
            && sim.Detected(CombatSide.Friendly, enemy.Id) && sim.SelectTarget(friends[0]) == enemy, "shared detection enables fire outside shooter's own detection radius");
        sim.Attack([friends[0].Id], enemy.Id); sim.Paused = false; sim.Advance(.05);
        check(friends[0].ShotsFired > 0, "shared out-of-radius contact can actually be fired upon");
        var seen = sim.Contacts(CombatSide.Friendly)[enemy.Id].LastKnownPosition;
        enemy.Position = new Vector2(1350, -1350); sim.RefreshDetection();
        check(!sim.Detected(CombatSide.Friendly, enemy.Id) && sim.Contacts(CombatSide.Friendly)[enemy.Id].LastKnownPosition == seen, "lost contact leaves stationary last-known marker");
        enemy.Position = new Vector2(-1350, -1350); sim.Advance(.1);
        check(sim.Contacts(CombatSide.Friendly)[enemy.Id].LastKnownPosition == seen && friends[0].Position.X > 0, "lost-target pursuit follows recorded position without tracking hidden movement");
        friends[0].Position = seen; sim.Advance(.05);
        check(friends[0].Order == CombatOrder.Hold && friends[0].AttackTarget is null, "arrival at unreacquired last-known position ends Attack");
        enemy.Position = new Vector2(360, -60); sim.RefreshDetection(); sim.Attack([friends[0].Id], enemy.Id);
        enemy.Position = new Vector2(-1350, -1350); sim.RefreshDetection(); enemy.Position = new Vector2(360, -60); sim.Advance(.05);
        check(sim.Detected(CombatSide.Friendly, enemy.Id) && friends[0].Order == CombatOrder.Attack, "reacquisition resumes Attack pursuit");
    }
    private static void CheckDamage(Action<bool, string> check)
    {
        var sim = Battle(); var unit = Friendly(sim);
        var rear = unit.Locations.Values.Select(item => item.RearArmor).ToArray();
        var arm = unit.Locations[MechLocation.LeftArm]; var torso = unit.Locations[MechLocation.LeftTorso];
        var torsoArmor = torso.Armor;
        unit.ApplyDamage(MechLocation.LeftArm, arm.Armor + arm.Structure + 3);
        check(arm.Structure == 0 && torso.Armor == torsoArmor - 3, "arm overkill transfers immediately into side torso front armor");
        unit.ApplyDamage(MechLocation.LeftArm, 2);
        check(torso.Armor == torsoArmor - 5, "subsequent destroyed-arm hit transfers inward");
        check(unit.Weapons.Where(item => item.Spec.Location == MechLocation.LeftArm).All(item => !unit.WeaponUsable(item)), "destroyed location loses mounted weapons");
        unit.ApplyDamage(MechLocation.RightTorso, 10000);
        check(!unit.Intact(MechLocation.RightArm) && !unit.Intact(MechLocation.RightTorso), "side torso loss also destroys attached arm");
        check(unit.Locations.Values.Select(item => item.RearArmor).SequenceEqual(rear), "front damage leaves rear armor unchanged");
        sim = Battle(); unit = Friendly(sim); var speed = unit.Speed;
        var leg = unit.Locations[MechLocation.LeftLeg]; var center = unit.Locations[MechLocation.CenterTorso]; var centerArmor = center.Armor;
        var sideArmor = unit.Locations[MechLocation.LeftTorso].Armor;
        unit.ApplyDamage(MechLocation.LeftLeg, leg.Armor + leg.Structure + 2);
        check(center.Armor == centerArmor - 2 && unit.Locations[MechLocation.LeftTorso].Armor == sideArmor, "leg overkill goes directly to center torso front armor");
        check(Math.Abs(unit.WalkingSpeed - speed / 2) < .001 && Math.Abs(unit.Speed - Math.Min(unit.DesiredSpeed, unit.RunningSpeed)) < .001
            && unit.Active, "one lost leg halves walking and running speeds without defeat; the desired speed holds until the run caps it");
        unit.ApplyDamage(MechLocation.RightLeg, unit.Locations[MechLocation.RightLeg].Armor + unit.Locations[MechLocation.RightLeg].Structure);
        check(unit.Status == CombatStatus.Disabled && unit.Speed == 0, "both legs lost disables rather than destroys");
        sim = Battle(definition: "griffin"); unit = Friendly(sim);
        foreach (var location in unit.Weapons.Select(item => item.Spec.Location).Distinct())
            unit.ApplyDamage(location, unit.Locations[location].Armor + unit.Locations[location].Structure);
        check(unit.Unarmed && unit.Status == CombatStatus.Active && !unit.Defeated && !unit.Fighting,
            "loss of all physical weapons leaves the mech unarmed but not disabled");
        sim = Battle(); unit = Friendly(sim); unit.ApplyDamage(MechLocation.Head, 1000);
        check(unit.Status == CombatStatus.Disabled && unit.WarriorKilled && unit.Intact(MechLocation.CenterTorso),
            "head destruction disables the mech and kills its MechWarrior");
        sim = Battle(); unit = Friendly(sim);
        unit.ApplyDamage(MechLocation.LeftTorso, unit.Locations[MechLocation.LeftTorso].Armor + unit.Locations[MechLocation.LeftTorso].Structure);
        unit.ApplyDamage(MechLocation.LeftArm, 3);
        check(unit.Locations[MechLocation.CenterTorso].Armor == unit.Locations[MechLocation.CenterTorso].InitialArmor - 3, "transfer continues through destroyed side torso");
        unit.ApplyDamage(MechLocation.CenterTorso, 10000);
        check(unit.Status == CombatStatus.Destroyed, "center torso loss destroys mech");
        check(!unit.WarriorKilled && unit.Ejected && unit.Injuries == 1 && !unit.Intact(MechLocation.Head),
            "a destroyed center torso ejects the MechWarrior, injured, before overkill reaches the head");

        sim = Battle(); unit = Friendly(sim); center = unit.Locations[MechLocation.CenterTorso];
        var head = unit.Locations[MechLocation.Head];
        unit.ApplyDamage(MechLocation.CenterTorso, center.Armor + center.Structure);
        check(unit.Status == CombatStatus.Destroyed && !unit.WarriorKilled && head.Armor == head.InitialArmor,
            "a center torso destroyed without overkill leaves the MechWarrior alive");
        sim = Battle(); unit = Friendly(sim); center = unit.Locations[MechLocation.CenterTorso]; head = unit.Locations[MechLocation.Head];
        unit.ApplyDamage(MechLocation.CenterTorso, center.Armor + center.Structure + 2);
        check(!unit.WarriorKilled && head.Armor == head.InitialArmor - 2 && head.Structure == head.InitialStructure,
            "center torso overkill carries into the head's armor");
        sim = Battle(); unit = Friendly(sim); head = unit.Locations[MechLocation.Head];
        unit.ApplyDamage(MechLocation.Head, head.Armor + head.Structure);
        check(unit.WarriorKilled && unit.Intact(MechLocation.CenterTorso), "head destruction kills the MechWarrior");
        sim = Battle(); unit = Friendly(sim);
        foreach (var location in new[] { MechLocation.LeftLeg, MechLocation.RightLeg })
            unit.ApplyDamage(location, unit.Locations[location].Armor + unit.Locations[location].Structure);
        check(unit.Status == CombatStatus.Disabled && !unit.WarriorKilled, "a disabled mech's MechWarrior survives");
    }
    private static void CheckNavigation(Action<bool, string> check)
    {
        var sim = Battle(4); sim.EnemyAiEnabled = false;
        var friends = sim.Units.Where(item => item.Side == CombatSide.Friendly).ToArray();
        var ids = friends.Select(item => item.Id).ToArray();
        sim.Move(ids, new Vector2(0, 450)); sim.Paused = false;
        var separated = true;
        var startDepth = friends[0].Position.Y;
        for (var tick = 0; tick < 800; tick++)
        {
            sim.Advance(.1);
            separated &= sim.Units.All(item => CombatRules.Clamp(item.Position).DistanceTo(item.Position) < .03)
                && sim.Units.SelectMany((unit, i) => sim.Units.Skip(i + 1).Select(other => unit.Position.DistanceTo(other.Position))).All(distance => distance >= CombatRules.UnitRadius * 2 - .03);
        }
        check(separated && friends.All(item => item.Position.Y < startDepth - 360), "moving groups stay in arena and avoid overlap while advancing");
        sim = Battle(); Arrange(sim, 120); var f = Friendly(sim); var e = Enemy(sim);
        f.Position = new Vector2(2820, 0); e.Position = new Vector2(2700, 0); f.PreferredDistance = 1890;
        f.Facing = Vector2.Left;
        sim.RefreshDetection(); sim.Attack([f.Id], e.Id); sim.Paused = false; sim.Advance(.2);
        check(f.ShotsFired > 0 && CombatRules.Clamp(f.Position) == f.Position, "unachievable distance does not prevent valid fire or escape arena");
        sim = Battle(); f = Friendly(sim); e = Enemy(sim); sim.Paused = false; var start = e.Position;
        sim.Advance(1);
        check(e.Order == CombatOrder.Move && e.Position.DistanceTo(Vector2.Zero) < start.DistanceTo(Vector2.Zero), "AI advances toward center before contact");
        f.Position = e.Position + new Vector2(300, 0); sim.Advance(.05);
        check(e.Order == CombatOrder.Attack && e.AttackTarget == f.Id && sim.Detected(CombatSide.Enemy, f.Id), "AI attacks detected contacts using same rules");
    }
    private static void CheckOutcomes(Action<bool, string> check)
    {
        foreach (var outcome in new[] { CombatOutcome.Victory, CombatOutcome.Defeat, CombatOutcome.Draw })
        {
            var sim = Battle(); sim.EnemyAiEnabled = false;
            if (outcome != CombatOutcome.Defeat) Enemy(sim).ApplyDamage(MechLocation.CenterTorso, 10000);
            if (outcome != CombatOutcome.Victory) Friendly(sim).ApplyDamage(MechLocation.CenterTorso, 10000);
            sim.Paused = false; sim.Advance(.05);
            check(sim.Outcome == CombatOutcome.Ongoing && sim.WindingDown, $"{outcome} begins the wind-down");
            sim.Advance(CombatRules.WindDownSeconds - .05);
            check(sim.Outcome == CombatOutcome.Ongoing && !sim.Paused, $"{outcome} wind-down continues the simulation");
            sim.Advance(.05);
            check(sim.Outcome == outcome && sim.Paused, $"{outcome} stops combat after the wind-down");
        }
        // Every location is one structure point: any successful shot is lethal. Both have a single ready gun.
        var source = Battle();
        var lethal = source.Units.Select((unit, i) => new CombatUnit(unit.Id, unit.Spec, unit.Warrior with { Gunnery = -10 }, unit.Side,
            unit.Locations.Values.Select(loc => new LocationCondition(loc.Location, 0, loc.RearArmor, 1)),
            unit.Equipment.Select(item => new EquipmentCondition(item.Key, item.Value)), unit.Ammo, new Vector2(i * 60, 0))).ToArray();
        foreach (var unit in lethal)
        {
            unit.Facing = unit.Side == CombatSide.Friendly ? Vector2.Right : Vector2.Left;
            foreach (var weapon in unit.Weapons) weapon.Enabled = false;
            unit.Weapons[0].Enabled = true;
        }
        // Damage packet 10 transfers through any nonfatal part into the one-point center torso. The PPC bolts land after their flight.
        var simultaneous = new CombatSimulation(lethal, 5) { EnemyAiEnabled = false, Paused = false };
        simultaneous.Advance(CombatRules.StepSeconds + CombatRules.PpcMaximumRangeSeconds + CombatRules.WindDownSeconds);
        check(simultaneous.Outcome == CombatOutcome.Draw && lethal.All(item => item.ShotsFired == 1), "same-instant lethal return shots resolve before outcome");
        check(lethal.All(item => item.Kills == 1) && simultaneous.MissionReport().Mechs.All(item => item.Kills == 1),
            "the hit that defeats an enemy credits its shooter with the kill, and the mission report carries it");
        var shooter = lethal.First(unit => unit.Side == CombatSide.Friendly); var victim = lethal.First(unit => unit.Side == CombatSide.Enemy);
        var record = simultaneous.MissionReport().Mechs.First(item => item.MechId == shooter.Id);
        check(record.KillLog is [{ Manner: KillManner.Destroyed } kill] && kill.Enemy == victim.Spec.DisplayName && kill.Weapon == shooter.Weapons[0].Spec.Name
            && record is { Ejected: true, AutoEjected: true, MechDestroyed: true, Death: null, WarriorKilled: false },
            "the report names each kill's enemy and weapon, and a pilot thrown clear as the center torso was destroyed");
        // Only the friendly's head can fall; the enemy fires until it does.
        var duel = Battle().Units.Select((unit, i) => new CombatUnit(unit.Id, unit.Spec, unit.Warrior with { Gunnery = -10 }, unit.Side,
            unit.Locations.Values.Select(loc => new LocationCondition(loc.Location, 0, 0, unit.Side == CombatSide.Friendly && loc.Location == MechLocation.Head ? 1 : 100000)),
            unit.Equipment.Select(item => new EquipmentCondition(item.Key, item.Value)), unit.Ammo, new Vector2(i * 60, 0))).ToArray();
        foreach (var unit in duel)
        {
            unit.Facing = unit.Side == CombatSide.Friendly ? Vector2.Right : Vector2.Left;
            foreach (var weapon in unit.Weapons) weapon.Enabled = unit.Side == CombatSide.Enemy && weapon == unit.Weapons[0];
        }
        var headshot = new CombatSimulation(duel, 7) { EnemyAiEnabled = false, Paused = false };
        var fallen = duel.First(unit => unit.Side == CombatSide.Friendly); var killer = duel.First(unit => unit.Side == CombatSide.Enemy);
        headshot.Attack([killer.Id], fallen.Id);
        for (var second = 0; second < 2000 && !fallen.WarriorKilled; second++) headshot.Advance(1);
        headshot.End();
        var death = headshot.MissionReport().Mechs.First(item => item.MechId == fallen.Id);
        check(death is { WarriorKilled: true, Death: { Manner: KillManner.Head } cause } && cause.Enemy == killer.Spec.DisplayName && cause.Weapon == killer.Weapons[0].Spec.Name
            && killer.KillLog is [{ Manner: KillManner.Head }],
            "a MechWarrior killed in battle is reported with the enemy and weapon that killed them, and the shooter with the kill");
        var ended = Battle(); ended.End(); ended.Advance(2);
        check(ended.Outcome == CombatOutcome.Ended && ended.Elapsed == 0, "End Simulation works before any combat and freezes state");
    }
    private static void RunEngagements(Action<bool, string> check)
    {
        foreach (var definition in new[] { "jenner", "griffin", "awesome" })
        {
            var sim = Battle(definition: definition, seed: 183); sim.EnemyAiEnabled = true; sim.Paused = false;
            sim.Move([Friendly(sim).Id], Vector2.Zero);
            for (var second = 0; second < 1200 && sim.Outcome == CombatOutcome.Ongoing; second++)
            {
                var friendly = Friendly(sim); var enemy = Enemy(sim);
                if (sim.Detected(CombatSide.Friendly, enemy.Id)) sim.Attack([friendly.Id], enemy.Id);
                sim.Advance(1);
            }
            check(sim.Outcome is CombatOutcome.Victory or CombatOutcome.Defeat or CombatOutcome.Draw, $"{definition} full engagement reaches a result");
            Console.WriteLine($"Combat tuning: {definition} {sim.Elapsed:0}s, {sim.Outcome}");
        }
        var roster = ForceRoster.Create("Mixed lance", new[] { "firestarter", "griffin", "catapult", "awesome" }.Select(DraftCatalog.Mech), TestPilots.Warriors.Take(4));
        for (var i = 0; i < 4; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var lance = Deploy(roster, roster.Mechs.Select(item => item.Id), 183); lance.Paused = false;
        lance.Move(lance.Units.Where(item => item.Side == CombatSide.Friendly).Select(item => item.Id), Vector2.Zero);
        for (var second = 0; second < 1200 && lance.Outcome == CombatOutcome.Ongoing; second++)
        {
            foreach (var unit in lance.Units.Where(item => item.Side == CombatSide.Friendly && item.Active))
            {
                var target = lance.Units.Where(item => item.Side == CombatSide.Enemy && item.Active && lance.Detected(unit.Side, item.Id))
                    .OrderBy(item => item.Position.DistanceSquaredTo(unit.Position)).FirstOrDefault();
                if (target is not null) lance.Attack([unit.Id], target.Id);
            }
            lance.Advance(1);
        }
        check(lance.Outcome != CombatOutcome.Ongoing, "mixed four-on-four engagement reaches a result");
        Console.WriteLine($"Combat tuning: mixed lance {lance.Elapsed:0}s, {lance.Outcome}");
    }
}
