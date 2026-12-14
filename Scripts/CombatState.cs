using Godot;

namespace Mech;

public sealed record CombatLocationState(MechLocation Location, int Armor, int RearArmor, int Structure);

/// <summary>Everything about a unit that changes in battle and that a player's screen shows. Pathing and enemy AI state stay
/// on the leader's machine, which alone steps the battle.</summary>
public sealed record CombatUnitState(string Id, Vector2 Position, Vector2 Destination, Vector2 Facing, bool Moving, float CurrentSpeed,
    float AngularVelocity, CombatOrder Order, string? AttackTarget, string? FollowTarget, string? PriorityTarget, string? CurrentTarget,
    string? CurrentRearTarget, float DesiredSpeed, FiringMode Firing, float PreferredDistance, int ShotsFired, int Hits, int DamageDealt,
    double InterferenceRemaining, double Heat, int HeatLimit, bool Shutdown, bool Airborne, Vector2 JumpFrom, Vector2 JumpTo,
    float JumpDuration, float JumpElapsed, float JumpFromHeight, float JumpToHeight, float JumpApexHeight, float Altitude, double JumpRecharge,
    double? LandedAt, float TorsoTwist, bool TorsoTurning, CombatLocationState[] Locations, bool[] WeaponsEnabled, double[] WeaponsRemaining,
    int[] Ammo, int Kills = 0, bool Extracted = false, EquipmentCondition[]? Equipment = null, int Injuries = 0, bool LifeSupportInjury = false,
    bool Prone = false, double StandUpRemaining = 0, double? FellAt = null, double? StoodAt = null, bool KnockdownPending = false,
    bool MaintainRange = true, int AmmoEconomy = 0, StressLevel Stress = StressLevel.Calm, bool Ejected = false, bool Surrendered = false,
    bool SurrenderOffered = false, bool Fleeing = false, bool Fled = false, WeaponTally[]? Tallies = null, SkillUse? Use = null, bool Inbound = false,
    QueuedOrder[]? Queue = null, double SpeedEvasiveness = 0, double JankEvasiveness = 0, CombatVehicleState? Vehicle = null,
    string? SnapTarget = null, string? LastLrmTarget = null, AimCorrection[]? Corrections = null, bool EmpBlast = false, double[]? FullyChargedSeconds = null);

public sealed record AimCorrection(int Weapon, string Target, int Misses);

/// <summary>A combat vehicle's battle damage beyond its locations: motive damage, crew and turret (docs/combat/vehicles.md).</summary>
public sealed record CombatVehicleState(float MotiveLoss, bool Immobilized, double CrewStunnedRemaining, bool CrewKilled, bool TurretJammed,
    int SensorHits, bool Catastrophic);

public sealed record CombatContactState(CombatSide Side, string UnitId, ContactLevel Level, Vector2 LastKnownPosition, double LastSeenAt, string? SpottedBy = null);

/// <summary>A battle as the leader's machine last stepped it, with the log entries from <see cref="HistoryStart"/> on and the
/// battle events from <see cref="EventsStart"/> on, the highlights from <see cref="HighlightsStart"/> on and the trees knocked down from
/// <see cref="FelledStart"/> on.</summary>
public sealed record CombatState(double Elapsed, CombatOutcome Outcome, double? WindDownEnds, int[] PauseHolds, CombatUnitState[] Units,
    CombatContactState[] Contacts, int HistoryStart, CombatLogEntry[] History, PatrolProgress? Patrol = null, int[]? FastPicks = null,
    string[]? SurrenderOffers = null, CombatEvent[]? Events = null, int EventsStart = 0, CombatHighlight[]? Highlights = null, int HighlightsStart = 0,
    DropSiteState[]? Drop = null, TakeAndHoldProgress? Hold = null, ControlZoneState[]? Zones = null, FelledTree[]? Felled = null, int FelledStart = 0,
    DropshipRun[]? Dropships = null);

