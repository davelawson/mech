using Godot;

namespace Mech;

public enum AlertLevel { Info, Good, Warning, Critical }
public enum AlertKind { Contact, Crippled, LocationLost, CenterTorso, WeaponLost, AmmoOut, Overheating, Shutdown, Knockdown, Stressed, Panicked,
    MechLost, EnemyDown, Surrender, Fleeing, Objective }

/// <summary>Something that just happened and deserves the player's eye: a line of the alert feed. The mech it concerns, if any, is where
/// clicking the line carries the camera. Voice is the clip one of the player's MechWarriors says it in, if any.</summary>
public sealed record CombatAlert(double Time, AlertKind Kind, AlertLevel Level, string Text, string? UnitId = null, string? Voice = null);

/// <summary>Watches a battle for one player, comparing each look with the last, so it works the same on the leader's battle and a replica.
/// It reports only what that player's side can see: an undetected enemy never raises an alert. Engine-free.</summary>
public sealed class CombatAlertWatch
{
    private delegate void Report(AlertKind kind, AlertLevel level, string text, CombatUnit? unit = null, string? voice = null);
    private sealed record Watched(bool Defeated, bool Shutdown, bool Prone, bool Hot, StressLevel Stress, bool CenterTorso, HashSet<MechLocation> Lost,
        HashSet<string> Weapons, HashSet<AmmoKind> Dry, bool Surrendering, bool Fleeing, bool Detected);

    /// <summary>A mech counts as having cooled down once this far under the overheating mark, so hovering at it raises one alert.</summary>
    private const double HeatMargin = 5;
    private readonly CombatSimulation _simulation;
    private readonly int _slot;
    private readonly Dictionary<string, Watched> _seen = [];
    private readonly HashSet<string> _known = [];
    private int _events;

    /// <param name="slot">The player whose mechs are watched closely; other lances' are only reported lost.</param>
    public CombatAlertWatch(CombatSimulation simulation, int slot)
    {
        _simulation = simulation; _slot = slot;
        foreach (var unit in simulation.Units) _seen[unit.Id] = Look(unit, null);
        _known.UnionWith(simulation.Contacts(CombatSide.Friendly).Keys);
        _events = simulation.ObjectiveEvents.Count;
    }

    /// <summary>What happened since the last look, in the order the mechs are listed.</summary>
    public IReadOnlyList<CombatAlert> Poll()
    {
        var alerts = new List<CombatAlert>();
        void Add(AlertKind kind, AlertLevel level, string text, CombatUnit? unit = null, string? voice = null) =>
            alerts.Add(new(_simulation.Elapsed, kind, level, text, unit?.Id, voice));
        foreach (var unit in _simulation.Units)
        {
            var before = _seen[unit.Id]; var now = _seen[unit.Id] = Look(unit, before);
            if (unit.Side == CombatSide.Enemy) Enemy(unit, before, now, Add);
            else if (_simulation.Commands(_slot, unit)) Own(unit, before, now, Add);
            else if (Lost(before, now, unit)) Add(AlertKind.MechLost, AlertLevel.Warning, $"{unit.Warrior.Callsign} is out of the fight", unit);
        }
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

    private void Own(CombatUnit unit, Watched before, Watched now, Report add)
    {
        var name = unit.Warrior.Callsign;
        // A mech put out of the fight says so once; what it lost on the way down does not matter any more.
        if (now.Defeated)
        {
            if (Lost(before, now, unit))
                add(AlertKind.MechLost, AlertLevel.Critical, unit.Status == CombatStatus.Destroyed ? $"{name}'s {unit.Spec.Chassis} is destroyed"
                    : unit.Ejected ? $"{name} has ejected" : $"{name}'s {unit.Spec.Chassis} is disabled", unit);
            return;
        }
        if (_simulation.AwaitingDrop(unit)) return;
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
        if (spotter is null || spotter.Defeated || !_simulation.Commands(_slot, spotter) || PilotVoices.Find(spotter.Warrior.Voice) is not { } voice) return null;
        return voice.Clip(PilotVoices.Spotted(enemy.Spec.WeightClass), spotter.Stress >= StressLevel.Stressed ? PilotVoices.Stressed : PilotVoices.Calm);
    }

    private void Enemy(CombatUnit unit, Watched before, Watched now, Report add)
    {
        var name = unit.Spec.Chassis;
        if (now.Detected && !unit.Defeated && _known.Add(unit.Id)) add(AlertKind.Contact, AlertLevel.Warning, $"New contact: {name}", unit, Spotted(unit));
        if (now.Surrendering && !before.Surrendering) add(AlertKind.Surrender, AlertLevel.Warning, $"{name} offers to surrender", unit);
        if (!now.Detected && !before.Detected) return;
        if (now.Defeated && !before.Defeated && !unit.Inbound)
            add(unit.Fled ? AlertKind.Fleeing : AlertKind.EnemyDown, unit.Fled ? AlertLevel.Info : AlertLevel.Good, unit.Status switch
            {
                CombatStatus.Destroyed => $"{name} destroyed", CombatStatus.Surrendered => $"{name} surrendered", CombatStatus.Fled => $"{name} fled the battle",
                _ => unit.Ejected ? $"{name}'s pilot ejected" : $"{name} disabled"
            }, unit);
        else if (now.Fleeing && !before.Fleeing && !now.Defeated) add(AlertKind.Fleeing, AlertLevel.Info, $"{name} is fleeing", unit);
    }
}
