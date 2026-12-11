using Godot;

namespace Mech;

/// <summary>A critical hit on a combat vehicle, rolled on its location's table (docs/combat/vehicles.md).</summary>
public enum VehicleCritical { WeaponDamaged, WeaponDestroyed, Stabilizer, DriverHit, SensorsHit, CrewStunned, CrewKilled, AmmoExplosion, FuelTank,
    EngineHit, TurretJammed, TurretBlownOff }

/// <summary>Combat vehicle rules: hit locations by the side struck, motive damage, critical hits, crew and turret. Recorded in
/// docs/combat/vehicles.md.</summary>
public static partial class CombatRules
{
    /// <summary>Tracked and wheeled vehicles ford water up to this deep; hovercraft cross any water.</summary>
    public const float VehicleFordDepth = 2.5f;
    /// <summary>A damaging hit on a vehicle makes a motive roll at this chance, and strikes a critical at this one (TW's 2 and 12).</summary>
    public const double MotiveHitChance = .25, LuckyCriticalChance = 1 / 18.0;
    /// <summary>Added to the 2d6 motive roll: a hit from the side or rear, and the motive type's frailty.</summary>
    public const int MotiveSideModifier = 2, MotiveRearModifier = 1, WheeledMotiveModifier = 2, HoverMotiveModifier = 3;
    /// <summary>Motive rolls of 8–9, 10–11 and 12–13 cost these shares of top speed; 14 or more immobilizes.</summary>
    public const float MinorMotiveLoss = .1f, ModerateMotiveLoss = .25f, HeavyMotiveLoss = .5f;
    public const int MinorMotiveRoll = 8, ModerateMotiveRoll = 10, HeavyMotiveRoll = 12, ImmobilizedMotiveRoll = 14;
    /// <summary>A stunned crew neither drives, turns the turret nor fires for this long.</summary>
    public const double CrewStunSeconds = 10;
    /// <summary>A driver hit costs this share of top speed.</summary>
    public const float DriverHitLoss = .25f;

    /// <summary>The side of a vehicle a shot from <paramref name="from"/> strikes: within 45° of its nose the front, within 45° of its
    /// tail the rear, otherwise the side facing the shooter.</summary>
    public static MechLocation StruckSide(Vector2 facing, Vector2 position, Vector2 from)
    {
        var bearing = (from - position).LengthSquared() < 1e-10f ? 0 : facing.AngleTo(from - position);
        var abs = Math.Abs(bearing);
        return abs <= Mathf.Pi / 4 + 1e-5f ? MechLocation.Front : abs >= 3 * Mathf.Pi / 4 - 1e-5f ? MechLocation.Rear
            : bearing > 0 ? MechLocation.RightSide : MechLocation.LeftSide;
    }

    /// <summary>A 2d6 hit location against the side struck: 10–12 strike the turret (or the side with no turret standing), 5 and 9 the
    /// neighbouring locations clockwise and anticlockwise, and every other roll the side struck.</summary>
    public static MechLocation VehicleHitLocation(int roll, MechLocation side, bool turret) => roll switch
    {
        >= 10 when turret => MechLocation.Turret,
        5 => side switch { MechLocation.Front => MechLocation.RightSide, MechLocation.Rear => MechLocation.LeftSide, _ => MechLocation.Front },
        9 => side switch { MechLocation.Front => MechLocation.LeftSide, MechLocation.Rear => MechLocation.RightSide, _ => MechLocation.Rear },
        _ => side
    };

    /// <summary>The locations a laser burn may sweep into or a PPC's splash reach from a vehicle location.</summary>
    public static IReadOnlyList<MechLocation> VehicleAdjacent(MechLocation location) => location switch
    {
        MechLocation.Front => [MechLocation.LeftSide, MechLocation.RightSide, MechLocation.Turret],
        MechLocation.LeftSide or MechLocation.RightSide => [MechLocation.Front, MechLocation.Rear, MechLocation.Turret],
        MechLocation.Rear => [MechLocation.LeftSide, MechLocation.RightSide, MechLocation.Turret],
        MechLocation.Turret => [MechLocation.Front, MechLocation.LeftSide, MechLocation.RightSide, MechLocation.Rear],
        _ => throw new ArgumentOutOfRangeException(nameof(location))
    };

