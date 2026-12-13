namespace Mech;

/// <summary>Detection signature: how far a target can be detected from, as a share of the range its tonnage and the observer's
/// Sensors give. See docs/combat/targeting.md and docs/tuning/space.md.</summary>
public static partial class CombatRules
{
    /// <summary>A stationary target's movement factor.</summary>
    public const float StillSignature = 2 / 3f;
    /// <summary>The movement factor at <see cref="SignatureReferenceKmh"/> or faster.</summary>
    public const float FullSpeedSignature = 1.5f;
    /// <summary>The ground speed at which the movement factor peaks.</summary>
    public const float SignatureReferenceKmh = 100;
    /// <summary>The movement factor is multiplied by this while airborne.</summary>
    public const float JumpingSignature = 2;
    /// <summary>The heat factor: ×1 at no heat, ×3 at shutdown heat, capped there.</summary>
    public const float MaxHeatSignature = 3;
    public const float LightVegetationSignature = 2 / 3f, HeavyVegetationSignature = 1 / 3f;

    /// <summary>The movement factor: ⅔ standing still, rising evenly to 1.5 at 100 km/h or more; doubled while jumping.</summary>
    public static float MovementSignature(float speedKmh, bool airborne) =>
        (StillSignature + (FullSpeedSignature - StillSignature) * Math.Clamp(speedKmh / SignatureReferenceKmh, 0, 1)) * (airborne ? JumpingSignature : 1);
    /// <summary>The heat factor: 1 + heat ÷ 30, from ×1 at no heat to ×3 at 60 and above.</summary>
    public static float HeatSignature(double heat) =>
        1 + (MaxHeatSignature - 1) * (float)Math.Clamp(heat / ShutdownHeat, 0, 1);
    /// <summary>The vegetation factor: trees around a target hide it, but not while it is in the air.</summary>
    public static float VegetationSignature(VegetationLevel vegetation, bool airborne) => airborne ? 1 : vegetation switch
    {
        VegetationLevel.Heavy => HeavyVegetationSignature,
        VegetationLevel.Light => LightVegetationSignature,
        _ => 1,
    };
    /// <summary>Seconds an observer must keep a target in range and in sight before it detects it: one per level by which the
    /// target's effective Sensors rating beats the observer's (lower is better), none otherwise.</summary>
    public static double DetectionDelay(int observerSensors, int targetSensors) => Math.Max(0, observerSensors - targetSensors);
    /// <summary>A wreck, destroyed or disabled, has no Sensors skill at all, so it is never delayed.</summary>
    public static double DetectionDelay(CombatUnit observer, CombatUnit target) =>
        target.Status is CombatStatus.Destroyed or CombatStatus.Disabled ? 0 : DetectionDelay(observer.Sensors, target.Sensors);
}

/// <summary>The three factors of a target's detection signature, and their product.</summary>
public readonly record struct DetectionSignature(float Vegetation, float Movement, float Heat)
{
    public float Total => Vegetation * Movement * Heat;
}

public sealed partial class CombatUnit
{
    /// <summary>Ground speed in km/h as evasiveness measures it: reverse counts, and in flight it is the jump's speed.</summary>
    public float GroundSpeedKmh => ExactGroundSpeed * CombatRules.KmhPerMetrePerSecond;
}

public sealed partial class CombatSimulation
{
    /// <summary>When each observer began keeping each target in range and in sight, and whether its delay has passed since, by
    /// observer and target id.</summary>
    private readonly Dictionary<(string Observer, string Target), (double Since, bool Seen)> _observing = [];

    /// <summary>A mech's detection signature as it stands now.</summary>
    public DetectionSignature Signature(CombatUnit unit) => new(CombatRules.VegetationSignature(Vegetation(unit), unit.Airborne),
        CombatRules.MovementSignature(unit.GroundSpeedKmh, unit.Airborne), CombatRules.HeatSignature(unit.Heat));
    /// <summary>What a side can tell of a detected target's signature: all of it at Detailed contact; otherwise only its movement factor,
    /// its speed and any jump being plain to see.</summary>
    public float VisibleSignature(CombatSide side, CombatUnit target) =>
        Signature(target) is var signature && DetailsVisible(side, target.Id) ? signature.Total : signature.Movement;
    /// <summary>How far the observer identifies the target from now: its Sensors and sensor damage, the target's tonnage and signature.</summary>
    public float DetectionRadius(CombatUnit observer, CombatUnit target) => CombatRules.DetectionRadius(observer, target) * Signature(target).Total;

    /// <summary>Updates every side's contacts. Each active observer that has kept a target within its detection radius, with clear sight,
    /// for its detection delay contributes; a side's contact is the best any of them gives. Breaking range or sight restarts the delay;
    /// a delay that grows afterwards, from stress, does not.</summary>
    internal void RefreshDetection()
    {
        var observing = new HashSet<(string, string)>();
        foreach (var side in Enum.GetValues<CombatSide>())
        {
            var observers = Units.Where(item => item.Side == side && item.Active).ToArray();
            foreach (var target in Units.Where(item => item.Side != side))
            {
                var level = ContactLevel.Lost;
                var signature = target.OffField ? 0 : Signature(target).Total;
                CombatUnit? spotter = null;
                foreach (var observer in target.OffField ? [] : observers)
                {
                    var radius = CombatRules.DetectionRadius(observer, target) * signature;
                    var distance = observer.Position.DistanceSquaredTo(target.Position);
                    if (distance > radius * radius || !Sight(observer, target)) continue;
                    var key = (observer.Id, target.Id);
                    observing.Add(key);
                    if (!_observing.TryGetValue(key, out var observation)) observation = (Elapsed, false);
                    if (!observation.Seen && Elapsed - observation.Since + 1e-6 >= CombatRules.DetectionDelay(observer, target)) observation.Seen = true;
                    _observing[key] = observation;
                    if (!observation.Seen) continue;
                    // Only observers that have independently completed their detection delay contribute.
                    var fused = spotter is not null && observer.Systems.SensorFusion;
                    if (spotter is null || distance < spotter.Position.DistanceSquaredTo(target.Position)) spotter = observer;
                    if (fused || distance <= radius * radius * .25f) level = ContactLevel.Detailed;
                    else if (level == ContactLevel.Lost) level = ContactLevel.Identified;
                }
                if (!_contacts[side].TryGetValue(target.Id, out var contact))
                {
                    if (level == ContactLevel.Lost) continue;
                    // A first sighting: the closest of the mechs that see it now is the one that spotted it.
                    contact = new CombatContact(target.Id) { SpottedBy = spotter?.Id };
                    _contacts[side].Add(target.Id, contact);
                }
                contact.Level = level;
                if (contact.Detected) { contact.LastKnownPosition = target.Position; contact.LastSeenAt = Elapsed; }
            }
        }
        foreach (var key in _observing.Keys.Where(key => !observing.Contains(key)).ToArray()) _observing.Remove(key);
    }

    /// <summary>The observer itself identifies the target, as of the last refresh: within its detection radius, with clear sight, for
    /// at least its detection delay.</summary>
    internal bool Identifies(CombatUnit observer, CombatUnit target) => _observing.TryGetValue((observer.Id, target.Id), out var observation) && observation.Seen;
}
