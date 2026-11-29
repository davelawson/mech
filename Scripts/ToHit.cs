namespace Mech;

/// <summary>Everything a shot's target number is made of, in the order readouts list it. Everything after
/// <see cref="BaseAim"/> is the shot's penalty.</summary>
public enum ToHitSource
{
    Gunnery, Stress, BaseAim, Range, MinimumRange, Vegetation, IndirectFire, Heat, Interference, WeaponDamage, Sensors, Shoulder,
    ArmActuators, ShooterMovement, TargetMovement
}
public readonly record struct ToHitModifier(ToHitSource Source, int Value);

/// <summary>A shot's itemized target number, every source included even at zero, and the spotter of an indirect shot.</summary>
public sealed record ToHitCalculation(IReadOnlyList<ToHitModifier> Modifiers, CombatUnit? Spotter)
{
    public int TargetNumber => Modifiers.Sum(item => item.Value);
    public double Chance => CombatRules.RollChance(TargetNumber);
    public int this[ToHitSource source] => Modifiers[(int)source].Value;
}

/// <summary>A weapon's to-hit tooltip: what it aims at, the itemized lines, and the result or the reason there is no shot.</summary>
public sealed record ToHitReadout(string Title, string? Note, IReadOnlyList<(string Label, string Value)> Lines, string Result);

public static partial class CombatRules
{
    internal static readonly int ToHitSources = Enum.GetValues<ToHitSource>().Length;
    /// <summary>The exact chance of rolling the target number or more on 2d6.</summary>
    public static double RollChance(int targetNumber)
    {
        var successes = 0;
        for (var a = 1; a <= 6; a++) for (var b = 1; b <= 6; b++) if (a + b >= targetNumber) successes++;
        return successes / 36.0;
    }
    /// <summary>How much harder a target is to hit for its actual speed over the ground, in whole km/h, whatever its gait.
    /// The steps fall between chassis' full walks and runs, which are multiples of 10 km/h.</summary>
    public static int TargetSpeedModifier(int kmh) => kmh switch { < 25 => 0, < 45 => 1, < 65 => 2, < 95 => 3, _ => 4 };
}

public sealed partial class CombatUnit
{
    /// <summary>Whole km/h over the ground, reverse shown as positive; in flight, the jump's distance over its flight time.</summary>
    public int GroundKmh => (int)MathF.Round(CombatRules.KmhPerMetrePerSecond
        * (Airborne ? JumpFrom.DistanceTo(JumpTo) / JumpDuration : Math.Abs(CurrentSpeed)), MidpointRounding.AwayFromZero);
    /// <summary>The target number this mech's movement adds to shots at it.</summary>
    public int TargetMovementModifier => CombatRules.TargetSpeedModifier(GroundKmh) + (Airborne ? CombatRules.JumpTargetModifier : 0);
}

public sealed partial class CombatSimulation
{
    /// <summary>Fills in each source's part of the target number, indexed by <see cref="ToHitSource"/>. The hit roll, the ammo
    /// economy's penalty and the to-hit tooltip all read these.</summary>
    private static void ItemizeToHit(CombatUnit attacker, CombatUnit target, CombatWeapon weapon, int vegetation, int indirect, Span<int> values)
    {
        var distance = attacker.Position.DistanceTo(target.Position);
        values[(int)ToHitSource.Gunnery] = attacker.Warrior.Gunnery;
        values[(int)ToHitSource.Stress] = attacker.StressPenalty;
        values[(int)ToHitSource.BaseAim] = CombatRules.AimModifier;
        values[(int)ToHitSource.Range] = distance <= weapon.ShortRange ? 0 : distance <= weapon.MediumRange ? 2 : 4;
        values[(int)ToHitSource.MinimumRange] = distance < weapon.MinimumRange
            ? (int)Math.Ceiling((weapon.MinimumRange - distance) / CombatRules.WeaponRangeScale) : 0;
        values[(int)ToHitSource.Vegetation] = vegetation;
        values[(int)ToHitSource.IndirectFire] = indirect;
        values[(int)ToHitSource.Heat] = attacker.HeatAimModifier;
        values[(int)ToHitSource.Interference] = attacker.InterferenceAimModifier;
        values[(int)ToHitSource.WeaponDamage] = attacker.WeaponDamageAimModifier(weapon);
        values[(int)ToHitSource.Sensors] = attacker.SensorsAimModifier;
        values[(int)ToHitSource.Shoulder] = attacker.ShoulderAimModifier(weapon);
        values[(int)ToHitSource.ArmActuators] = attacker.ArmActuatorAimModifier(weapon);
        // The attacker's gait spoils its aim, reversing as badly as running, and jumping in its place. A target counts by speed.
        values[(int)ToHitSource.ShooterMovement] = attacker.Airborne ? CombatRules.JumpToHitModifier
            : attacker.Moving ? attacker.Gait is Gait.Running or Gait.Reverse ? 2 : 1 : 0;
        values[(int)ToHitSource.TargetMovement] = target.TargetMovementModifier;
    }
    public static double HitChance(CombatUnit attacker, CombatUnit target, CombatWeapon weapon, int terrainModifier = 0)
    {
        var distance = attacker.Position.DistanceTo(target.Position);
        if (distance > weapon.LongRange || !attacker.WeaponUsable(weapon) || !CombatRules.InFiringArc(attacker, target, weapon)) return 0;
        Span<int> values = stackalloc int[CombatRules.ToHitSources];
        ItemizeToHit(attacker, target, weapon, terrainModifier, 0, values);
        return CombatRules.RollChance(Sum(values));
    }
    /// <summary>The target-number modifiers beyond gunnery and the base aim: range band, minimum range, terrain, heat,
    /// interference, critical damage, and both sides' movement or jumping.</summary>
    public static int PenaltyModifier(CombatUnit attacker, CombatUnit target, CombatWeapon weapon, int terrainModifier = 0)
    {
        Span<int> values = stackalloc int[CombatRules.ToHitSources];
        ItemizeToHit(attacker, target, weapon, terrainModifier, 0, values);
        return Sum(values[((int)ToHitSource.BaseAim + 1)..]);
    }
    private static int Sum(ReadOnlySpan<int> values)
    {
        var total = 0;
        foreach (var value in values) total += value;
        return total;
    }

