using Godot;

namespace Mech;

/// <summary>A settlement street's centreline, a point every 10 m. Its first street is the main street; the rest branch from it, each
/// from the street <paramref name="Parent"/> places among its settlement's streets, at its own first point.</summary>
public sealed record TerrainStreet(int Cluster, IReadOnlyList<Vector2> Course, int Parent = -1)
{
    public float Length => Course.Zip(Course.Skip(1)).Sum(pair => pair.First.DistanceTo(pair.Second));
    /// <summary>Distance from a point to the street's centreline.</summary>
    public float Distance(Vector2 point)
    {
        var nearest = float.PositiveInfinity;
        for (var i = 0; i < Course.Count - 1; i++)
        {
            var (from, to) = (Course[i], Course[i + 1]); var line = to - from;
            var t = line.LengthSquared() < 1e-6f ? 0 : Math.Clamp((point - from).Dot(line) / line.LengthSquared(), 0, 1);
            nearest = Math.Min(nearest, point.DistanceTo(from + line * t));
        }
        return nearest;
    }
    /// <summary>Within this distance of the street's centreline.</summary>
    public bool Within(Vector2 point, float margin) => Distance(point) <= margin;
}

/// <summary>A premade building beside a settlement street, turned by <paramref name="Rotation"/> radians (its X axis toward ground Z)
/// so that its front, the design's −Z side, faces the street. It rests on a foundation: its floor is the highest ground under its
/// footprint, and the foundation reaches down to the lowest. <paramref name="Variant"/> picks its colours.</summary>
public sealed record TerrainBuilding(BuildingDesign Design, int Cluster, Vector2 Center, float Rotation, int Variant = 0)
{
    public Vector2 HalfSize => Design.HalfSize;
    /// <summary>Height above the floor.</summary>
    public float Height => Design.Height;
    public float Reach => Design.Reach;
    public Vector2 World(Vector2 local)
    {
        var (cos, sin) = (MathF.Cos(Rotation), MathF.Sin(Rotation));
        return Center + new Vector2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos);
    }
    /// <summary>The solid blocks, placed on the ground.</summary>
    public IEnumerable<BuildingBlock> Blocks => Design.Blocks.Select(block => block with { Offset = World(block.Offset), Yaw = block.Yaw + Rotation });
    /// <summary>Points across the footprint, no more than 5 m apart, where the ground beneath is measured.</summary>
    public IEnumerable<Vector2> Footprint() => Blocks.SelectMany(block =>
    {
        var (cos, sin) = (MathF.Cos(block.Yaw), MathF.Sin(block.Yaw));
        var half = block.HalfSize;
        int across = (int)MathF.Ceiling(half.X * 2 / 5), along = (int)MathF.Ceiling(half.Y * 2 / 5);
        return Enumerable.Range(0, (across + 1) * (along + 1)).Select(i => new Vector2(-half.X + i % (across + 1) * half.X * 2 / across, -half.Y + i / (across + 1) * half.Y * 2 / along))
            .Where(local => !block.Round || local.Length() <= half.X + .01f)
            .Concat(block.Round ? Enumerable.Range(0, 8).Select(i => Vector2.FromAngle(i * MathF.Tau / 8) * half.X) : [])
            .Select(local => block.Offset + new Vector2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos));
    });
    /// <summary>Every point under the footprint where the heightfield can be highest or lowest: the ground is flat across each of its
    /// triangles, so its extremes over a block lie at the block's corners, at grid nodes inside it, or where its edges cross the triangles'
    /// edges (grid lines in X and Z, and the diagonals X + Z). A round block is taken as a 24-sided polygon on its rim.</summary>
    public IEnumerable<Vector2> GroundPoints() => Blocks.SelectMany(block =>
    {
        var outline = block.Round ? Enumerable.Range(0, 24).Select(i => block.Offset + Vector2.FromAngle(i * MathF.Tau / 24) * block.HalfSize.X).ToArray()
            : BuildingDesign.Corners(block).ToArray();
        var points = new List<Vector2>(outline);
        const float cell = BattlefieldTerrain.CellSize;
        Func<Vector2, float>[] lines = [point => point.X / cell, point => point.Y / cell, point => (point.X + point.Y) / cell];
        for (var i = 0; i < outline.Length; i++)
        {
            var (from, to) = (outline[i], outline[(i + 1) % outline.Length]);
            foreach (var line in lines)
            {
                var (a, b) = (line(from), line(to));
                for (var k = MathF.Floor(Math.Min(a, b)) + 1; k < Math.Max(a, b); k++) points.Add(from.Lerp(to, (k - a) / (b - a)));
            }
        }
        var min = outline.Aggregate((a, b) => a.Min(b)); var max = outline.Aggregate((a, b) => a.Max(b));
        for (var z = MathF.Ceiling(min.Y / cell) * cell; z <= max.Y; z += cell)
            for (var x = MathF.Ceiling(min.X / cell) * cell; x <= max.X; x += cell)
                if (DistanceTo(new(x, z)) <= 0) points.Add(new(x, z));
        return points;
    });
    /// <summary>Distance from a point to the nearest block, zero inside one.</summary>
    public float DistanceTo(Vector2 point) => Blocks.Min(block =>
    {
        var offset = point - block.Offset;
        if (block.Round) return Math.Max(0, offset.Length() - block.HalfSize.X);
        var (cos, sin) = (MathF.Cos(block.Yaw), MathF.Sin(block.Yaw));
        var local = new Vector2(offset.X * cos + offset.Y * sin, -offset.X * sin + offset.Y * cos);
        return new Vector2(Math.Max(0, Math.Abs(local.X) - block.HalfSize.X), Math.Max(0, Math.Abs(local.Y) - block.HalfSize.Y)).Length();
    });
}

