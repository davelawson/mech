using Godot;

namespace Mech;

public enum AlertLevel { Info, Good, Warning, Critical }
public enum AlertKind { Contact, Crippled, LocationLost, CenterTorso, WeaponLost, AmmoOut, Overheating, Shutdown, Knockdown, Stressed, Panicked,
    MechLost, EnemyDown, Surrender, Fleeing, Objective, Radio }

/// <summary>Something that just happened and deserves the player's eye: a line of the alert feed. The mech it concerns, if any, is where
/// clicking the line carries the camera. Voice is the clip one of the player's MechWarriors says it in, if any; a Chatter clip is minor, played
/// only on a quiet radio. A Radio alert is only a call, with no line in the feed: its text is what the MechWarrior says.</summary>
public sealed record CombatAlert(double Time, AlertKind Kind, AlertLevel Level, string Text, string? UnitId = null, string? Voice = null, bool Chatter = false);

/// <summary>Watches a battle for one player, comparing each look with the last, so it works the same on the leader's battle and a replica.
/// It reports only what that player's side can see: an undetected enemy never raises an alert. Engine-free.</summary>
public sealed class CombatAlertWatch
{
    private delegate void Report(AlertKind kind, AlertLevel level, string text, CombatUnit? unit = null, string? voice = null, bool chatter = false);
    /// <summary>A report one of the player's MechWarriors makes over the radio: the line, the alert it rides on (Radio for none), and whether it
    /// is minor chatter.</summary>
    private sealed record Call(string Line, AlertKind Kind, string Words, bool Chatter = false);
    /// <summary>Critical hits a mech took since the last look: on systems, and ammunition explosions.</summary>
    private readonly record struct Hits(bool Systems, bool Explosion);
    private sealed record Watched(bool Defeated, bool Shutdown, bool Prone, bool Hot, StressLevel Stress, bool CenterTorso, HashSet<MechLocation> Lost,
        HashSet<string> Weapons, HashSet<AmmoKind> Dry, bool Surrendering, bool Fleeing, bool Detected);

    /// <summary>A mech counts as having cooled down once this far under the overheating mark, so hovering at it raises one alert.</summary>
    private const double HeatMargin = 5;
    private readonly CombatSimulation _simulation;
    private readonly int _slot;
    private readonly Dictionary<string, Watched> _seen = [];
    private readonly HashSet<string> _known = [];
    private int _events, _shots, _visited;
    /// <summary>Each enemy's last hit from a company mech: the MechWarrior who reports what becomes of it.</summary>
    private readonly Dictionary<string, string> _lastHit = [];
    private (double Control, CombatSide Owner, bool Contested)[] _zones;

    /// <param name="slot">The player whose mechs are watched closely; other lances' are only reported lost.</param>
    public CombatAlertWatch(CombatSimulation simulation, int slot)
    {
        _simulation = simulation; _slot = slot;
        foreach (var unit in simulation.Units) _seen[unit.Id] = Look(unit, null);
        _known.UnionWith(simulation.Contacts(CombatSide.Friendly).Keys);
        _events = simulation.ObjectiveEvents.Count; _shots = simulation.History.Count; _visited = simulation.Patrol?.Visited ?? 0;
        _zones = Zones();
    }

    private (double Control, CombatSide Owner, bool Contested)[] Zones() =>
        _simulation.ControlZones.Select(zone => (zone.Control, zone.Owner, zone.Contested)).ToArray();

