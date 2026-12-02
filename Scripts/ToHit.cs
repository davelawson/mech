using System.Globalization;

namespace Mech;

/// <summary>Everything a shot's target number is made of, in the order readouts list it. Everything after
/// <see cref="BaseAim"/> is the shot's penalty.</summary>
public enum ToHitSource
{
    Gunnery, Stress, BaseAim, Range, MinimumRange, Vegetation, IndirectFire, Heat, Interference, WeaponDamage, Sensors, Shoulder,
    ArmActuators, ShooterMovement, TargetMovement
}
public readonly record struct ToHitModifier(ToHitSource Source, double Value);

/// <summary>A shot's itemized target number, every source included even at zero, and the spotter of an indirect shot.</summary>
public sealed record ToHitCalculation(IReadOnlyList<ToHitModifier> Modifiers, CombatUnit? Spotter)
{
    public double TargetNumber => Modifiers.Sum(item => item.Value);
    public double Chance => CombatRules.RollChance(TargetNumber);
    public double this[ToHitSource source] => Modifiers[(int)source].Value;
}

/// <summary>A weapon's to-hit tooltip: what it aims at, the itemized lines, and the result or the reason there is no shot.</summary>
public sealed record ToHitReadout(string Title, string? Note, IReadOnlyList<(string Label, string Value)> Lines, string Result);

public static partial class CombatRules
{
    internal static readonly int ToHitSources = Enum.GetValues<ToHitSource>().Length;
    /// <summary>A shot has no range penalty at or inside this distance, or the weapon's minimum range when it has one.</summary>
    public const float PointBlankRange = 50;
    public const double MaxRangeModifier = 4, MaxMinimumRangeModifier = 3;
    /// <summary>The shooter's own movement: standing still, at its full walk and at its full run, scaling evenly between them.</summary>
    public const double StationaryAimModifier = -1, WalkingAimModifier = 1, RunningAimModifier = 2;
    /// <summary>Each this many km/h makes a target 1 harder to hit, up to the maximum.</summary>
    public const double TargetKmhPerModifier = 30, MaxTargetSpeedModifier = 5;
    /// <summary>The chance of meeting a target number. It follows the bell curve of 2d6: exactly the odds of rolling a whole target
    /// number or more, and the same quadratics between them, from certain at 2 to impossible at 13.</summary>
    public static double RollChance(double targetNumber) => targetNumber <= 2 ? 1 : targetNumber >= 13 ? 0
        : targetNumber >= 7 ? (13 - targetNumber) * (14 - targetNumber) / 72 : 1 - (targetNumber - 1) * (targetNumber - 2) / 72;
    /// <summary>How much harder a target is to hit for its actual speed over the ground, whatever its gait.</summary>
    public static double TargetSpeedModifier(double kmh) => Math.Min(kmh / TargetKmhPerModifier, MaxTargetSpeedModifier);
    /// <summary>The share of the range modifier a weapon family takes: lasers half, LRMs none, everything else all of it.</summary>
    public static double RangeModifierShare(WeaponFamily family) => family switch { WeaponFamily.Laser => .5, WeaponFamily.Lrm => 0, _ => 1 };
    /// <summary>Rises evenly from nothing at the weapon's minimum range, or at point-blank range without one, to its most at maximum range,
    /// scaled by the family's <see cref="RangeModifierShare"/>.</summary>
    public static double RangeModifier(CombatWeapon weapon, float distance)
    {
        var clear = weapon.MinimumRange > 0 ? weapon.MinimumRange : PointBlankRange;
        return RangeModifierShare(WeaponDefinitions.Of(weapon.Spec.Kind).Family) * MaxRangeModifier
            * Math.Clamp((distance - clear) / (weapon.MaximumRange - clear), 0, 1);
    }
    /// <summary>Rises evenly from nothing at the weapon's minimum range to its most at no distance at all.</summary>
    public static double MinimumRangeModifier(CombatWeapon weapon, float distance) => distance >= weapon.MinimumRange ? 0
        : MaxMinimumRangeModifier * (weapon.MinimumRange - distance) / weapon.MinimumRange;
    /// <summary>A modifier as players read it: signed, to at most one decimal.</summary>
    public static string ModifierText(double value) => value.ToString("+0.#;−0.#;+0", CultureInfo.InvariantCulture);
    /// <summary>A hit chance in whole percent, or "&lt;1%" for a smaller chance above zero.</summary>
    public static string ChanceText(double chance) => chance is > 0 and < .01 ? "<1%" : $"{chance:P0}";
}