/// <summary>Settlements: streets that follow the lie of the land, lined with premade buildings standing on the ground as it is.
/// Numbers are recorded in docs/combat-tuning.md.</summary>
public sealed partial class BattlefieldTerrain
{
    /// <summary>A street's paved width, and the clear width its buildings leave across it: each keeps half that from the centreline.</summary>
    public const float StreetWidth = 12, StreetClearance = 30;
    /// <summary>The most the ground may fall away under a building; its foundation makes up the difference.</summary>
    public const float MaxFoundation = 3;
    /// <summary>A street grows in steps this long, turning up to 30° a step, never steeper than StreetGrade along it or StreetCrossSlope across it.</summary>
    private const float StreetGrowth = 15, StreetGrade = .15f, StreetCrossSlope = .3f;
    /// <summary>Streets of a settlement keep this far apart, except where one branches from another; settlements keep SettlementGap apart.</summary>
    private const float StreetSpacing = 60, SettlementGap = 220;
    /// <summary>The narrowest gap between neighbouring buildings.</summary>
    private const float BuildingGap = 2.5f;
    /// <summary>The steepest average slope under a building's footprint.</summary>
    private const float BuildingSlope = .35f;

    private sealed record SettlementPlan(List<TerrainBuilding> Buildings, List<TerrainStreet> Streets, List<(Vector2 Center, float Radius)> Clusters);