    /// <summary>What happened since the last look, in the order the mechs are listed.</summary>
    public IReadOnlyList<CombatAlert> Poll()
    {
        var alerts = new List<CombatAlert>();
        void Add(AlertKind kind, AlertLevel level, string text, CombatUnit? unit = null, string? voice = null, bool chatter = false) =>
            alerts.Add(new(_simulation.Elapsed, kind, level, text, unit?.Id, voice, chatter));
        var history = _simulation.History;
        if (_shots > history.Count) _shots = 0;
        var hits = new Dictionary<string, Hits>(); var blasts = new Dictionary<string, string>();
        for (; _shots < history.Count; _shots++)
        {
            var shot = history[_shots].Shot;
            var company = _simulation.Units.FirstOrDefault(unit => unit.Id == shot.AttackerId)?.Side == CombatSide.Friendly;
            if (shot.Hit && company) _lastHit[shot.TargetId] = shot.AttackerId;
            if (company && shot.Criticals.Any(item => item.Explosion > 0)) blasts[shot.TargetId] = shot.AttackerId;
            if (shot.Criticals.Count == 0) continue;
            var seen = hits.GetValueOrDefault(shot.TargetId);
            hits[shot.TargetId] = new(seen.Systems || shot.Criticals.Any(item => item.Explosion == 0), seen.Explosion || shot.Criticals.Any(item => item.Explosion > 0));
        }
        foreach (var unit in _simulation.Units)
        {
            var before = _seen[unit.Id]; var now = _seen[unit.Id] = Look(unit, before);
            if (unit.Side == CombatSide.Enemy) Enemy(unit, before, now, blasts, Add);
            else if (_simulation.Commands(_slot, unit)) Own(unit, before, now, hits.GetValueOrDefault(unit.Id), Add);
            else if (Lost(before, now, unit)) Add(AlertKind.MechLost, AlertLevel.Warning, $"{unit.Warrior.Callsign} is out of the fight", unit);
            // The nearest mech of its lance still in the fight mourns it.
            if (unit.Side == CombatSide.Friendly && Lost(before, now, unit) && Closest(unit.Position, mate => mate.Lance == unit.Lance && mate != unit) is { } mourner)
                Radio(Add, mourner, "friendly-mech-destroyed", "Lancemate down!");
        }
        Objectives(Add);
        var events = _simulation.ObjectiveEvents;
        if (_events > events.Count) _events = 0;
        while (_events < events.Count) Add(AlertKind.Objective, AlertLevel.Info, events[_events++].Text);
        return alerts;
    }

    private Watched Look(CombatUnit unit, Watched? before) => new(unit.Defeated, unit.Shutdown, unit.Prone,
        unit.Heat >= CombatRules.HotHeat - (before?.Hot == true ? HeatMargin : 0), unit.Stress, CombatRules.CenterTorsoCrippled(unit),
        unit.Locations.Values.Where(part => part.Structure <= 0).Select(part => part.Location).ToHashSet(),
        unit.Weapons.Where(weapon => !unit.WeaponIntact(weapon)).Select(weapon => weapon.Spec.Id).ToHashSet(),
        unit.Weapons.Where(weapon => unit.WeaponIntact(weapon)).Select(weapon => weapon.Spec.AmmoKind).OfType<AmmoKind>().Distinct()
            .Where(kind => unit.AmmoRemaining(kind) == 0).ToHashSet(),
        unit.Side == CombatSide.Enemy && _simulation.SurrenderOffers.Contains(unit.Id), unit.Fleeing,
        unit.Side == CombatSide.Friendly || _simulation.Detected(CombatSide.Friendly, unit.Id));

    /// <summary>Out of the fight for a reason worth mourning: not extracted, and not a reinforcement yet to arrive.</summary>
    private static bool Lost(Watched before, Watched now, CombatUnit unit) => now.Defeated && !before.Defeated && !unit.Extracted && !unit.Inbound;

    /// <summary>The one report a MechWarrior makes over the radio for what just happened to their mech, the gravest: death, ejecting, an ammunition
    /// explosion, a location lost, shutting down, panic, then the minor ones, systems damaged and a weapon run dry.</summary>
    private static Call? RadioCall(CombatUnit unit, Watched before, Watched now, Hits hits) =>
        now.Defeated ? (!Lost(before, now, unit) ? null : unit.WarriorKilled ? new("suffered-death", AlertKind.MechLost, "No! No! NOOO! AAAAAHHHH!")
                : unit.Ejected ? new("suffered-ejection", AlertKind.MechLost, "Punching out!") : null)
            : hits.Explosion ? new("suffered-ammo-explosion", AlertKind.Radio, "My ammo's been hit!")
            : now.Lost.Except(before.Lost).Any() ? new("suffered-component-loss", before.Lost.Count == 0 ? AlertKind.Crippled : AlertKind.LocationLost, "Component lost!")
            : now.Shutdown && !before.Shutdown ? new("shutdown", AlertKind.Shutdown, "Shutting down!")
            : now.Stress > before.Stress && now.Stress == StressLevel.Panicked ? new("panic", AlertKind.Panicked, "We need to pull back!")
            : hits.Systems ? new("suffered-crit", AlertKind.Radio, "Systems damaged!", Chatter: true)
            : now.Dry.Except(before.Dry).Any() ? new("ammo-exhausted", AlertKind.AmmoOut, "Weapon's dry!", Chatter: true)
            : null;