    public static int MotiveModifier(VehicleMotive motive) => motive switch
    {
        VehicleMotive.Wheeled => WheeledMotiveModifier, VehicleMotive.Hover => HoverMotiveModifier, _ => 0
    };

    /// <summary>The 2d6 critical table of each vehicle location, after BattleTech's ground vehicle table: 2–5 do nothing (null), and
    /// only 11 and 12 can destroy the vehicle outright.</summary>
    public static VehicleCritical? VehicleCriticalFor(MechLocation location, int roll) => roll <= 5 ? null : location switch
    {
        MechLocation.Front => roll switch
        {
            6 => VehicleCritical.DriverHit, 7 => VehicleCritical.WeaponDamaged, 8 => VehicleCritical.Stabilizer, 9 => VehicleCritical.SensorsHit,
            10 => VehicleCritical.CrewStunned, 11 => VehicleCritical.WeaponDestroyed, _ => VehicleCritical.CrewKilled
        },
        MechLocation.LeftSide or MechLocation.RightSide => roll switch
        {
            6 => null, 7 => VehicleCritical.WeaponDamaged, 8 => VehicleCritical.CrewStunned, 9 => VehicleCritical.Stabilizer,
            10 => VehicleCritical.WeaponDestroyed, 11 => VehicleCritical.EngineHit, _ => VehicleCritical.FuelTank
        },
        MechLocation.Rear => roll switch
        {
            6 => VehicleCritical.WeaponDamaged, 7 => null, 8 => VehicleCritical.Stabilizer, 9 => VehicleCritical.WeaponDestroyed,
            10 => VehicleCritical.EngineHit, 11 => VehicleCritical.AmmoExplosion, _ => VehicleCritical.FuelTank
        },
        MechLocation.Turret => roll switch
        {
            6 => VehicleCritical.Stabilizer, 7 or 9 => VehicleCritical.TurretJammed, 8 => VehicleCritical.WeaponDamaged,
            10 => VehicleCritical.WeaponDestroyed, 11 => VehicleCritical.AmmoExplosion, _ => VehicleCritical.TurretBlownOff
        },
        _ => throw new ArgumentOutOfRangeException(nameof(location))
    };
    /// <summary>Each stabilizer hit adds this to the target number of every weapon in its location.</summary>
    public const int StabilizerModifier = 1;
}

public sealed partial class CombatUnit
{
    /// <summary>The share of a vehicle's top speed lost to motive damage and driver hits, 0–1.</summary>
    public float MotiveLoss { get; internal set; }
    /// <summary>A vehicle that can neither drive nor turn its hull: motive damage took all its speed, or its engine was hit. Its turret
    /// and guns still work.</summary>
    public bool Immobilized { get; internal set; }
    public double CrewStunnedRemaining { get; internal set; }
    public bool CrewStunned => CrewStunnedRemaining > 0;
    /// <summary>A vehicle's crew killed by a critical hit: the vehicle is disabled.</summary>
    public bool CrewKilled { get; internal set; }
    public bool TurretJammed { get; internal set; }
    public int VehicleSensorHits { get; internal set; }
    /// <summary>Stabilizer hits by location: each spoils the aim of that location's weapons.</summary>
    internal Dictionary<MechLocation, int> StabilizerHits { get; } = [];
    internal int StabilizerAimModifier(CombatWeapon weapon) =>
        StabilizerHits.GetValueOrDefault(weapon.Spec.Location) * CombatRules.StabilizerModifier;
    /// <summary>An ammunition explosion or a burst fuel tank: the vehicle is destroyed outright.</summary>
    public bool Catastrophic { get; internal set; }
    /// <summary>A vehicle with a turret still standing; a turret's guns fire wherever it points.</summary>
    public bool HasTurret => Locations.ContainsKey(MechLocation.Turret) && Intact(MechLocation.Turret);
    /// <summary>The turret can turn: standing, not jammed, and its crew not stunned.</summary>
    public bool TurretWorks => HasTurret && !TurretJammed && !CrewStunned;
    /// <summary>Still a whole unit: a mech's head and center torso stand; a vehicle's hull stands and has not exploded.</summary>
    public bool Whole => Spec.IsVehicle ? !Catastrophic && Locations.Keys.Where(location => location != MechLocation.Turret).All(Intact)
        : Intact(MechLocation.Head) && Intact(MechLocation.CenterTorso);
    /// <summary>The share of top speed a vehicle keeps.</summary>
    internal float VehicleSpeedMultiplier => Immobilized ? 0 : Math.Max(0, 1 - MotiveLoss);
    private CombatStatus VehicleStatus => !Whole ? CombatStatus.Destroyed : CrewKilled || Ejected ? CombatStatus.Disabled
        : CrewStunned ? CombatStatus.Shutdown : CombatStatus.Active;

