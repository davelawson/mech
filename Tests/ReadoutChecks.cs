using Godot;

namespace Mech.Tests;

internal static partial class CombatChecks
{
    /// <summary>The readouts behind the HUD: condition shares, order and target text, shot previews and alerts.</summary>
    private static void CheckReadouts(Action<bool, string> check)
    {
        var sim = Battle(2, "griffin"); Arrange(sim, 300);
        var f = Friendly(sim); var e = Enemy(sim); var mate = sim.Units.Last(unit => unit.Side == CombatSide.Friendly);
        mate.Position = new(0, 120); sim.RefreshDetection();
        check(f.ArmorFraction == 1 && f.StructureFraction == 1 && f.ConditionFraction == 1 && f.VitalFraction == 1, "an untouched mech is whole");

        check(sim.OrderText(f) == "Hold position" && sim.TargetText(f) == "No target", $"an idle mech holds: {sim.OrderText(f)}, {sim.TargetText(f)}");
        sim.Move([f.Id], new Vector2(0, 500)); sim.QueueFollow([f.Id], mate.Id);
        check(sim.OrderText(f).StartsWith("Move · ") && sim.OrderText(f).EndsWith(" m · +1 queued"), $"a move gives the distance and what waits: {sim.OrderText(f)}");
        sim.Follow([f.Id], mate.Id); check(sim.OrderText(f) == $"Follow {mate.Warrior.Callsign}", sim.OrderText(f));
        sim.Hold([f.Id]); sim.SetPriority([f.Id], e.Id); f.MaintainRange = true;
        check(sim.OrderText(f) == $"Keep {f.PreferredDistance:0} m" && sim.TargetText(f) == $"Priority: {e.Spec.Chassis}", $"maintaining range reads as an order: {sim.OrderText(f)}");
        sim.SetPriority([f.Id], null); f.Firing = FiringMode.HoldFire;
        check(sim.TargetText(f) == "Hold fire", "a mech holding fire says so"); f.Firing = FiringMode.FireAtWill;

        var shot = sim.PreviewShot(f, e);
        var best = f.Weapons.Select(weapon => sim.ToHit(f, e, weapon)?.Chance ?? 0).Max();
        check(shot.Best is not null && shot.Chance == best && shot.Distance == 300 && shot.Bearing == f.Weapons.Count(weapon => sim.ToHit(f, e, weapon) is { Chance: > 0 })
            && shot.Text.StartsWith($"{shot.Best.Spec.Name} {CombatRules.ChanceText(best)} · {shot.Bearing} of {f.Weapons.Count}"), $"the preview gives the best weapon's chance: {shot.Text}");
        var only = shot.Best!; only.Enabled = false;
        check(sim.PreviewShot(f, e).Best != only, "a weapon switched off is left out"); only.Enabled = true;
        e.Position = new(4000, 0); sim.RefreshDetection();
        check(sim.PreviewShot(f, e) is { Best: null, Text: "Out of range" }, "an enemy out of reach says so");
        e.Position = new(0, -300); f.Facing = Vector2.Down; sim.RefreshDetection();
        check(sim.PreviewShot(f, e) is { Best: null, Text: "Outside firing arc" or "Turning to target" } behind, $"an enemy behind says so: {sim.PreviewShot(f, e).Text}");
        f.Facing = Vector2.Up; f.Prone = true; check(sim.PreviewShot(f, e).Text == "Prone", "a mech on the ground says so"); f.Prone = false;
        foreach (var weapon in f.Weapons) weapon.Enabled = false;
        check(sim.PreviewShot(f, e).Text == "No working weapons", "so does one with nothing switched on");
        foreach (var weapon in f.Weapons) weapon.Enabled = true;
        CheckAlerts(check);
    }

