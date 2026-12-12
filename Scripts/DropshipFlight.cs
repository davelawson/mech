using Godot;

namespace Mech;

/// <summary>Where a lance's DropShip is drawn over its run (see <see cref="DropshipRun"/>): in fast along a glide path from beyond the
/// company's edge, braking to a hover over the middle of the lance's landing points, then turning about, climbing and flying back out. It
/// keeps <see cref="Clearance"/> above the highest ground, rock or building under its hull wherever it flies, and is drawn only while
/// its whole hull is inside the arena. Presentation only: the battle depends on the run's times, never on this path.</summary>
public sealed class DropshipFlight
{
    /// <summary>Metres between the model's base (its retracted gear) and the highest top under its footprint.</summary>
    public const float Clearance = 40;
    /// <summary>The glide path rises this many metres per metre back along it, over the hover point and over every top it passes.</summary>
    public const float GlideSlope = .25f;
    /// <summary>It climbs this high as it turns about to leave.</summary>
    public const float DepartureClimb = 60;
    /// <summary>The farthest its hull reaches from its centre across the ground, whichever way it faces: half its wingspan.</summary>
    public const float HullReach = 55;
    /// <summary>The footprint sampled under the hull: half its length along the path and half its span across it.</summary>
    private const float SampleSpacing = 30, FootprintAlong = 45, FootprintAcross = 55;
    private readonly float[] _floors;
    public DropshipRun Run { get; }

    /// <summary>Where it is, how high its base flies, which way its nose points, how far its bomb bay doors are open, whether it is
    /// drawn (only while its run lasts and its whole hull is inside the arena), and how hard its drive and lift thrusters fire, 0 to 1.</summary>
    public readonly record struct Pose(Vector2 Position, float Height, Vector2 Facing, float Doors, bool Visible, float Drive = 0, float Lift = 0);

    public DropshipFlight(DropshipRun run, BattlefieldTerrain terrain)
    {
        Run = run;
        var across = new Vector2(-run.Heading.Y, run.Heading.X);
        _floors = new float[(int)Math.Ceiling(CombatRules.DropshipApproachDistance / SampleSpacing) + 1];
        for (var i = 0; i < _floors.Length; i++)
        {
            var centre = run.Hover - run.Heading * (i * SampleSpacing);
            var top = float.MinValue;
            for (var a = -3; a <= 3; a++)
                for (var c = -2; c <= 2; c++)
                    top = Math.Max(top, terrain.ObstacleTop(centre + run.Heading * (a * FootprintAlong / 3) + across * (c * FootprintAcross / 2)));
            _floors[i] = top + Clearance;
        }
    }

    /// <summary>The base's height <paramref name="back"/> metres back along the path from the hover point: the glide path down to the
    /// hover point, raised wherever a top on the way needs more, climbing to each such top and descending past it no steeper than the
    /// glide path.</summary>
    public float Height(float back)
    {
        var height = _floors[0] + GlideSlope * back;
        // Each floor holds over the whole footprint it was sampled across.
        for (var i = 0; i < _floors.Length; i++) height = Math.Max(height, _floors[i] - GlideSlope * Math.Max(0, Math.Abs(back - i * SampleSpacing) - FootprintAlong));
        return height;
    }

    public Pose At(double clock)
    {
        var run = Run; var heading = run.Heading;
        if (clock < run.Start || clock >= run.Gone) return new(run.Hover, Height(0), heading, 0, false);
        var pose = Flying(clock);
        // Nothing is drawn beyond the arena's edge, so it appears only once its whole hull has crossed it.
        return pose with { Visible = Math.Max(Math.Abs(pose.Position.X), Math.Abs(pose.Position.Y)) <= CombatRules.ArenaHalfSize - HullReach };
    }

    private Pose Flying(double clock)
    {
        var run = Run; var heading = run.Heading;
        // Opening as it brakes, open over the hover, closing as it turns.
        var doors = (float)(Math.Clamp((clock - run.Arrives) / CombatRules.DropshipDoorSeconds + 1, 0, 1)
            - Math.Clamp((clock - run.Departs) / CombatRules.DropshipDoorSeconds, 0, 1));
        if (clock < run.Arrives)
        {
            // Full speed, then braking evenly to a stop over the hover point.
            var flown = (float)(clock - run.Start) * CombatRules.DropshipApproachSpeed;
            // Braking takes twice as long as the braking distance at full speed would.
            var braking = (float)(run.Arrives - clock) * CombatRules.DropshipApproachSpeed / (2 * CombatRules.DropshipBrakingDistance);
            if (flown < CombatRules.DropshipApproachDistance - CombatRules.DropshipBrakingDistance)
            {
                var cruising = CombatRules.DropshipApproachDistance - flown;
                return new(run.Hover - heading * cruising, Height(cruising), heading, doors, true, 1, 0);
            }
            // The drive cuts as it starts braking and the lift builds until it holds it up at the hover.
            var slowed = 1 - braking;
            var back = CombatRules.DropshipBrakingDistance * braking * braking;
            return new(run.Hover - heading * back, Height(back), heading, doors, true, 1 - Mathf.SmoothStep(0, .2f, slowed), Mathf.SmoothStep(0, .7f, slowed));
        }
        if (clock < run.Departs) return new(run.Hover, Height(0), heading, doors, true, 0, 1);
        var turned = (float)((clock - run.Departs) / CombatRules.DropshipTurnSeconds);
        if (turned < 1)
        {
            var eased = Mathf.SmoothStep(0, 1, turned);
            return new(run.Hover, Height(0) + DepartureClimb * eased, heading.Rotated(Mathf.Pi * eased), doors, true, 0, 1);
        }
        // Speeding up evenly back along the way it came, until it is well beyond the start of its run.
        var leaving = (float)((clock - run.Departs - CombatRules.DropshipTurnSeconds) / CombatRules.DropshipLeaveSeconds);
        var away = (CombatRules.DropshipApproachDistance + 600) * leaving * leaving;
        // The drive lights to fly it out and the lift dies away as it gathers speed.
        return new(run.Hover - heading * away, Height(away) + DepartureClimb, -heading, 0, true, Mathf.SmoothStep(0, .08f, leaving), 1 - Mathf.SmoothStep(0, .3f, leaving));
    }

    /// <summary>The bomb bay each mech drops from, by its place in the release order: those landing to the left of the DropShip's
    /// heading take the left bays (3 and 4), the rest the right (1 and 2), and on each side the one landing further ahead takes the front
    /// bay (1 or 3).</summary>
    public int[] Bays(IReadOnlyList<Vector2> landings)
    {
        var heading = Run.Heading; var right = new Vector2(-heading.Y, heading.X);
        var byLateral = Enumerable.Range(0, landings.Count).OrderBy(i => (landings[i] - Run.Hover).Dot(right)).ToArray();
        var bays = new int[landings.Count];
        var left = landings.Count / 2;
        void Assign(IEnumerable<int> side, int front, int rear)
        {
            var ordered = side.OrderByDescending(i => (landings[i] - Run.Hover).Dot(heading)).ToArray();
            for (var k = 0; k < ordered.Length; k++) bays[ordered[k]] = k == 0 ? front : rear;
        }
        Assign(byLateral.Take(left), 3, 4); Assign(byLateral.Skip(left), 1, 2);
        return bays;
    }
}