public sealed partial class CombatUnit
{
    internal CombatUnitState State() => new(Id, Position, Destination, Facing, Moving, CurrentSpeed, AngularVelocity, Order, AttackTarget,
        FollowTarget, PriorityTarget, CurrentTarget, CurrentRearTarget, DesiredSpeed, Firing, PreferredDistance, ShotsFired, Hits, DamageDealt,
        InterferenceRemaining, Heat, HeatLimit, Shutdown, Airborne, JumpFrom, JumpTo, JumpDuration, JumpElapsed, JumpFromHeight, JumpToHeight,
        JumpApexHeight, Altitude, JumpRecharge, LandedAt, TorsoTwist, TorsoTurning,
        Locations.Values.Select(item => new CombatLocationState(item.Location, item.Armor, item.RearArmor, item.Structure)).ToArray(),
        Weapons.Select(item => item.Enabled).ToArray(), Weapons.Select(item => item.Remaining).ToArray(), _ammo.Select(item => item.Shots).ToArray(), Kills, Extracted,
        EquipmentState(), Injuries, LifeSupportInjury, Prone, StandUpRemaining, FellAt, StoodAt, KnockdownPending, MaintainRange, AmmoEconomy,
        Stress, Ejected, Surrendered, SurrenderOffered, Fleeing, Fled, Weapons.Select(item => item.Tally).ToArray(), Use, Inbound,
        QueuedOrders.Count == 0 ? null : [.. QueuedOrders], SpeedEvasiveness, JankEvasiveness,
        Spec.IsVehicle ? new(MotiveLoss, Immobilized, CrewStunnedRemaining, CrewKilled, TurretJammed, VehicleSensorHits, Catastrophic) : null,
        SnapTarget, LastLrmTarget,
        Has(Specialty.WalkingFire) ? Weapons.Select((weapon, i) => new AimCorrection(i, weapon.MissTarget ?? "", weapon.Misses))
            .Where(item => item.Misses > 0).ToArray() : null, EmpBlast,
        Has(Specialty.Capacitor) ? Weapons.Select(weapon => weapon.FullyChargedSeconds).ToArray() : null);

    /// <summary>Takes on the leader's state, except the pose, which <see cref="CombatSimulation"/> blends toward it.</summary>
    internal void Apply(CombatUnitState state)
    {
        if (state.Locations.Length != Locations.Count || state.WeaponsEnabled.Length != Weapons.Count
            || state.WeaponsRemaining.Length != Weapons.Count || state.Ammo.Length != _ammo.Length
            || state.FullyChargedSeconds is { } ready && ready.Length != Weapons.Count)
            throw new ArgumentException("The battle state does not match this battle.", nameof(state));
        Destination = state.Destination; Moving = state.Moving; CurrentSpeed = state.CurrentSpeed; AngularVelocity = state.AngularVelocity;
        Order = state.Order; AttackTarget = state.AttackTarget; FollowTarget = state.FollowTarget; PriorityTarget = state.PriorityTarget;
        CurrentTarget = state.CurrentTarget; CurrentRearTarget = state.CurrentRearTarget; DesiredSpeed = state.DesiredSpeed; Firing = state.Firing;
        PreferredDistance = state.PreferredDistance; MaintainRange = state.MaintainRange; ShotsFired = state.ShotsFired; Hits = state.Hits; DamageDealt = state.DamageDealt; Kills = state.Kills;
        InterferenceRemaining = state.InterferenceRemaining; Extracted = state.Extracted; Heat = state.Heat; HeatLimit = state.HeatLimit; AmmoEconomy = state.AmmoEconomy; Shutdown = state.Shutdown;
        Airborne = state.Airborne; JumpFrom = state.JumpFrom; JumpTo = state.JumpTo; JumpDuration = state.JumpDuration;
        JumpElapsed = state.JumpElapsed; JumpFromHeight = state.JumpFromHeight; JumpToHeight = state.JumpToHeight;
        JumpApexHeight = state.JumpApexHeight; JumpRecharge = state.JumpRecharge; LandedAt = state.LandedAt; TorsoTurning = state.TorsoTurning;
        foreach (var location in state.Locations)
        {
            if (!Locations.TryGetValue(location.Location, out var part)) throw new ArgumentException("The battle state does not match this battle.", nameof(state));
            part.Armor = location.Armor; part.RearArmor = location.RearArmor; part.Structure = location.Structure;
        }
        for (var i = 0; i < Weapons.Count; i++)
        {
            Weapons[i].Enabled = state.WeaponsEnabled[i]; Weapons[i].Remaining = state.WeaponsRemaining[i];
            Weapons[i].FullyChargedSeconds = state.FullyChargedSeconds?[i] ?? 0;
        }
        SnapTarget = state.SnapTarget;
        LastLrmTarget = state.LastLrmTarget; EmpBlast = state.EmpBlast;
        if (Has(Specialty.WalkingFire))
        {
            foreach (var weapon in Weapons) { weapon.MissTarget = null; weapon.Misses = 0; }
            foreach (var correction in state.Corrections ?? [])
            {
                var gun = Weapons[correction.Weapon];
                gun.MissTarget = correction.Target; gun.Misses = correction.Misses;
            }
        }
        if (state.Tallies is { } tallies)
        {
            if (tallies.Length != Weapons.Count) throw new ArgumentException("The battle state does not match this battle.", nameof(state));
            for (var i = 0; i < Weapons.Count; i++) Weapons[i].Tally = tallies[i];
        }
        for (var i = 0; i < _ammo.Length; i++) _ammo[i] = _ammo[i] with { Shots = state.Ammo[i] };
        if (state.Equipment is { } equipment) ApplyEquipment(equipment);
        Injuries = state.Injuries; LifeSupportInjury = state.LifeSupportInjury;
        Stress = state.Stress; Ejected = state.Ejected; Surrendered = state.Surrendered; SurrenderOffered = state.SurrenderOffered;
        Fleeing = state.Fleeing; Fled = state.Fled; Use = state.Use ?? SkillUse.None; Inbound = state.Inbound; QueuedOrders = state.Queue ?? [];
        SpeedEvasiveness = state.SpeedEvasiveness; JankEvasiveness = state.JankEvasiveness;
        Prone = state.Prone; StandUpRemaining = state.StandUpRemaining; FellAt = state.FellAt; StoodAt = state.StoodAt; KnockdownPending = state.KnockdownPending;
        if (state.Vehicle is { } vehicle)
        {
            MotiveLoss = vehicle.MotiveLoss; Immobilized = vehicle.Immobilized; CrewStunnedRemaining = vehicle.CrewStunnedRemaining;
            CrewKilled = vehicle.CrewKilled; TurretJammed = vehicle.TurretJammed; VehicleSensorHits = vehicle.SensorHits; Catastrophic = vehicle.Catastrophic;
        }
    }
}