    private void Own(CombatUnit unit, Watched before, Watched now, Hits hits, Report report)
    {
        var name = unit.Warrior.Callsign;
        // The radio call rides on the first alert of its kind; one with no alert of its own goes out alone.
        var call = RadioCall(unit, before, now, hits); var voice = call is null ? null : PilotVoices.Clip(unit, call.Line);
        void add(AlertKind kind, AlertLevel level, string text, CombatUnit about)
        {
            var says = call?.Kind == kind;
            report(kind, level, text, about, says ? voice : null, says && call!.Chatter);
            if (says) call = null;
        }
        // A mech put out of the fight says so once; what it lost on the way down does not matter any more.
        if (now.Defeated)
        {
            if (Lost(before, now, unit))
                add(AlertKind.MechLost, AlertLevel.Critical, unit.Status == CombatStatus.Destroyed ? $"{name}'s {unit.Spec.Chassis} is destroyed"
                    : unit.Ejected ? $"{name} has ejected" : $"{name}'s {unit.Spec.Chassis} is disabled", unit);
            return;
        }
        if (_simulation.AwaitingDrop(unit)) return;
        if (call is { Kind: AlertKind.Radio }) add(AlertKind.Radio, AlertLevel.Info, call.Words, unit);
        var lost = now.Lost.Except(before.Lost).ToArray();
        if (lost.Length > 0)
            add(before.Lost.Count == 0 ? AlertKind.Crippled : AlertKind.LocationLost, AlertLevel.Critical,
                $"{name} lost the {string.Join(" and ", lost.Select(location => DraftCatalog.LocationName(location).ToLowerInvariant()))}", unit);
        else if (now.Weapons.Except(before.Weapons).ToArray() is { Length: > 0 } weapons)
            add(AlertKind.WeaponLost, AlertLevel.Warning, weapons.Length > 1 ? $"{name} lost {weapons.Length} weapons"
                : $"{name} lost a {unit.Spec.Weapons.First(weapon => weapon.Id == weapons[0]).Name}", unit);
        if (now.CenterTorso && !before.CenterTorso) add(AlertKind.CenterTorso, AlertLevel.Critical, $"{name}'s center torso is failing", unit);
        if (now.Shutdown && !before.Shutdown) add(AlertKind.Shutdown, AlertLevel.Critical, $"{name} has shut down", unit);
        else if (now.Hot && !before.Hot) add(AlertKind.Overheating, AlertLevel.Warning, $"{name} is overheating", unit);
        if (now.Prone && !before.Prone) add(AlertKind.Knockdown, AlertLevel.Warning, $"{name} is knocked down", unit);
        if (now.Stress > before.Stress && now.Stress == StressLevel.Panicked) add(AlertKind.Panicked, AlertLevel.Critical, $"{name} is panicking", unit);
        else if (now.Stress > before.Stress && now.Stress == StressLevel.Stressed) add(AlertKind.Stressed, AlertLevel.Warning, $"{name} is stressed", unit);
        foreach (var kind in now.Dry.Except(before.Dry))
            add(AlertKind.AmmoOut, AlertLevel.Warning, $"{name} is out of ammunition ({unit.Weapons.First(weapon => weapon.Spec.AmmoKind == kind).Spec.Name})", unit);
    }

    /// <summary>The clip of a newly detected enemy's weight class (Heavy mech spotted!) in the voice of the MechWarrior who spotted it: only
    /// when that is one of this player's, and still in the fight. A stressed or panicking MechWarrior says it stressed.</summary>
    private string? Spotted(CombatUnit enemy)
    {
        if (!_simulation.Contacts(CombatSide.Friendly).TryGetValue(enemy.Id, out var contact) || contact.SpottedBy is not { } id) return null;
        var spotter = _simulation.Units.FirstOrDefault(unit => unit.Id == id);
        return spotter is null || spotter.Defeated || !_simulation.Commands(_slot, spotter) ? null
            : PilotVoices.Clip(spotter, PilotVoices.Spotted(enemy.Spec.WeightClass));
    }

    /// <summary>The company mech still in the fight and on the field nearest a point, of those <paramref name="among"/> allows.</summary>
    private CombatUnit? Closest(Vector2 point, Func<CombatUnit, bool>? among = null) => _simulation.Units
        .Where(unit => unit.Side == CombatSide.Friendly && !unit.Defeated && !unit.OffField && (among?.Invoke(unit) ?? true))
        .MinBy(unit => unit.Position.DistanceSquaredTo(point));

    /// <summary>A MechWarrior's clip for a line, if they are one of this player's and still in the fight: another player's are theirs to hear.</summary>
    private string? Says(CombatUnit? speaker, string line) =>
        speaker is null || speaker.Defeated || !_simulation.Commands(_slot, speaker) ? null : PilotVoices.Clip(speaker, line);