public sealed partial class CombatUnit
{
    /// <summary>Exact km/h over the ground, reverse as positive; in flight, the jump's distance over its flight time.</summary>
    private float ExactGroundKmh => CombatRules.KmhPerMetrePerSecond
        * (Airborne ? JumpFrom.DistanceTo(JumpTo) / JumpDuration : Math.Abs(CurrentSpeed));
    /// <summary>The speed over the ground in whole km/h, for display.</summary>
    public int GroundKmh => (int)MathF.Round(ExactGroundKmh, MidpointRounding.AwayFromZero);
    /// <summary>The target number this mech's movement adds to shots at it.</summary>
    public double TargetMovementModifier => CombatRules.TargetSpeedModifier(ExactGroundKmh) + (Airborne ? CombatRules.JumpTargetModifier : 0);
    /// <summary>The target number this mech's movement adds to its own shots. Its speed is measured against its full walk and run
    /// after damage, heat and the ground's <paramref name="groundSpeed"/> factor, so a full walk or run always costs the same.
    /// Reversing at a full walk aims as badly as running.</summary>
    public double ShooterMovementModifier(float groundSpeed)
    {
        if (Airborne) return CombatRules.JumpToHitModifier;
        if (!Moving) return CombatRules.StationaryAimModifier;
        double speed = Math.Abs(CurrentSpeed), walk = CurrentWalkingSpeed * groundSpeed, run = CurrentRunningSpeed * groundSpeed;
        if (speed >= run) return CombatRules.RunningAimModifier;
        if (Gait == Gait.Reverse) return CombatRules.RunningAimModifier * Math.Min(speed / walk, 1);
        return speed <= walk ? CombatRules.WalkingAimModifier * speed / walk
            : CombatRules.WalkingAimModifier + (CombatRules.RunningAimModifier - CombatRules.WalkingAimModifier) * (speed - walk) / (run - walk);
    }
}

public sealed partial class CombatSimulation
{
    /// <summary>Fills in each source's part of the target number, indexed by <see cref="ToHitSource"/>. The hit roll, the ammo
    /// economy's penalty and the to-hit tooltip all read these.</summary>
    private static void ItemizeToHit(CombatUnit attacker, CombatUnit target, CombatWeapon weapon, int vegetation, int indirect, float groundSpeed,
        Span<double> values)
    {
        var distance = attacker.Position.DistanceTo(target.Position);
        values[(int)ToHitSource.Gunnery] = attacker.Warrior.Gunnery;
        values[(int)ToHitSource.Stress] = attacker.StressPenalty;
        values[(int)ToHitSource.BaseAim] = CombatRules.AimModifier;
        values[(int)ToHitSource.Range] = CombatRules.RangeModifier(weapon, distance);
        values[(int)ToHitSource.MinimumRange] = CombatRules.MinimumRangeModifier(weapon, distance);
        values[(int)ToHitSource.Vegetation] = vegetation;
        values[(int)ToHitSource.IndirectFire] = indirect;
        values[(int)ToHitSource.Heat] = attacker.HeatAimModifier;
        values[(int)ToHitSource.Interference] = attacker.InterferenceAimModifier;
        values[(int)ToHitSource.WeaponDamage] = attacker.WeaponDamageAimModifier(weapon);
        values[(int)ToHitSource.Sensors] = attacker.SensorsAimModifier;
        values[(int)ToHitSource.Shoulder] = attacker.ShoulderAimModifier(weapon);
        values[(int)ToHitSource.ArmActuators] = attacker.ArmActuatorAimModifier(weapon);
        values[(int)ToHitSource.ShooterMovement] = attacker.ShooterMovementModifier(groundSpeed);
        values[(int)ToHitSource.TargetMovement] = target.TargetMovementModifier;
    }
    /// <summary>The terrain's speed factor under a mech moving on the ground. Any other mech's aim does not depend on it.</summary>
    private float GroundSpeedFactor(CombatUnit unit) => unit.Moving && !unit.Airborne ? Terrain.SpeedFactor(unit.Position) : 1;
    public static double HitChance(CombatUnit attacker, CombatUnit target, CombatWeapon weapon, int terrainModifier = 0, float groundSpeed = 1)
    {
        var distance = attacker.Position.DistanceTo(target.Position);
        if (distance > weapon.MaximumRange || !attacker.WeaponUsable(weapon) || !CombatRules.InFiringArc(attacker, target, weapon)) return 0;
        Span<double> values = stackalloc double[CombatRules.ToHitSources];
        ItemizeToHit(attacker, target, weapon, terrainModifier, 0, groundSpeed, values);
        return CombatRules.RollChance(Sum(values));
    }
    /// <summary>The target-number modifiers beyond gunnery and the base aim: range, minimum range, terrain, heat,
    /// interference, critical damage, and both sides' movement or jumping.</summary>
    public static double PenaltyModifier(CombatUnit attacker, CombatUnit target, CombatWeapon weapon, int terrainModifier = 0, float groundSpeed = 1)
    {
        Span<double> values = stackalloc double[CombatRules.ToHitSources];
        ItemizeToHit(attacker, target, weapon, terrainModifier, 0, groundSpeed, values);
        return Sum(values[((int)ToHitSource.BaseAim + 1)..]);
    }
    private static double Sum(ReadOnlySpan<double> values)
    {
        var total = 0d;
        foreach (var value in values) total += value;
        return total;
    }

