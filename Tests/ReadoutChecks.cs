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
        check(watch.Poll() is [{ Kind: AlertKind.MechLost, Level: AlertLevel.Critical } gone, { Kind: AlertKind.Radio }] && gone.Text.EndsWith("is destroyed"),
            "a lost mech is reported once, without what it lost on the way down");
        other.ApplyDamage(MechLocation.CenterTorso, 10000);
        check(watch.Poll() is [{ Kind: AlertKind.EnemyDown, Level: AlertLevel.Good } down] && down.Text == $"{other.Spec.Chassis} destroyed"
            && down.Voice == PilotVoices.Clip(f, "target-destroyed"), "a kill in sight is good news, called by the nearest mech when none of the company hit it");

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
        CheckPilotReports(check);
        CheckTargetReports(check);
        check(new CombatOptions { PauseOnCrippled = true } is var options && options.Pauses(AlertKind.Crippled) && options.Pauses(AlertKind.MechLost)
            && !options.Pauses(AlertKind.Contact) && !options.Pauses(AlertKind.Overheating) && !new CombatOptions().Pauses(AlertKind.Panicked), "auto-pause answers only to the options switched on");
    }

    /// <summary>What MechWarriors report over the radio about their own mechs, watched on a replica so critical hits arrive in the shot history as
    /// they do in play: the gravest report each look, riding on its alert or alone.</summary>
    private static void CheckPilotReports(Action<bool, string> check)
    {
        var sim = Battle(2, "griffin"); Arrange(sim, 300);
        var replica = Battle(2, "griffin"); replica.BecomeReplica();
        var f = Friendly(sim); var mate = sim.Units.Last(unit => unit.Side == CombatSide.Friendly); var e = Enemy(sim);
        var shots = new List<CombatLogEntry>();
        void Sync() { var state = sim.State(); replica.Apply(state with { History = [.. state.History, .. shots] }); }
        Sync();
        var watch = new CombatAlertWatch(replica, Campaign.LeaderSlot);
        var log = new CombatLogUnit(CombatSide.Enemy, 1, e.Spec.Chassis, e.Warrior.Callsign, ContactLevel.Detailed, 0);
        void Strike(CombatUnit target, params CombatCritical[] criticals) => shots.Add(new(sim.Elapsed,
            new CombatShot(e.Id, target.Id, Vector2.Zero, Vector2.Zero, "Test", true, MechLocation.LeftTorso, 0) { Criticals = criticals }, log, log));
        var systems = new CombatCritical(MechLocation.LeftTorso, "heat-sink", "Heat sink damaged");
        var blast = new CombatCritical(MechLocation.LeftTorso, "ammo", "Ammunition explodes", Explosion: 20);
        static void Sever(CombatUnit unit, MechLocation part) => unit.ApplyDamage(part, unit.Locations[part].Armor + unit.Locations[part].Structure);
        string Clip(CombatUnit unit, string line, string level = PilotVoices.Calm) => PilotVoices.Find(unit.Warrior.Voice)!.Clip(line, level);
        IReadOnlyList<CombatAlert> Look() { Sync(); return watch.Poll(); }

        Strike(f, systems);
        check(Look() is [{ Kind: AlertKind.Radio, Chatter: true, Text: "Systems damaged!" } crit] && crit.UnitId == f.Id && crit.Voice == Clip(f, "suffered-crit"),
            "a critical hit on a system is minor radio chatter, with no line of its own");
        Strike(f, systems, blast);
        check(Look() is [{ Kind: AlertKind.Radio, Chatter: false } boom] && boom.Voice == Clip(f, "suffered-ammo-explosion"),
            "an ammunition explosion outranks the systems hit with it, and is no chatter");
        Strike(f, blast); Sever(f, MechLocation.LeftArm);
        check(Look() is [{ Kind: AlertKind.Radio } exploded, { Kind: AlertKind.Crippled, Voice: null }] && exploded.Voice == Clip(f, "suffered-ammo-explosion"),
            "one report a look: the explosion is called, and the location it cost is only a line");
        Sever(f, MechLocation.RightArm);
        check(Look() is [{ Kind: AlertKind.LocationLost } arm] && arm.Voice == Clip(f, "suffered-component-loss") && !arm.Chatter, "a location lost is reported on its alert");
        f.AddHeat(CombatRules.ShutdownHeat + 1);
        check(Look().Single(alert => alert.Kind == AlertKind.Shutdown).Voice == Clip(f, "shutdown"), "so is shutting down");
        f.Stress = StressLevel.Panicked; Strike(f, systems);
        check(Look() is [{ Kind: AlertKind.Panicked } panic] && panic.Voice == Clip(f, "panic", PilotVoices.Stressed),
            "panic outranks a systems hit, and a panicking MechWarrior sounds it");
        var ammo = mate.Weapons.First(weapon => weapon.Spec.AmmoKind is not null).Spec.AmmoKind!.Value;
        while (mate.ConsumeAmmo(ammo)) { }
        check(Look() is [{ Kind: AlertKind.AmmoOut, Chatter: true } dry] && dry.Voice == Clip(mate, "ammo-exhausted"), "running dry is minor chatter");
        sim.Execute(new EjectCommand([mate.Id]), Campaign.LeaderSlot);
        check(Look() is [{ Kind: AlertKind.MechLost } ejected, { Kind: AlertKind.Radio, Text: "Lancemate down!" } mourned] && ejected.Voice == Clip(mate, "suffered-ejection")
            && mourned.Voice == Clip(f, "friendly-mech-destroyed", PilotVoices.Stressed) && mourned.UnitId == f.Id,
            "an ejecting MechWarrior punches out, and the nearest of their lance calls them down");
        Strike(f, systems); f.ApplyDamage(MechLocation.Head, 10000);
        check(Look() is [{ Kind: AlertKind.MechLost } dead] && dead.Voice == Clip(f, "suffered-death", PilotVoices.Stressed) && replica.Unit(f.Id).WarriorKilled,
            "a MechWarrior killed screams, and nothing they took on the way down is reported");
        Strike(f, systems);
        check(Look().Count == 0, "a mech out of the fight reports nothing more");
    }

    /// <summary>A battle and its replica, kept in step with made-up shots added to the history and surrender offers, and an alert watch on the
    /// replica, as a co-op player's alerts see it.</summary>
    private sealed class WatchedBattle
    {
        public CombatSimulation Sim { get; }
        private readonly CombatSimulation _replica;
        private readonly CombatAlertWatch _watch;
        private readonly List<CombatLogEntry> _shots = [];
        public List<string> Offers { get; } = [];
        public WatchedBattle(int count)
        {
            Sim = Battle(count, "griffin"); Sim.EnemyAiEnabled = false; Sim.NerveChecksEnabled = false;
            var friends = Sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray(); var foes = Sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
            for (var i = 0; i < friends.Length; i++) friends[i].Position = new(0, 60 * i);
            for (var i = 0; i < foes.Length; i++) foes[i].Position = new(300, 60 * i);
            Sim.RefreshDetection();
            _replica = Battle(count, "griffin"); _replica.BecomeReplica(); Sync();
            _watch = new CombatAlertWatch(_replica, Campaign.LeaderSlot);
        }
        private void Sync()
        {
            var state = Sim.State();
            _replica.Apply(state with { History = [.. state.History, .. _shots], SurrenderOffers = [.. state.SurrenderOffers ?? [], .. Offers] });
        }
        public void Hit(CombatUnit from, CombatUnit target, params CombatCritical[] criticals)
        {
            var log = new CombatLogUnit(from.Side, 1, from.Spec.Chassis, from.Warrior.Callsign, ContactLevel.Detailed, 0);
            _shots.Add(new(Sim.Elapsed, new CombatShot(from.Id, target.Id, from.Position, target.Position, "Test", true, MechLocation.LeftTorso, 5)
                { Criticals = criticals }, log, log));
        }
        public IReadOnlyList<CombatAlert> Look() { Sync(); return _watch.Poll(); }
    }

    /// <summary>What MechWarriors report about the enemies they fight: the last of the company to hit an enemy reports what becomes of it, and
    /// the nearest reports it fleeing, gone or surrendering.</summary>
    private static void CheckTargetReports(Action<bool, string> check)
    {
        var battle = new WatchedBattle(3); var sim = battle.Sim;
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray(); var foes = sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
        static void Sever(CombatUnit unit, MechLocation part) => unit.ApplyDamage(part, unit.Locations[part].Armor + unit.Locations[part].Structure);
        static string Clip(CombatUnit unit, string line) => PilotVoices.Clip(unit, line)!;
        check(battle.Look().Count == 0, "nothing has happened yet");
        battle.Hit(friends[0], foes[0]); Sever(foes[0], MechLocation.LeftArm);
        check(battle.Look() is [{ Kind: AlertKind.Radio, Chatter: true, Text: "Component destroyed!" } part] && part.Voice == Clip(friends[0], "target-component-destroyed"),
            "a location destroyed on an enemy is minor chatter from the MechWarrior who hit it");
        battle.Hit(friends[1], foes[0], new CombatCritical(MechLocation.LeftTorso, "ammo", "Ammunition explodes", Explosion: 20)); Sever(foes[0], MechLocation.RightArm);
        check(battle.Look() is [{ Kind: AlertKind.Radio, Chatter: false, Text: "Their ammo is cooking off!" } boom] && boom.Voice == Clip(friends[1], "enemy-ammo-explosion"),
            "an ammunition explosion set off by a company shot outranks the location it cost, in the shooter's voice");
        foes[0].ApplyDamage(MechLocation.CenterTorso, 10000);
        check(battle.Look() is [{ Kind: AlertKind.EnemyDown } down] && foes[0].Ejected && down.Voice == Clip(friends[1], "target-destroyed"),
            "the last MechWarrior to hit an enemy calls it down when it is destroyed, though its pilot ejected");
        battle.Hit(friends[0], foes[1]); foes[1].Eject();
        check(battle.Look() is [{ Kind: AlertKind.EnemyDown } ejecting] && ejecting.Voice == Clip(friends[0], "target-ejected"), "an enemy ejecting from a standing mech");
        battle.Hit(friends[2], foes[2]); foes[2].ApplyDamage(MechLocation.Head, 10000);
        check(battle.Look() is [{ Kind: AlertKind.EnemyDown } killed] && foes[2].WarriorKilled && killed.Voice == Clip(friends[2], "target-pilot-killed"),
            "and an enemy MechWarrior killed");

        var chase = new WatchedBattle(2); sim = chase.Sim;
        friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray(); foes = sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
        chase.Look();
        chase.Offers.Add(foes[0].Id);
        check(chase.Look() is [{ Kind: AlertKind.Surrender } offer] && offer.Voice == Clip(friends[0], "enemy-surrender"), "the nearest MechWarrior asks about prisoners");
        foes[1].Fleeing = true;
        check(chase.Look() is [{ Kind: AlertKind.Fleeing } fleeing] && fleeing.Voice == Clip(friends[1], "enemy-fleeing"), "the nearest MechWarrior sees an enemy run");
        foes[1].Fled = true;
        check(chase.Look() is [{ Kind: AlertKind.Fleeing } fled] && fled.Voice == Clip(friends[1], "enemy-fled"), "and get away");
    }

    /// <summary>Contact calls in co-op: the closest of the mechs that first see an enemy calls it in, heard only by its own player.</summary>
    private static void CheckContactCalls(Action<bool, string> check, ForceRoster roster)
    {
        var sim = Deploy(roster, roster.Mechs.Select(item => item.Id)); sim.EnemyAiEnabled = false; sim.NerveChecksEnabled = false;
        foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray(); var foes = sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
        var mine = friends.First(unit => unit.Lance == Campaign.LeaderSlot); var theirs = friends.First(unit => unit.Lance == 1);
        // Lets the spotters' detection delays pass.
        void Settle(CombatUnit foe)
        {
            sim.Paused = false; sim.Advance(new[] { mine, theirs }.Max(unit => CombatRules.DetectionDelay(unit, foe)) + .2); sim.Paused = true;
        }
        // The two spotters in the middle; everyone else far apart, out of sight of each other.
        for (var i = 0; i < friends.Length; i++) friends[i].Position = new(-2800, -2800 + 40 * i);
        for (var i = 0; i < foes.Length; i++) foes[i].Position = new(2800, 2800 + 40 * i);
        mine.Position = Vector2.Zero; theirs.Position = new(0, 150); sim.RefreshDetection();
        // The leader's pilot has the sharper Sensors; stressed, both need the same moment to see the enemy.
        mine.Stress = StressLevel.Stressed;
        check(CombatRules.DetectionDelay(mine, foes[0]) == CombatRules.DetectionDelay(theirs, foes[0]), "both spotters take as long to see the first enemy");
        var (leader, player) = (new CombatAlertWatch(sim, Campaign.LeaderSlot), new CombatAlertWatch(sim, 1));
        check(leader.Poll().Count == 0 && player.Poll().Count == 0 && sim.Contacts(CombatSide.Friendly).Count == 0, "no one is in sight to begin with");
        string Clip(CombatUnit spotter, CombatUnit foe, string level) => PilotVoices.Find(spotter.Warrior.Voice)!.Clip(PilotVoices.Spotted(foe.Spec.WeightClass), level);

        foes[0].Position = new(0, 250); Settle(foes[0]);
        var (heard, called) = (leader.Poll(), player.Poll());
        check(sim.Contacts(CombatSide.Friendly)[foes[0].Id].SpottedBy == theirs.Id, "of two mechs that see an enemy at once, the closer spots it");
        check(heard is [{ Kind: AlertKind.Contact, Voice: null }] && called is [{ Kind: AlertKind.Contact } call] && call.Voice == Clip(theirs, foes[0], PilotVoices.Calm),
            "a contact another player's mech spots is called on their side, and is only a line in the feed on this one");

        mine.Stress = StressLevel.Stressed; leader.Poll(); player.Poll();
        // The other spotter is out of sight meanwhile.
        theirs.Position = new(-2800, 2800); foes[1].Position = new(0, -250); Settle(foes[1]);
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