    internal void AdvanceVehicle(double delta)
    {
        if (CrewStunnedRemaining > 0) CrewStunnedRemaining = Math.Max(0, Math.Round(CrewStunnedRemaining - delta, 9));
    }

    /// <summary>Damage to one vehicle location: armour, then structure, with nothing carried on. Losing a hull location destroys the
    /// vehicle and the crew bails out; losing the turret takes its guns.</summary>
    private void ApplyVehicleDamage(MechLocation location, int damage)
    {
        if (!Locations.TryGetValue(location, out var part) || part.Structure == 0) return;
        var armor = Math.Min(damage, part.Armor); part.Armor -= armor; damage -= armor;
        var structure = Math.Min(damage, part.Structure); part.Structure -= structure;
        AbsorbedArmor += armor; AbsorbedStructure += structure;
        if (part.Structure == 0) { part.Armor = 0; if (location != MechLocation.Turret) AutoEject(); }
    }

    /// <summary>Slows or stops the vehicle; a loss of the whole speed immobilizes it.</summary>
    internal void LoseMotive(float share, bool immobilize)
    {
        MotiveLoss = Math.Min(1, MotiveLoss + share);
        if (immobilize || MotiveLoss >= 1 - 1e-6f) Immobilize();
    }
    internal void Immobilize()
    {
        Immobilized = true; MotiveLoss = 1;
        Moving = false; CurrentSpeed = AngularVelocity = 0; Route = Array.Empty<Vector2>();
    }
    internal void StunCrew()
    {
        CrewStunnedRemaining = Math.Max(CrewStunnedRemaining, CombatRules.CrewStunSeconds);
        Moving = TorsoTurning = false; CurrentSpeed = AngularVelocity = 0; CurrentTarget = CurrentRearTarget = null;
    }