    /// <summary>A report heard but not shown: a Radio alert, raised only when this player hears it.</summary>
    private void Radio(Report add, CombatUnit speaker, string line, string words, bool chatter = false)
    {
        if (Says(speaker, line) is { } clip) add(AlertKind.Radio, AlertLevel.Info, words, speaker, clip, chatter);
    }

    /// <summary>The company mech that hit an enemy last, the one to report what becomes of it; the nearest if none has, or it is out of the fight.</summary>
    private CombatUnit? Shooter(CombatUnit enemy) =>
        _lastHit.TryGetValue(enemy.Id, out var id) && _simulation.Unit(id) is { Defeated: false, OffField: false } shooter ? shooter : Closest(enemy.Position);

    private void Enemy(CombatUnit unit, Watched before, Watched now, Dictionary<string, string> blasts, Report add)
    {
        var name = unit.Spec.Chassis;
        if (now.Detected && !unit.Defeated && _known.Add(unit.Id)) add(AlertKind.Contact, AlertLevel.Warning, $"New contact: {name}", unit, Spotted(unit));
        if (now.Surrendering && !before.Surrendering)
            add(AlertKind.Surrender, AlertLevel.Warning, $"{name} offers to surrender", unit, Says(Closest(unit.Position), "enemy-surrender"));
        if (!now.Detected && !before.Detected) return;
        if (now.Defeated && !before.Defeated && !unit.Inbound)
        {
            // What became of it, in its last hitter's words: its MechWarrior killed, the mech destroyed (its pilot ejected automatically),
            // the pilot ejecting from a mech still standing, or the mech disabled. One that fled is the nearest mech's to lament.
            var voice = unit.Fled ? Says(Closest(unit.Position), "enemy-fled")
                : unit.Status == CombatStatus.Surrendered ? null
                : Says(Shooter(unit), unit.WarriorKilled ? "target-pilot-killed" : unit.Status != CombatStatus.Destroyed && unit.Ejected ? "target-ejected"
                    : "target-destroyed");
            add(unit.Fled ? AlertKind.Fleeing : AlertKind.EnemyDown, unit.Fled ? AlertLevel.Info : AlertLevel.Good, unit.Status switch
            {
                CombatStatus.Destroyed => $"{name} destroyed", CombatStatus.Surrendered => $"{name} surrendered", CombatStatus.Fled => $"{name} fled the battle",
                _ => unit.Ejected ? $"{name}'s pilot ejected" : $"{name} disabled"
            }, unit, voice);
            return;
        }
        if (now.Fleeing && !before.Fleeing && !now.Defeated)
            add(AlertKind.Fleeing, AlertLevel.Info, $"{name} is fleeing", unit, Says(Closest(unit.Position), "enemy-fleeing"));
        // Damage short of defeat, one report a look: an ammunition explosion, else a location destroyed (minor).
        if (blasts.TryGetValue(unit.Id, out var blaster)) Radio(add, _simulation.Unit(blaster), "enemy-ammo-explosion", "Their ammo is cooking off!");
        else if (now.Lost.Except(before.Lost).Any() && Shooter(unit) is { } shooter)
            Radio(add, shooter, "target-component-destroyed", "Component destroyed!", chatter: true);
    }

    /// <summary>The battle's objectives: a control zone's capture begun and complete, by either side, reported by the company mech nearest
    /// it, and a patrol point reached, by the one nearest that point.</summary>
    private void Objectives(Report add)
    {
        var zones = Zones();
        for (var i = 0; i < Math.Min(zones.Length, _zones.Length); i++)
        {
            var (before, now) = (_zones[i], zones[i]);
            if (Closest(_simulation.ControlZones[i].Center) is not { } speaker) continue;
            if (now.Owner != before.Owner)
            {
                if (now.Owner == CombatSide.Friendly) Radio(add, speaker, "friendly-capture-complete", "The objective is ours.");
                else Radio(add, speaker, "enemy-capture-complete", "They've claimed it!");
            }
            else if (now.Contested && !before.Contested)
            {
                if (now.Owner == CombatSide.Enemy) Radio(add, speaker, "friendly-capture-begun", "We're claiming an objective.");
                else Radio(add, speaker, "enemy-capture-begun", "They're taking the objective!");
            }
        }
        _zones = zones;
        if (_simulation.Patrol is not { } patrol) return;
        if (patrol.Visited > _visited && Closest(patrol.Layout.Locations[patrol.Visited - 1]) is { } scout)
            Radio(add, scout, "patrol-point-reached", "Objective reached.");
        _visited = patrol.Visited;
    }
}