    /// <summary>One to six settlements, the objective settlement first when there is one; null when they do not fit.</summary>
    private static SettlementPlan? Settlements(Biome biome, Random random, float[] relief, Func<Vector2, float> clearDistance, Func<float, Vector2> place,
        ObjectiveSettlement? objective, float land)
    {
        // The objective settlement counts toward the battlefield's settlements and buildings; the others share what is left.
        var fixedClusters = objective is null ? 0 : 1;
        var total = Math.Max(MinBuildings + random.Next(MaxBuildings - MinBuildings + 1), objective?.Buildings ?? 0) - (objective?.Buildings ?? 0);
        var clusterCount = Math.Min(MinClusters + random.Next(MaxClusters - MinClusters + 1), MaxClusters - fixedClusters);
        if (objective is not null) clusterCount = Math.Min(clusterCount, total);
        var weights = Enumerable.Range(0, clusterCount).Select(_ => .5f + random.NextSingle()).ToArray();
        var sizes = weights.Select(weight => Math.Max(1, (int)(total * weight / weights.Sum()))).ToArray();
        for (var i = 0; clusterCount > 0 && sizes.Sum() < total; i = (i + 1) % clusterCount) sizes[i]++;
        for (var i = 0; clusterCount > 0 && sizes.Sum() > total; i = (i + 1) % clusterCount) if (sizes[i] > 1) sizes[i]--;
        var plan = new SettlementPlan([], [], []);
        var occupied = new List<Vector2>();
        float Ground(Vector2 point) => Sample(relief, point);
        float Between(float min, float max) => min + random.NextSingle() * (max - min);
        for (var cluster = 0; cluster < clusterCount + fixedClusters; cluster++)
        {
            var objectiveCluster = cluster < fixedClusters;
            var count = objectiveCluster ? objective!.Value.Buildings : sizes[cluster - fixedClusters];
            (List<TerrainBuilding> Buildings, List<TerrainStreet> Streets)? built = null;
            for (var attempt = 0; attempt < (objectiveCluster ? 16 : 24) && built is null; attempt++)
            {
                Vector2? center = objectiveCluster ? objective!.Value.Center : Site();
                if (center is { } at) built = Settlement(at, count, cluster, objectiveCluster);
            }
            if (built is not { } settlement) return null;
            var middle = settlement.Streets[0].Course[settlement.Streets[0].Course.Count / 2];
            var points = settlement.Streets.SelectMany(street => street.Course).Concat(settlement.Buildings.Select(building => building.Center)).ToArray();
            plan.Buildings.AddRange(settlement.Buildings); plan.Streets.AddRange(settlement.Streets);
            var centre = points.Aggregate(Vector2.Zero, (sum, point) => sum + point) / points.Length;
            plan.Clusters.Add((centre, settlement.Streets.SelectMany(street => street.Course).Select(point => point.DistanceTo(centre))
                .Concat(settlement.Buildings.Select(building => building.Center.DistanceTo(centre) + building.Reach)).Max() + 20));
            occupied.AddRange(points);
        }
        return plan;

        // The gentlest of several clear spots, away from the other settlements.
        Vector2? Site()
        {
            Vector2? best = null; var bestSlope = float.MaxValue;
            for (var i = 0; i < 8; i++)
            {
                var point = place(200);
                if (Ground(point) < land + 2 || occupied.Any(other => other.DistanceTo(point) < SettlementGap + 80)) continue;
                var slope = new[] { new Vector2(40, 0), new(0, 40), new(28, 28), new(28, -28) }
                    .Max(offset => Math.Abs(Ground(point + offset) - Ground(point - offset)) / 80);
                if (slope < bestSlope) { bestSlope = slope; best = point; }
            }
            return best;
        }

        (List<TerrainBuilding>, List<TerrainStreet>)? Settlement(Vector2 center, int count, int cluster, bool objectiveCluster)
        {
            // The objective's buildings stay inside its control zone.
            var limit = objectiveCluster ? CombatRules.ControlZoneRadius - 60 : Math.Min(440, 110 + 9 * count);
            var buildingLimit = objectiveCluster ? CombatRules.ControlZoneRadius - 10 : limit + 30;
            var raw = new List<List<Vector2>>();
            var parents = new List<(int Street, Vector2 Junction)>();

            bool Valid(Vector2 point, Vector2 from, List<Vector2> own)
            {
                if (Math.Max(Math.Abs(point.X), Math.Abs(point.Y)) > CombatRules.ArenaHalfSize - 120 || point.DistanceTo(center) > limit
                    || clearDistance(point) < 40 || Ground(point) < land + 2) return false;
                foreach (var other in occupied) if (other.DistanceSquaredTo(point) < SettlementGap * SettlementGap) return false;
                // Near the junction it grows from a street may come closer to the others, so branches leave at a steep angle.
                var spacing = Math.Min(StreetSpacing, .8f * point.DistanceTo(from));
                foreach (var street in raw)
                    foreach (var other in street)
                        if (other.DistanceSquaredTo(point) < spacing * spacing) return false;
                for (var i = 0; i < own.Count - 4; i++) if (own[i].DistanceSquaredTo(point) < StreetSpacing * StreetSpacing) return false;
                return true;
            }
            // Each step turns toward the gentlest way on, with a steady bend of its own and a little wander.
            List<Vector2> Grow(Vector2 from, float heading, float length)
            {
                var points = new List<Vector2> { from };
                var bend = Between(-.25f, .25f);
                while ((points.Count - 1) * StreetGrowth < length)
                {
                    var at = points[^1]; var best = float.MaxValue; var next = Vector2.Zero; var turned = heading;
                    foreach (var turn in new[] { -.5f, -.35f, -.17f, 0, .17f, .35f, .5f })
                    {
                        var direction = Vector2.FromAngle(heading + turn); var point = at + direction * StreetGrowth;
                        if (!Valid(point, from, points)) continue;
                        var grade = Math.Abs(Ground(point) - Ground(at)) / StreetGrowth;
                        var side = direction.Orthogonal() * 12;
                        var cross = Math.Abs(Ground(point + side) - Ground(point - side)) / 24;
                        if (grade > StreetGrade || cross > StreetCrossSlope) continue;
                        // Every 5 m along the step too, so no fold of ground between steps is steeper.
                        var even = true;
                        for (var part = 1; part <= 3 && even; part++)
                        {
                            var near = at + direction * (part - 1) * 5; var far = at + direction * part * 5;
                            even = Math.Abs(Ground(far) - Ground(near)) / 5 <= StreetGrade
                                && Math.Abs(Ground(far + direction.Orthogonal() * 6) - Ground(far - direction.Orthogonal() * 6)) / 12 <= StreetCrossSlope;
                        }
                        if (!even) continue;
                        var cost = grade * 6 + cross * 1.5f + Math.Abs(turn - bend) * .6f + random.NextSingle() * .15f;
                        if (cost < best) { best = cost; next = point; turned = heading + turn; }
                    }
                    if (best == float.MaxValue) break;
                    points.Add(next); heading = turned;
                }
                return points;
            }

            // The main street runs both ways from the centre along the slope.
            var slope = new Vector2(Ground(center + new Vector2(8, 0)) - Ground(center - new Vector2(8, 0)), Ground(center + new Vector2(0, 8)) - Ground(center - new Vector2(0, 8))) / 16;
            var along = (slope.Length() > .02f ? slope.Angle() + MathF.PI / 2 : random.NextSingle() * MathF.Tau) + Between(-.25f, .25f);
            // Some villages string out along one street, others gather around several.
            var mainLength = Math.Clamp(count * Between(3, 6.5f), 60, 2 * limit - 40);
            var forward = Grow(center, along, mainLength * Between(.4f, .6f));
            raw.Add(forward);
            var backward = Grow(center, along + MathF.PI, mainLength - (forward.Count - 1) * StreetGrowth);
            backward.Reverse();
            raw[0] = [.. backward, .. forward.Skip(1)];
            if ((raw[0].Count - 1) * StreetGrowth < 45) return null;
            parents.Add((-1, center));

            var needed = count * 14f;
            // A side street leaves another at a steep angle.
            bool Branch()
            {
                var street = random.Next(raw.Count); var points = raw[street];
                if (points.Count < 4) return false;
                var index = 1 + random.Next(points.Count - 2); var junction = points[index];
                if (parents.Skip(1).Any(parent => parent.Junction.DistanceTo(junction) < 35)) return false;
                var tangent = (points[index + 1] - points[index - 1]).Normalized();
                var side = random.Next(2) * 2 - 1;
                var branch = Grow(junction, tangent.Angle() + side * (MathF.PI / 2 + Between(-.55f, .55f)), Between(60, 170));
                if ((branch.Count - 1) * StreetGrowth < 45) return false;
                raw.Add(branch); parents.Add((street, junction));
                return true;
            }
            // A street runs on from its far end, or the main street from either end.
            bool Extend()
            {
                var street = random.Next(raw.Count); var points = raw[street];
                var start = street == 0 && random.Next(2) == 0;
                if (start) points.Reverse();
                var more = Grow(points[^1], (points[^1] - points[^2]).Angle(), Between(30, 75));
                points.AddRange(more.Skip(1));
                if (start) points.Reverse();
                return more.Count > 1;
            }
            bool Grown() => random.NextSingle() < .7f ? Branch() || Extend() : Extend() || Branch();
            // Larger settlements have side streets of their own.
            var sideStreets = count >= 6 ? 1 + random.Next(1 + count / 6) : random.Next(2);
            for (var tries = 0; tries < 40 && raw.Count - 1 < sideStreets; tries++) Branch();
            for (var tries = 0; tries < 60 && raw.Sum(points => points.Count - 1) * StreetGrowth < needed; tries++) Grown();

            for (var round = 0; round < 5; round++)
            {
                var courses = raw.Select(points => Resample(Smooth(points, 3), 5)).ToArray();
                // Smoothing cuts corners: no stretch of a finished street may climb more steeply than a road.
                if (courses.Any(course => Resample(course, 2.5f) is var fine && fine.Zip(fine.Skip(1))
                        .Any(pair => Math.Abs(Ground(pair.Second) - Ground(pair.First)) > RoadGrade * Math.Max(pair.First.DistanceTo(pair.Second), .01f)))) return null;
                var placed = Place(courses);
                if (placed.Count < count) { for (int added = 0, tries = 0; added < 4 && tries < 40; tries++) if (Grown()) added++; continue; }
                // A town whose buildings all face one or two ways reads as a grid: try the settlement again.
                var finished = Finish(courses, placed);
                return count < 10 || Facings(finished.Item1) >= 3 ? finished : null;
            }
            return null;

            // Buildings line both sides of every street, facing it, with yards, gaps and empty lots of varying size.
            List<(TerrainBuilding Building, int Street, float From, float To)> Place(List<Vector2>[] courses)
            {
                var designs = BuildingDesigns.For(biome);
                var placed = new List<(TerrainBuilding Building, int Street, float From, float To)>();
                var uses = new Dictionary<BuildingDesign, int>();
                var lengths = courses.Select(course => Cumulative(course)).ToArray();
                var bounds = courses.Select(course => (Min: course.Aggregate((a, b) => a.Min(b)), Max: course.Aggregate((a, b) => a.Max(b)))).ToArray();
                for (var street = 0; street < courses.Length; street++)
                    foreach (var side in random.Next(2) == 0 ? new[] { 1, -1 } : [-1, 1])
                    {
                        // Every street end leaves room for a road to join it, clear of buildings.
                        var at = street == 0 ? 30f : 18; var end = lengths[street][^1] - 30;
                        BuildingDesign? previous = null;
                        while (at < end)
                        {
                            if (random.NextSingle() < .08f) { at += Between(8, 20); continue; }
                            var design = Pick(designs, count >= 10, Along(courses[street], lengths[street], at).Point.DistanceTo(center) / limit, previous, uses);
                            var width = design.HalfSize.X * 2;
                            if (at + width > end) { at += 4; continue; }
                            var (point, tangent) = Along(courses[street], lengths[street], at + width / 2);
                            var outward = side * new Vector2(-tangent.Y, tangent.X);
                            var setback = StreetClearance / 2 + Between(0, 3.5f);
                            var building = new TerrainBuilding(design, cluster, point + outward * (setback + design.HalfSize.Y),
                                MathF.Atan2(-outward.X, outward.Y) + Between(-.08f, .08f), random.Next(1 << 20));
                            if (!Fits(building)) { at += 4; continue; }
                            placed.Add((building, street, at, at + width));
                            uses[design] = uses.GetValueOrDefault(design) + 1;
                            previous = design;
                            at += width + Between(BuildingGap + .5f, 9) + (random.NextSingle() < .1f ? Between(8, 20) : 0);
                        }
                    }
                return placed;

                bool Fits(TerrainBuilding building)
                {
                    if (building.Center.DistanceTo(center) + building.HalfSize.Length() > buildingLimit
                        || Math.Max(Math.Abs(building.Center.X), Math.Abs(building.Center.Y)) + building.Reach > CombatRules.ArenaHalfSize - 60
                        || clearDistance(building.Center) < building.Reach + 15
                        || occupied.Any(other => other.DistanceTo(building.Center) < SettlementGap - 40)) return false;
                    // The ground under it is gentle and falls away no more than a foundation makes up.
                    var footprint = building.GroundPoints().Select(Ground).ToArray();
                    var drop = footprint.Max() - footprint.Min();
                    if (footprint.Min() < land + .5f || drop > Math.Min(MaxFoundation, BuildingSlope * 2 * building.Reach)) return false;
                    var blocks = building.Blocks.Select(block => BuildingDesign.Corners(block).ToArray()).ToArray();
                    // Every street stays clear for its full width.
                    var near = building.Reach + StreetClearance;
                    for (var street = 0; street < courses.Length; street++)
                    {
                        if (building.Center.X < bounds[street].Min.X - near || building.Center.X > bounds[street].Max.X + near
                            || building.Center.Y < bounds[street].Min.Y - near || building.Center.Y > bounds[street].Max.Y + near) continue;
                        foreach (var point in courses[street])
                            if (point.DistanceSquaredTo(building.Center) < near * near && building.DistanceTo(point) < StreetClearance / 2) return false;
                    }
                    foreach (var (other, _, _, _) in placed)
                    {
                        if (other.Center.DistanceTo(building.Center) > other.Reach + building.Reach + BuildingGap) continue;
                        var others = other.Blocks.Select(block => BuildingDesign.Corners(block).ToArray()).ToArray();
                        if (blocks.Any(a => others.Any(b => !Separated(a, b, BuildingGap)))) return false;
                    }
                    return true;
                }
            }

            // The buildings nearest the centre, and the streets they stand on, cut back to them.
            (List<TerrainBuilding>, List<TerrainStreet>) Finish(List<Vector2>[] courses, List<(TerrainBuilding Building, int Street, float From, float To)> placed)
            {
                var kept = placed.OrderBy(item => item.Building.Center.DistanceTo(center)).Take(count).ToArray();
                var lengths = courses.Select(course => Cumulative(course)).ToArray();
                float Junction(int street) => Nearest(courses[parents[street].Street], lengths[parents[street].Street], parents[street].Junction);
                var low = new float[courses.Length]; var high = new float[courses.Length]; var used = new bool[courses.Length];
                Array.Fill(low, float.MaxValue); Array.Fill(high, float.MinValue);
                foreach (var (_, street, from, to) in kept) { used[street] = true; low[street] = Math.Min(low[street], from); high[street] = Math.Max(high[street], to); }
                // A street stays while it or a street branching from it fronts a building, reaching on to its last junction.
                for (var street = courses.Length - 1; street > 0; street--)
                {
                    if (!used[street]) continue;
                    var parent = parents[street].Street; var junction = Junction(street);
                    used[parent] = true; low[parent] = Math.Min(low[parent], junction); high[parent] = Math.Max(high[parent], junction);
                }
                var streets = new List<TerrainStreet>();
                var placedAt = new int[courses.Length];
                for (var street = 0; street < courses.Length; street++)
                {
                    placedAt[street] = streets.Count;
                    if (!used[street]) continue;
                    var from = street == 0 ? Math.Max(0, low[street] - 35) : 0;
                    var to = Math.Min(lengths[street][^1], high[street] + 35);
                    var slice = new List<Vector2> { Along(courses[street], lengths[street], from).Point };
                    for (var i = 0; i < courses[street].Count; i++) if (lengths[street][i] > from && lengths[street][i] < to) slice.Add(courses[street][i]);
                    slice.Add(Along(courses[street], lengths[street], to).Point);
                    streets.Add(new(cluster, Resample(slice, 10), street == 0 ? -1 : placedAt[parents[street].Street]));
                }
                return (kept.Select(item => item.Building).ToList(), streets);
            }
        }
        // Landmarks once a settlement, tall buildings toward a town's core, sheds toward its edges, and variety: each use makes a design rarer.
        BuildingDesign Pick(IReadOnlyList<BuildingDesign> designs, bool town, float outward, BuildingDesign? previous, Dictionary<BuildingDesign, int> uses)
        {
            float Weight(BuildingDesign design) => design.Unique && uses.ContainsKey(design) ? 0 : (design == previous ? .25f : 1) / (1 + .6f * uses.GetValueOrDefault(design)) * design.Tier switch
            {
                BuildingTier.Core => town ? .15f + 2 * MathF.Pow(Math.Clamp(1 - outward, 0, 1), 2) : .15f,
                BuildingTier.Outskirts => .4f + 1.2f * Math.Clamp(outward, 0, 1),
                _ => 1,
            } * (design.Unique ? .6f : 1);
            var roll = random.NextSingle() * designs.Sum(Weight);
            foreach (var design in designs) { roll -= Weight(design); if (roll <= 0 && Weight(design) > 0) return design; }
            return designs.Last(design => Weight(design) > 0);
        }
    }

