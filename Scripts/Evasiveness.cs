using Godot;

namespace Mech;

/// <summary>Evasiveness: how hard a target's recent movement makes it to hit. See docs/evasiveness.md.</summary>
public static partial class CombatRules
{
    /// <summary>Each mech samples its movement this often: every second simulation step.</summary>
    public const int EvasivenessSampleSteps = 2;
    /// <summary>The samples kept: 5 seconds' worth, which is also how far ahead each one predicts.</summary>
    public const int EvasivenessSamples = 50;
    public const double EvasivenessSampleSeconds = EvasivenessSampleSteps * StepSeconds;
    public const double EvasivenessWindowSeconds = EvasivenessSamples * EvasivenessSampleSeconds;
    /// <summary>The average speed at which speed evasiveness peaks, and the speed whose 5-second distance peaks jank evasiveness.</summary>
    public const double EvasivenessReferenceKmh = 150;
    public const double MaxSpeedEvasiveness = 3, MaxJankEvasiveness = 3;
    /// <summary>Added to an airborne target's jank evasiveness, before the clamp.</summary>
    public const double AirborneEvasiveness = 1;
    /// <summary>The distance covered in the window at the reference speed: 208.3 m.</summary>
    public const double ReferenceJank = EvasivenessReferenceKmh / KmhPerMetrePerSecond * EvasivenessWindowSeconds;
    public static double SpeedEvasiveness(double averageKmh) =>
        Math.Clamp(MaxSpeedEvasiveness * averageKmh / EvasivenessReferenceKmh, 0, MaxSpeedEvasiveness);
    public static double JankEvasiveness(double jank, bool airborne) =>
        Math.Clamp(MaxJankEvasiveness * jank / ReferenceJank + (airborne ? AirborneEvasiveness : 0), 0, MaxJankEvasiveness);
    /// <summary>A value as the battlefield's icons show it: whole points, rounded to the nearest.</summary>
    public static int EvasivenessIcons(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}

public sealed partial class CombatUnit
{
    /// <summary>The speeds of the last <see cref="CombatRules.EvasivenessSamples"/> samples in metres per second, and the
    /// position each predicted for 5 seconds later, as rings whose next slot holds the oldest sample.</summary>
    private float[]? _sampledSpeeds;
    private Vector2[]? _predictions;
    private int _nextSample;
    /// <summary>Speed evasiveness (EVS) as of the last sample.</summary>
    public double SpeedEvasiveness { get; internal set; }
    /// <summary>Jank evasiveness (EVJ), the airborne point included, as of the last sample.</summary>
    public double JankEvasiveness { get; internal set; }
    /// <summary>Evasiveness (EV): what this mech's movement adds to the target number of every shot at it.</summary>
    public double Evasiveness => SpeedEvasiveness + JankEvasiveness;
    /// <summary>How far this mech is from where the sample 5 seconds ago predicted, in metres.</summary>
    internal float Jank { get; private set; }

    /// <summary>Ground speed in metres per second, reverse as positive; in flight, the jump's distance over its flight time.</summary>
    internal float ExactGroundSpeed => Airborne ? JumpFrom.DistanceTo(JumpTo) / JumpDuration : Math.Abs(CurrentSpeed);
    /// <summary>Speed along the heading: the legs' facing, backward in reverse; in flight, toward the landing point.</summary>
    private Vector2 Velocity => Airborne ? (JumpTo - JumpFrom).Normalized() * ExactGroundSpeed : Facing.Normalized() * CurrentSpeed;

    /// <summary>Records one sample and recalculates EVS and EVJ. A mech's first sample fills the history with it standing
    /// still where it is.</summary>
    internal void SampleEvasiveness()
    {
        if (_sampledSpeeds is null || _predictions is null)
        {
            _sampledSpeeds = new float[CombatRules.EvasivenessSamples];
            _predictions = Enumerable.Repeat(Position, CombatRules.EvasivenessSamples).ToArray();
            _nextSample = 0;
        }
        Jank = Position.DistanceTo(_predictions[_nextSample]);
        _sampledSpeeds[_nextSample] = ExactGroundSpeed;
        _predictions[_nextSample] = Position + Velocity * (float)CombatRules.EvasivenessWindowSeconds;
        _nextSample = (_nextSample + 1) % CombatRules.EvasivenessSamples;
        var average = _sampledSpeeds.Sum(speed => (double)speed) / CombatRules.EvasivenessSamples;
        SpeedEvasiveness = CombatRules.SpeedEvasiveness(average * CombatRules.KmhPerMetrePerSecond);
        JankEvasiveness = CombatRules.JankEvasiveness(Jank, Airborne);
    }
    /// <summary>Forgets the samples, so the next one starts a fresh history.</summary>
    internal void ResetEvasiveness()
    {
        _sampledSpeeds = null; _predictions = null; SpeedEvasiveness = JankEvasiveness = 0; Jank = 0;
    }
}

public sealed partial class CombatSimulation
{
    private int _evasivenessSteps;
    /// <summary>Samples every mech on the battlefield every <see cref="CombatRules.EvasivenessSampleSteps"/> steps, after
    /// movement and before firing. A mech off the field keeps no history.</summary>
    private void SampleEvasiveness()
    {
        if (_evasivenessSteps++ % CombatRules.EvasivenessSampleSteps != 0) return;
        foreach (var unit in Units)
            if (unit.OffField) unit.ResetEvasiveness(); else unit.SampleEvasiveness();
    }
}