    /// <summary>Applies one vehicle critical, returning its log text (null when it changes nothing). A destroyed weapon is the one
    /// <paramref name="pick"/> chooses among the location's working weapons.</summary>
    internal string? VehicleCriticalHit(MechLocation location, VehicleCritical critical, Func<int, int> pick)
    {
        var place = DraftCatalog.Abbreviation(location);
        switch (critical)
        {
            case VehicleCritical.WeaponDamaged:
                var working = Spec.Weapons.Where(item => item.Location == location && _equipment[item.Id] == ComponentCondition.Operational).ToArray();
                if (working.Length == 0) return null;
                var jammed = working[pick(working.Length)];
                _equipment[jammed.Id] = ComponentCondition.Damaged; _hits[jammed.Id] = 1;
                return $"Critical hit: {place} {jammed.Name} damaged";
            case VehicleCritical.Stabilizer:
                if (!Spec.Weapons.Any(item => item.Location == location)) return null;
                StabilizerHits[location] = StabilizerHits.GetValueOrDefault(location) + 1;
                return $"Critical hit: {place} stabilizer damaged";
            case VehicleCritical.WeaponDestroyed:
                var weapons = Spec.Weapons.Where(item => item.Location == location && _equipment[item.Id] != ComponentCondition.Destroyed).ToArray();
                if (weapons.Length == 0) return null;
                var weapon = weapons[pick(weapons.Length)];
                _equipment[weapon.Id] = ComponentCondition.Destroyed; _hits[weapon.Id] = Repairs.Levels(Spec, weapon.Id);
                return $"Critical hit: {place} {weapon.Name} destroyed";
            case VehicleCritical.DriverHit:
                if (Immobilized) return null;
                LoseMotive(CombatRules.DriverHitLoss, false);
                return Immobilized ? "Critical hit: driver hit · immobilized" : "Critical hit: driver hit · speed reduced";
            case VehicleCritical.SensorsHit:
                VehicleSensorHits++;
                return "Critical hit: sensors damaged";
            case VehicleCritical.CrewStunned:
                StunCrew();
                return $"Critical hit: crew stunned for {CombatRules.CrewStunSeconds:0} s";
            case VehicleCritical.CrewKilled:
                if (Ejected) return null;
                CrewKilled = true;
                return "Critical hit: crew killed";
            case VehicleCritical.AmmoExplosion:
                var bins = Spec.Ammo.Where(item => _equipment[item.Id] != ComponentCondition.Destroyed && Shots(item.Id) > 0).ToArray();
                if (bins.Length == 0) return null;
                foreach (var bin in Spec.Ammo)
                {
                    _equipment[bin.Id] = ComponentCondition.Destroyed;
                    var index = Array.FindIndex(_ammo, item => item.Id == bin.Id); _ammo[index] = _ammo[index] with { Shots = 0 };
                }
                Catastrophic = true; if (!Ejected) CrewKilled = true;
                return "Critical hit: ammunition explosion · vehicle destroyed";
            case VehicleCritical.FuelTank:
                Catastrophic = true; AutoEject();
                return "Critical hit: fuel tank ruptured · vehicle destroyed";
            case VehicleCritical.EngineHit:
                if (Immobilized) return null;
                Immobilize();
                return "Critical hit: engine hit · immobilized";
            case VehicleCritical.TurretJammed:
                if (!HasTurret || TurretJammed) return null;
                TurretJammed = true;
                return "Critical hit: turret jammed";
            case VehicleCritical.TurretBlownOff:
                if (!HasTurret) return null;
                Locations[MechLocation.Turret].Armor = 0; Locations[MechLocation.Turret].Structure = 0;
                return "Critical hit: turret blown off";
            default: throw new ArgumentOutOfRangeException(nameof(critical));
        }
    }

    /// <summary>A motive roll's total against its result, returning its log text or null when the roll does nothing.</summary>
    internal string? MotiveHit(int total)
    {
        if (Immobilized || total < CombatRules.MinorMotiveRoll) return null;
        if (total >= CombatRules.ImmobilizedMotiveRoll) { Immobilize(); return $"Motive hit ({total}) · immobilized"; }
        var (share, text) = total >= CombatRules.HeavyMotiveRoll ? (CombatRules.HeavyMotiveLoss, "heavy damage")
            : total >= CombatRules.ModerateMotiveRoll ? (CombatRules.ModerateMotiveLoss, "moderate damage") : (CombatRules.MinorMotiveLoss, "minor damage");
        LoseMotive(share, false);
        return Immobilized ? $"Motive hit ({total}) · immobilized" : $"Motive hit ({total}) · {text}";
    }
}