/// <summary>Where a unit is drawn: its position, leg and torso headings, and height on a jump.</summary>
internal readonly record struct CombatPose(Vector2 Position, Vector2 Facing, float TorsoTwist, float Altitude)
{
    public static CombatPose Of(CombatUnit unit) => new(unit.Position, unit.Facing, unit.TorsoTwist, unit.Altitude);
    public static CombatPose Of(CombatUnitState state) => new(state.Position, state.Facing, state.TorsoTwist, state.Altitude);
    public CombatPose Blend(CombatPose to, float weight) => weight >= 1 ? to : new(Position.Lerp(to.Position, weight),
        Facing.Slerp(to.Facing, weight).Normalized(), Mathf.LerpAngle(TorsoTwist, to.TorsoTwist, weight), Mathf.Lerp(Altitude, to.Altitude, weight));
    public void Place(CombatUnit unit)
    { unit.Position = Position; unit.Facing = Facing; unit.TorsoTwist = TorsoTwist; unit.Altitude = Altitude; }
}

/// <summary>Co-op battles are stepped only on the leader's machine. Each other player holds a replica: the same deployment, which
/// never steps, and takes on each state the leader sends. Between states its mechs glide toward their latest pose.</summary>
public sealed partial class CombatSimulation
{
    /// <summary>The leader sends the battle this often while it runs.</summary>
    public const double StateInterval = 1 / 15d;
    /// <summary>A replica's clock runs at most this far past the leader's last state, so effects keep moving between states.</summary>
    private const double ReplicaLead = 3 * StateInterval;
    /// <summary>This copy shows the leader's battle rather than fighting its own.</summary>
    public bool Replica { get; private set; }
    private readonly Dictionary<string, (CombatPose From, CombatPose To)> _poses = [];
    private double _sinceState;

    internal void BecomeReplica() { Replica = true; EnemyAiEnabled = false; }