    /// <summary>The itemized target number of a shot, or null when <see cref="ShotObstacle"/> rules the shot out.</summary>
    public ToHitCalculation? ToHit(CombatUnit attacker, CombatUnit target, CombatWeapon weapon)
    {
        if (ShotObstacle(attacker, target, weapon) is not null || ShotTerrain(attacker, target, weapon) is not { } terrain) return null;
        var values = new int[CombatRules.ToHitSources];
        ItemizeToHit(attacker, target, weapon, terrain.Vegetation, terrain.Spotter is null ? 0 : CombatRules.IndirectFireModifier, values);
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
        var lines = shot.Modifiers.Where(item => item.Value != 0 || item.Source is ToHitSource.Gunnery or ToHitSource.BaseAim or ToHitSource.Range)
            .Select(item => (ToHitLabel(unit, target, weapon, item, shot.Spotter), item.Source == ToHitSource.Gunnery ? $"{item.Value}" : $"{item.Value:+0;-0;+0}"))
            .ToArray();
        var perMissile = WeaponDefinitions.Of(weapon.Spec.Kind).FiresSalvo ? " per missile" : "";
        return new(title, note, lines, $"Needs {shot.TargetNumber}+ on 2d6 = " + (shot.Chance == 0 ? "cannot hit" : $"{shot.Chance:P0}{perMissile}"));
    }
    private string ToHitLabel(CombatUnit unit, CombatUnit target, CombatWeapon weapon, ToHitModifier modifier, CombatUnit? spotter)
    {
        static string Movement(CombatUnit mech) => mech.Airborne ? "jumping" : mech.Gait switch
        { Gait.Running => "running", Gait.Reverse => "reversing", _ => "walking" };
        return modifier.Source switch
        {
            ToHitSource.Gunnery => $"Gunnery ({WarriorSkills.Descriptor(modifier.Value)})",
            ToHitSource.Stress => $"MechWarrior {unit.Stress.ToString().ToLowerInvariant()}",
            ToHitSource.BaseAim => "Base aim",
            ToHitSource.Range => modifier.Value == 0 ? $"Short range (to {weapon.ShortRange:0} m)"
                : modifier.Value == 2 ? $"Medium range (to {weapon.MediumRange:0} m)" : $"Long range (to {weapon.LongRange:0} m)",
            ToHitSource.MinimumRange => $"Inside minimum range ({weapon.MinimumRange:0} m)",
            ToHitSource.Vegetation => spotter is null ? "Vegetation" : "Vegetation (spotter's line)",
            ToHitSource.IndirectFire => $"Indirect fire (spotted by {SlotLabel(spotter!)})",
            ToHitSource.Heat => $"Heat ({unit.HeatBand.ToLowerInvariant()})",
            ToHitSource.Interference => "Electro-interference",
            ToHitSource.WeaponDamage => "Weapon damaged",
            ToHitSource.Sensors => "Sensors damaged",
            ToHitSource.Shoulder => "Shoulder damaged",
            ToHitSource.ArmActuators => "Arm actuators damaged",
            ToHitSource.ShooterMovement => $"Shooter {Movement(unit)}",
            ToHitSource.TargetMovement => $"Target {Movement(target)} ({target.GroundKmh} km/h)",
            _ => throw new ArgumentOutOfRangeException(nameof(modifier))
        };
    }
}