    /// <summary>The itemized target number of a shot, or null when <see cref="ShotObstacle"/> rules the shot out.</summary>
    public ToHitCalculation? ToHit(CombatUnit attacker, CombatUnit target, CombatWeapon weapon)
    {
        if (ShotObstacle(attacker, target, weapon) is not null || ShotTerrain(attacker, target, weapon) is not { } terrain) return null;
        var values = new double[CombatRules.ToHitSources];
        ItemizeToHit(attacker, target, weapon, terrain.Vegetation, terrain.Spotter is null ? 0 : CombatRules.IndirectFireModifier,
            GroundSpeedFactor(attacker), values);
        return new(values.Select((value, i) => new ToHitModifier((ToHitSource)i, value)).ToArray(), terrain.Spotter);
    }
    /// <summary>The nearest detected enemy, which readouts aim at while the mech has no target; null with none detected.</summary>
    public CombatUnit? AimPreview(CombatUnit unit) =>
        Units.Where(item => item.Side != unit.Side && !item.Defeated && Detected(unit.Side, item.Id))
            .OrderBy(item => item.Position.DistanceSquaredTo(unit.Position)).FirstOrDefault();
    /// <summary>A weapon's to-hit tooltip against its current target, or against the aim preview while it has none.</summary>
    public ToHitReadout ReadToHit(CombatUnit unit, CombatWeapon weapon)
    {
        var name = weapon.Spec.Name + (weapon.Spec.Rear ? " (rear)" : "");
        var current = unit.Defeated ? null : weapon.Spec.Rear ? SelectRearTarget(unit) : SelectAimTarget(unit);
        var target = unit.Defeated ? null : current ?? SelectAimTarget(unit) ?? AimPreview(unit);
        if (target is null) return new(name, null, [], WeaponStatus(unit, weapon, null));
        var title = $"{name} → {target.Spec.Chassis} · {unit.Position.DistanceTo(target.Position):0} m";
        var note = current is null ? "Aim preview" : null;
        if (ToHit(unit, target, weapon) is not { } shot) return new(title, note, [], ShotObstacle(unit, target, weapon)!);
        // Each line is rounded on its own, so together they can differ from the exact total by a little.
        var lines = shot.Modifiers.Where(item => CombatRules.ModifierText(item.Value) != "+0" || item.Source is ToHitSource.Gunnery or ToHitSource.BaseAim or ToHitSource.Range)
            .Select(item => (ToHitLabel(unit, target, weapon, item, shot.Spotter),
                item.Source == ToHitSource.Gunnery ? $"{item.Value}" : CombatRules.ModifierText(item.Value)))
            .ToArray();
        var perMissile = WeaponDefinitions.Of(weapon.Spec.Kind).FiresSalvo ? " per missile" : "";
        return new(title, note, lines, FormattableString.Invariant($"Needs {shot.TargetNumber:0.#} = ")
            + (shot.Chance == 0 ? "cannot hit" : CombatRules.ChanceText(shot.Chance) + perMissile));
    }
    private string ToHitLabel(CombatUnit unit, CombatUnit target, CombatWeapon weapon, ToHitModifier modifier, CombatUnit? spotter)
    {
        static string Movement(CombatUnit mech) => mech.Airborne ? "jumping" : mech.Gait switch
        { Gait.Running => "running", Gait.Reverse => "reversing", _ => "walking" };
        return modifier.Source switch
        {
            ToHitSource.Gunnery => $"Gunnery ({WarriorSkills.Descriptor(unit.Warrior.Gunnery)})",
            ToHitSource.Stress => $"MechWarrior {unit.Stress.ToString().ToLowerInvariant()}",
            ToHitSource.BaseAim => "Base aim",
            ToHitSource.Range => $"Range {unit.Position.DistanceTo(target.Position):0} m (to {weapon.MaximumRange:0} m)",
            ToHitSource.MinimumRange => $"Inside minimum range ({weapon.MinimumRange:0} m)",
            ToHitSource.Vegetation => spotter is null ? "Vegetation" : "Vegetation (spotter's line)",
            ToHitSource.IndirectFire => $"Indirect fire (spotted by {SlotLabel(spotter!)})",
            ToHitSource.Heat => $"Heat ({unit.HeatBand.ToLowerInvariant()})",
            ToHitSource.Interference => "Electro-interference",
            ToHitSource.WeaponDamage => "Weapon damaged",
            ToHitSource.Sensors => "Sensors damaged",
            ToHitSource.Shoulder => "Shoulder damaged",
            ToHitSource.ArmActuators => "Arm actuators damaged",
            ToHitSource.ShooterMovement => unit.Airborne ? "Shooter jumping" : !unit.Moving ? "Shooter stationary"
                : $"Shooter {(unit.Gait == Gait.Reverse ? "reversing" : "moving")} ({unit.GroundKmh} km/h)",
            ToHitSource.TargetMovement => $"Target {Movement(target)} ({target.GroundKmh} km/h)",
            _ => throw new ArgumentOutOfRangeException(nameof(modifier))
        };
    }
}