    /// <summary>The most ways a settlement's buildings face, each more than 10° from the others, ignoring quarter turns.</summary>
    internal static int Facings(IEnumerable<TerrainBuilding> buildings)
    {
        const float quarter = MathF.PI / 2, apart = 10 * MathF.PI / 180;
        var facings = buildings.Select(building => (building.Rotation % quarter + quarter) % quarter).Order().ToArray();
        return facings.Length == 0 ? 0 : Enumerable.Range(0, facings.Length).Max(first =>
        {
            var picked = new List<float>();
            foreach (var facing in facings.Skip(first).Concat(facings.Take(first).Select(facing => facing + quarter)))
                if (picked.Count == 0 || facing - picked[^1] > apart) picked.Add(facing);
            if (picked.Count > 1 && picked[0] + quarter - picked[^1] <= apart) picked.RemoveAt(picked.Count - 1);
            return picked.Count;
        });
    }
    /// <summary>Streets clear of liquid: one running into a river, the sea or a river's trench ends on dry ground a sample short of it,
    /// and one crossing a river midway keeps its course to be bridged. A side street whose junction is lost goes, with the side
    /// streets branching from it, and so does any street left shorter than 40 m.</summary>
    internal static List<TerrainStreet> DryStreets(IReadOnlyList<TerrainStreet> streets, Func<Vector2, bool> wet)
    {
        var dry = new List<TerrainStreet>();
        foreach (var settlement in streets.GroupBy(street => street.Cluster))
        {
            var lanes = settlement.ToArray(); var kept = new int[lanes.Length]; var courses = new IReadOnlyList<Vector2>?[lanes.Length];
            var start = dry.Count;
            for (var i = 0; i < lanes.Length; i++)
            {
                kept[i] = -1;
                var (course, parent) = (lanes[i].Course, lanes[i].Parent);
                if (parent >= 0 && courses[parent] is null) continue;
                int first = 0, last = course.Count - 1;
                while (first <= last && wet(course[first])) first++;
                while (last >= first && wet(course[last])) last--;
                if (parent >= 0 && first > 0) continue;
                if (first > 0) first++;
                if (last < course.Count - 1) last--;
                if ((last - first) * 10 < 40) continue;
                var trimmed = course.Skip(first).Take(last - first + 1).ToArray();
                // A side street must still meet what is left of its parent.
                if (parent >= 0 && new TerrainStreet(0, courses[parent]!).Distance(trimmed[0]) > 15) continue;
                courses[i] = trimmed; kept[i] = dry.Count;
                dry.Add(lanes[i] with { Course = trimmed, Parent = parent >= 0 ? kept[parent] - start : -1 });
            }
        }
        return dry;
    }
    /// <summary>Whether every street, every 2.5 m off its bridges and out of liquid, is ground a mech may stand on, joined to the
    /// drop zones' <paramref name="component"/>, and no steeper than a road.</summary>
    private bool StreetsSound(int component) => Streets.All(street =>
    {
        var fine = Resample(street.Course.ToList(), 2.5f);
        bool Dry(Vector2 point) => LiquidAt(point) is null && !OnDeck(point);
        return fine.Where(Dry).All(point => Passable(point) && Component(point) == component)
            && fine.Zip(fine.Skip(1)).Where(pair => Dry(pair.First) && Dry(pair.Second))
                .All(pair => Math.Abs(HeightAt(pair.Second) - HeightAt(pair.First)) <= RoadGrade * pair.First.DistanceTo(pair.Second) + .01f);
    });
    /// <summary>Whether a building's front still faces a street of its own settlement.</summary>
    internal static bool Fronts(TerrainBuilding building, IEnumerable<TerrainStreet> streets) =>
        streets.Where(street => street.Cluster == building.Cluster)
            .Any(street => street.Course.Any(point => point.DistanceTo(building.World(new(0, -building.HalfSize.Y))) <= StreetClearance / 2 + 12));
    /// <summary>Whether two convex outlines stand at least <paramref name="gap"/> apart along some edge's normal.</summary>
    private static bool Separated(Vector2[] a, Vector2[] b, float gap)
    {
        foreach (var outline in new[] { a, b })
            for (var i = 0; i < outline.Length; i++)
            {
                var axis = (outline[(i + 1) % outline.Length] - outline[i]).Orthogonal().Normalized();
                float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
                foreach (var point in a) { var d = point.Dot(axis); minA = Math.Min(minA, d); maxA = Math.Max(maxA, d); }
                foreach (var point in b) { var d = point.Dot(axis); minB = Math.Min(minB, d); maxB = Math.Max(maxB, d); }
                if (minB - maxA >= gap || minA - maxB >= gap) return true;
            }
        return false;
    }
    private static float[] Cumulative(List<Vector2> course)
    {
        var lengths = new float[course.Count];
        for (var i = 1; i < course.Count; i++) lengths[i] = lengths[i - 1] + course[i - 1].DistanceTo(course[i]);
        return lengths;
    }
    /// <summary>The point and direction at a distance along a course.</summary>
    private static (Vector2 Point, Vector2 Tangent) Along(List<Vector2> course, float[] lengths, float at)
    {
        var i = Math.Clamp(Array.BinarySearch(lengths, at) is var found && found >= 0 ? found : ~found - 1, 0, course.Count - 2);
        var span = Math.Max(lengths[i + 1] - lengths[i], 1e-4f);
        return (course[i].Lerp(course[i + 1], Math.Clamp((at - lengths[i]) / span, 0, 1)), (course[i + 1] - course[i]).Normalized());
    }
    /// <summary>The distance along a course of its point nearest to another.</summary>
    private static float Nearest(List<Vector2> course, float[] lengths, Vector2 point) =>
        lengths[Enumerable.Range(0, course.Count).MinBy(i => course[i].DistanceSquaredTo(point))];

    /// <summary>Distance from every grid node to the nearest building or settlement street.</summary>
    private static float[] SettledDistance(IReadOnlyList<TerrainBuilding> buildings, IReadOnlyList<TerrainStreet> streets)
    {
        var settled = new bool[GridSize * GridSize];
        void Mark(Vector2 point, float radius)
        {
            var (minX, minZ) = Cell(point - new Vector2(radius, radius)); var (maxX, maxZ) = Cell(point + new Vector2(radius, radius));
            for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
                if (Point(Index(x, z)).DistanceTo(point) <= radius) settled[Index(x, z)] = true;
        }
        foreach (var building in buildings) Mark(building.Center, building.Reach + CellSize / 2);
        foreach (var street in streets) foreach (var point in street.Course) Mark(point, StreetWidth / 2 + CellSize / 2);
        return DistanceTo(index => settled[index]);
    }
}