public sealed partial class CombatSimulation
{
    private const int VehicleSeedSalt = 0x68e31da4;
    private Random? _vehicleRandom;
    /// <summary>Vehicle criticals and motive rolls draw from their own stream, so battles without vehicles roll as they always have.</summary>
    private Random VehicleRandom => _vehicleRandom ??= new Random(unchecked(_seed ^ VehicleSeedSalt));
    /// <summary>Test hooks: the 2d6 critical table roll, the 2d6 motive roll, and whether a hit makes a motive roll or a lucky critical.</summary>
    internal Func<int>? VehicleCriticalRollOverride { get; set; }
    internal Func<int>? MotiveRollOverride { get; set; }
    internal Func<bool>? MotiveCheckOverride { get; set; }
    internal Func<bool>? LuckyCriticalOverride { get; set; }

    /// <summary>Units are placed on ground a BattleMech could stand on. A vehicle placed where its motive type cannot go (a tank in a
    /// deep river) moves to the nearest ground it can.</summary>
    internal void SettleVehicles(IEnumerable<CombatUnit> units)
    {
        foreach (var unit in units.Where(item => item.Spec.IsVehicle && !Terrain.Passable(item.Position, item.Mobility)))
            unit.Position = unit.Destination = unit.Post = Terrain.NearestPassable(unit.Position, unit.Mobility);
    }

    /// <summary>The location a shot from <paramref name="from"/> strikes on a vehicle, by the side it faces.</summary>
    private MechLocation RollVehicleLocation(CombatUnit target, Vector2 from) => CombatRules.VehicleHitLocation(
        _random.Next(1, 7) + _random.Next(1, 7), CombatRules.StruckSide(target.Facing, target.Position, from), target.HasTurret);

    /// <summary>A roll on the critical table after a vehicle location's structure was damaged and still stands.</summary>
    private void RollVehicleCriticals(CombatUnit target, MechLocation location, List<CombatCritical> log)
    {
        if (target.Intact(location) && target.Whole) StrikeVehicleCritical(target, location, log);
    }

    private void StrikeVehicleCritical(CombatUnit target, MechLocation location, List<CombatCritical> log)
    {
        if (CombatRules.VehicleCriticalFor(location, VehicleCriticalRollOverride?.Invoke() ?? VehicleRandom.Next(1, 7) + VehicleRandom.Next(1, 7))
            is not { } critical) return;
        if (target.VehicleCriticalHit(location, critical, count => CriticalSlotOverride?.Invoke(count) ?? VehicleRandom.Next(count)) is { } text)
            log.Add(new(location, critical.ToString(), text, Destroyed: critical is Mech.VehicleCritical.WeaponDestroyed or Mech.VehicleCritical.TurretBlownOff
                or Mech.VehicleCritical.AmmoExplosion or Mech.VehicleCritical.FuelTank));
    }

    /// <summary>What a damaging hit does to a vehicle beyond its damage: a motive roll at <see cref="CombatRules.MotiveHitChance"/>, and
    /// a critical in the location struck at <see cref="CombatRules.LuckyCriticalChance"/>.</summary>
    private void VehicleHitEffects(CombatUnit target, CombatShot shot, List<CombatCritical> log)
    {
        if (!target.Whole || target.Spec.Vehicle is not { } vehicle) return;
        if (MotiveCheckOverride?.Invoke() ?? VehicleRandom.NextDouble() < CombatRules.MotiveHitChance)
        {
            var side = CombatRules.StruckSide(target.Facing, target.Position, shot.From);
            var total = (MotiveRollOverride?.Invoke() ?? VehicleRandom.Next(1, 7) + VehicleRandom.Next(1, 7)) + CombatRules.MotiveModifier(vehicle.Motive)
                + (side == MechLocation.Rear ? CombatRules.MotiveRearModifier : side == MechLocation.Front ? 0 : CombatRules.MotiveSideModifier);
            if (target.MotiveHit(total) is { } text) log.Add(new(side, "Motive", text));
        }
        if (target.Whole && target.Intact(shot.Location) && (LuckyCriticalOverride?.Invoke() ?? VehicleRandom.NextDouble() < CombatRules.LuckyCriticalChance))
            StrikeVehicleCritical(target, shot.Location, log);
    }
}