    private static void CheckAlerts(Action<bool, string> check)
    {
        var sim = Battle(2, "griffin"); Arrange(sim, 300);
        var f = Friendly(sim); var mate = sim.Units.Last(unit => unit.Side == CombatSide.Friendly); var e = Enemy(sim);
        var other = sim.Units.Last(unit => unit.Side == CombatSide.Enemy);
        mate.Position = new(0, 200); other.Position = new(2800, 2800); e.Position = new(-2800, -2800); sim.RefreshDetection();
        var watch = new CombatAlertWatch(sim, Campaign.LeaderSlot);
        static void Sever(CombatUnit unit, MechLocation part) => unit.ApplyDamage(part, unit.Locations[part].Armor + unit.Locations[part].Structure);
        string Kinds() => string.Join(",", watch.Poll().Select(alert => $"{alert.Kind}:{alert.UnitId}"));
        check(Kinds() == "", "nothing has happened yet");
        e.ApplyDamage(MechLocation.CenterTorso, 10000);
        check(Kinds() == "", "an enemy nobody sees raises no alert, even as it dies");
        other.Position = new(300, 0); sim.RefreshDetection();
        var spotted = watch.Poll();
        check(spotted is [{ Kind: AlertKind.Contact } call] && call.UnitId == other.Id, "a new contact is reported once"); check(Kinds() == "", "and only once");
        check(sim.Contacts(CombatSide.Friendly)[other.Id].SpottedBy == f.Id
            && spotted[0].Voice == PilotVoices.Find(f.Warrior.Voice)!.Clip("medium-mech-spotted", PilotVoices.Calm),
            $"the closer of the two mechs that see a new contact calls it in, in their voice, by its weight class ({spotted[0].Voice})");
        other.Position = new(2800, 2800); sim.RefreshDetection(); watch.Poll(); other.Position = new(300, 0); sim.RefreshDetection();
        check(Kinds() == "", "a contact found again is not new");
        Sever(f, MechLocation.LeftArm); check(Kinds() == $"Crippled:{f.Id}", "the first location lost cripples a mech, its weapons with it");
        Sever(f, MechLocation.RightArm); check(Kinds() == $"LocationLost:{f.Id}", "the next is another loss");
        f.Stress = StressLevel.Stressed; check(Kinds() == $"Stressed:{f.Id}", "stress is reported as it rises");
        f.Stress = StressLevel.Panicked; check(Kinds() == $"Panicked:{f.Id}", "and panic"); f.Stress = StressLevel.Calm; check(Kinds() == "", "but not as it falls");
        f.AddHeat(CombatRules.HotHeat + 1); check(Kinds() == $"Overheating:{f.Id}", "overheating is reported");
        check(Kinds() == "", "once, however long it lasts");
        f.Prone = true; check(Kinds() == $"Knockdown:{f.Id}", "so is a knockdown"); f.Prone = false; watch.Poll();
        var ammo = mate.Weapons.First(weapon => weapon.Spec.AmmoKind is not null).Spec.AmmoKind!.Value;
        while (mate.ConsumeAmmo(ammo)) { }
        check(Kinds() == $"AmmoOut:{mate.Id}", "running dry is reported");
        mate.ApplyDamage(MechLocation.CenterTorso, 10000);
        check(watch.Poll() is [{ Kind: AlertKind.MechLost, Level: AlertLevel.Critical } gone] && gone.Text.EndsWith("is destroyed"), "a lost mech is reported once, without what it lost on the way down");
        other.ApplyDamage(MechLocation.CenterTorso, 10000);
        check(watch.Poll() is [{ Kind: AlertKind.EnemyDown, Level: AlertLevel.Good } down] && down.Text == $"{other.Spec.Chassis} destroyed", "a kill in sight is good news");

        // Another player's mechs are only reported lost.
        var roster = ForceRoster.Create("Two lances", Enumerable.Repeat(DraftCatalog.Mech("griffin"), 5), TestPilots.Warriors.Take(5), lances: 2);
        for (var i = 0; i < 5; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var coop = Deploy(roster, roster.Mechs.Select(item => item.Id)); var ally = coop.Units.First(unit => unit.Lance == 1);
        watch = new CombatAlertWatch(coop, Campaign.LeaderSlot);
        Sever(ally, MechLocation.LeftArm); ally.AddHeat(CombatRules.HotHeat + 1);
        check(Kinds() == "", "another player's damage and heat raise no alerts");
        ally.ApplyDamage(MechLocation.CenterTorso, 10000);
        check(watch.Poll() is [{ Kind: AlertKind.MechLost, Level: AlertLevel.Warning }], "but losing their mech does");
        CheckContactCalls(check, roster);
        check(new CombatOptions { PauseOnCrippled = true } is var options && options.Pauses(AlertKind.Crippled) && options.Pauses(AlertKind.MechLost)
            && !options.Pauses(AlertKind.Contact) && !options.Pauses(AlertKind.Overheating) && !new CombatOptions().Pauses(AlertKind.Panicked), "auto-pause answers only to the options switched on");
    }

    /// <summary>Contact calls in co-op: the closest of the mechs that first see an enemy calls it in, heard only by its own player.</summary>
    private static void CheckContactCalls(Action<bool, string> check, ForceRoster roster)
    {
        var sim = Deploy(roster, roster.Mechs.Select(item => item.Id)); sim.EnemyAiEnabled = false;
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray(); var foes = sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
        var mine = friends.First(unit => unit.Lance == Campaign.LeaderSlot); var theirs = friends.First(unit => unit.Lance == 1);
        // The two spotters in the middle; everyone else far apart, out of sight of each other.
        for (var i = 0; i < friends.Length; i++) friends[i].Position = new(-2800, -2800 + 40 * i);
        for (var i = 0; i < foes.Length; i++) foes[i].Position = new(2800, 2800 + 40 * i);
        mine.Position = Vector2.Zero; theirs.Position = new(0, 150); sim.RefreshDetection();
        var (leader, player) = (new CombatAlertWatch(sim, Campaign.LeaderSlot), new CombatAlertWatch(sim, 1));
        check(leader.Poll().Count == 0 && player.Poll().Count == 0 && sim.Contacts(CombatSide.Friendly).Count == 0, "no one is in sight to begin with");
        string Clip(CombatUnit spotter, CombatUnit foe, string level) => PilotVoices.Find(spotter.Warrior.Voice)!.Clip(PilotVoices.Spotted(foe.Spec.WeightClass), level);

        foes[0].Position = new(0, 250); sim.RefreshDetection();
        var (heard, called) = (leader.Poll(), player.Poll());
        check(sim.Contacts(CombatSide.Friendly)[foes[0].Id].SpottedBy == theirs.Id, "of two mechs that see an enemy at once, the closer spots it");
        check(heard is [{ Kind: AlertKind.Contact, Voice: null }] && called is [{ Kind: AlertKind.Contact } call] && call.Voice == Clip(theirs, foes[0], PilotVoices.Calm),
            "a contact another player's mech spots is called on their side, and is only a line in the feed on this one");

        mine.Stress = StressLevel.Stressed; leader.Poll(); player.Poll();
        foes[1].Position = new(0, -250); sim.RefreshDetection();
        (heard, called) = (leader.Poll(), player.Poll());
        check(heard is [{ Kind: AlertKind.Contact } stressed] && stressed.Voice == Clip(mine, foes[1], PilotVoices.Stressed) && called is [{ Voice: null }],
            "a stressed MechWarrior calls a contact in stressed");

        foes[1].Position = new(2800, 2800); sim.RefreshDetection(); leader.Poll(); player.Poll();
        foes[1].Position = new(0, -100); sim.RefreshDetection();
        check(leader.Poll().Count == 0 && player.Poll().Count == 0 && sim.Contacts(CombatSide.Friendly)[foes[1].Id].SpottedBy == mine.Id,
            "an enemy that hides and is seen again is not called in again");

        var replica = Deploy(roster, roster.Mechs.Select(item => item.Id)); replica.BecomeReplica(); replica.Apply(sim.State());
        check(replica.Contacts(CombatSide.Friendly)[foes[0].Id].SpottedBy == theirs.Id, "a replica knows who spotted each contact");
    }
}