    /// <summary>The battle now, with the log entries from <paramref name="historyStart"/> on, the events from
    /// <paramref name="eventsStart"/> on, the highlights from <paramref name="highlightsStart"/> on and the trees knocked down from
    /// <paramref name="felledStart"/> on.</summary>
    public CombatState State(int historyStart = 0, int eventsStart = 0, int highlightsStart = 0, int felledStart = 0)
    {
        historyStart = Math.Clamp(historyStart, 0, _history.Count); eventsStart = Math.Clamp(eventsStart, 0, _events.Count);
        highlightsStart = Math.Clamp(highlightsStart, 0, _highlights.Count); felledStart = Math.Clamp(felledStart, 0, _felled.Count);
        return new(Elapsed, Outcome, WindDownEnds, [.. _pauseHolds.Order()], Units.Select(unit => unit.State()).ToArray(),
            _contacts.SelectMany(side => side.Value.Values.Select(contact => new CombatContactState(side.Key, contact.UnitId, contact.Level,
                contact.LastKnownPosition, contact.LastSeenAt, contact.SpottedBy))).ToArray(),
            historyStart, _history.Skip(historyStart).ToArray(), Patrol?.Progress(), [.. _fastPicks.Order()], [.. _surrenderOffers], [.. _events.Skip(eventsStart)], eventsStart,
            [.. _highlights.Skip(highlightsStart)], highlightsStart, Drop?.State(), TakeAndHold?.Progress(), ZoneStates(),
            [.. _felled.Skip(felledStart)], felledStart, [.. _dropships]);
    }

    /// <summary>A replica takes on the leader's battle: log entries it lacks are added and their shots fired, in order.</summary>
    public void Apply(CombatState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!Replica) throw new InvalidOperationException("Only a replica takes on another battle's state.");
        if (state.Units.Length != Units.Count || state.Units.Any(item => !Units.Any(unit => unit.Id == item.Id))
            || state.HistoryStart > _history.Count || state.EventsStart > _events.Count || state.HighlightsStart > _highlights.Count || state.FelledStart > _felled.Count || state.Contacts.Any(item => !Units.Any(unit => unit.Id == item.UnitId))
            || (state.Patrol is null) != (Patrol is null) || (state.Hold is null) != (TakeAndHold is null))
            throw new ArgumentException("The battle state does not match this battle.", nameof(state));
        if (state.Patrol is { } progress) Patrol!.Apply(progress);
        if (state.Hold is { } hold) TakeAndHold!.Apply(hold);
        ApplyZones(state.Zones);
        ApplyDrop(state.Drop, state.Dropships);
        var clock = Clock;
        Elapsed = state.Elapsed; Outcome = state.Outcome; WindDownEnds = state.WindDownEnds;
        _fastPicks.Clear(); _fastPicks.UnionWith(state.FastPicks ?? []);
        _accumulator = Math.Clamp(clock - Elapsed, 0, ReplicaLead * TimeScale);
        _pauseHolds.Clear(); _pauseHolds.UnionWith(state.PauseHolds);
        _surrenderOffers.Clear(); _surrenderOffers.AddRange(state.SurrenderOffers ?? []);
        foreach (var item in state.Units)
        {
            var unit = Unit(item.Id); unit.Apply(item);
            _poses[unit.Id] = (CombatPose.Of(unit), CombatPose.Of(item));
        }
        _sinceState = 0;
        // A stopped battle shows exactly where the leader's mechs stand.
        if (Paused || Outcome != CombatOutcome.Ongoing) Blend(1);
        foreach (var side in _contacts.Values) side.Clear();
        foreach (var item in state.Contacts)
            _contacts[item.Side][item.UnitId] = new CombatContact(item.UnitId)
            {
                Level = item.Level, LastKnownPosition = item.LastKnownPosition, LastSeenAt = item.LastSeenAt, SpottedBy = item.SpottedBy,
            };
        _events.AddRange((state.Events ?? []).Skip(_events.Count - state.EventsStart));
        _highlights.AddRange((state.Highlights ?? []).Skip(_highlights.Count - state.HighlightsStart));
        ApplyFelled(state.Felled, state.FelledStart);
        foreach (var entry in state.History.Skip(_history.Count - state.HistoryStart))
        { _history.Add(entry); ShotFired?.Invoke(entry.Shot); }
    }

    private void AdvanceReplica(double delta)
    {
        if (Paused || Outcome != CombatOutcome.Ongoing) { Blend(1); return; }
        // States arrive on real time, while the clock runs at the leader's speed.
        _sinceState += delta; _accumulator = Math.Min(ReplicaLead * TimeScale, _accumulator + delta * TimeScale);
        Blend((float)Math.Min(1, _sinceState / StateInterval));
    }

    private void Blend(float weight)
    {
        foreach (var (id, (from, to)) in _poses) from.Blend(to, weight).Place(Unit(id));
    }
}
