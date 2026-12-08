using Godot;

namespace Mech;

/// <summary>A road's centreline, from one end to the other, including any bridges along it.</summary>
public sealed record TerrainRoad(IReadOnlyList<Vector2> Course)
{
    public float Length => Course.Zip(Course.Skip(1)).Sum(pair => pair.First.DistanceTo(pair.Second));
}

/// <summary>A straight bridge deck between two ends at their heights, over water, ice or lava.</summary>
public sealed record TerrainBridge(Vector2 From, Vector2 To, float FromHeight, float ToHeight, TerrainKind Over)
{
    public float Length => From.DistanceTo(To);
}

/// <summary>Roads, bridges and settlement streets for a battlefield.</summary>
internal sealed record RoadMap(TerrainRoad[] Roads, TerrainBridge[] Bridges, TerrainStreet[] Streets);

/// <summary>Roads join the settlements and leave the map; bridges carry them, and settlement streets, over liquid.
/// Numbers are recorded in docs/combat-tuning.md.</summary>
public sealed partial class BattlefieldTerrain
{
    public const float RoadSpeed = 1.25f;
    public const float RoadWidth = 20, DeckWidth = 30;
    /// <summary>The gap rocks keep beyond their radius from roads, decks and streets.</summary>
    private const float RoadClearance = 15;
    /// <summary>The steepest grade a road's bed climbs, and its cut and fill banks.</summary>
    private const float RoadGrade = .2f, RoadBank = .5f;
    /// <summary>Beyond a settlement's streets and the ground under its buildings, a road's cut and fill fades in over this distance.</summary>
    private const float SettledBlend = 60;
    /// <summary>The longest bridge over a river, and over the sea.</summary>
    private const float RiverSpan = 400, SeaSpan = 1200;
    /// <summary>The longest detour a road takes to avoid building a bridge.</summary>
    private const float BridgeDetour = 1000;
    /// <summary>Metres between the road raster's points.</summary>
    private const float RoadCell = 5;
    private const int RoadCells = (int)(CombatRules.ArenaHalfSize * 2 / RoadCell) + 1;

    /// <summary>A bridge deck: its axis, length and end heights.</summary>
    private readonly record struct Deck(Vector2 From, Vector2 Direction, float Length, float FromHeight, float ToHeight)
    {
        public (float Along, float Across) Local(Vector2 point)
        {
            var offset = point - From;
            return (offset.Dot(Direction), offset.Dot(Direction.Orthogonal()));
        }
    }
    public IReadOnlyList<TerrainRoad> Roads { get; }
    public IReadOnlyList<TerrainBridge> Bridges { get; }
    /// <summary>Settlements' streets.</summary>
    public IReadOnlyList<TerrainStreet> Streets { get; }
    private readonly bool[]? _road;
    /// <summary>Within 5 m of a street's paving, where no tree grows.</summary>
    private readonly bool[]? _streetSide;
    private readonly Deck[] _decks = [];
    /// <summary>Grid nodes near a deck, where height and passability must test it.</summary>
    private readonly bool[]? _deckNear;
    /// <summary>Waypoints along a bridge edge of the navigation graph, by its two nodes.</summary>
    private readonly Dictionary<(int, int), Vector2[]> _vias = [];

    /// <summary>On a road, a bridge deck or a settlement's streets.</summary>
    public bool OnRoad(Vector2 point)
    {
        if (_road is null) return false;
        int x = (int)MathF.Round((point.X + CombatRules.ArenaHalfSize) / RoadCell), z = (int)MathF.Round((point.Y + CombatRules.ArenaHalfSize) / RoadCell);
        return x is >= 0 and < RoadCells && z is >= 0 and < RoadCells && _road[z * RoadCells + x];
    }

    /// <summary>Near a settlement street's paving.</summary>
    private bool NearStreet(Vector2 point)
    {
        if (_streetSide is null) return false;
        int x = (int)MathF.Round((point.X + CombatRules.ArenaHalfSize) / RoadCell), z = (int)MathF.Round((point.Y + CombatRules.ArenaHalfSize) / RoadCell);
        return x is >= 0 and < RoadCells && z is >= 0 and < RoadCells && _streetSide[z * RoadCells + x];
    }

    private static (bool[] Raster, bool[] StreetSide, Deck[] Decks, bool[] Near) RoadGrid(RoadMap map)
    {
        var raster = new bool[RoadCells * RoadCells]; var side = new bool[RoadCells * RoadCells];
        void Mark(Vector2 point, float radius) => MarkIn(raster, point, radius);
        void MarkIn(bool[] grid, Vector2 point, float radius)
        {
            int minX = Math.Max(0, (int)MathF.Floor((point.X - radius + CombatRules.ArenaHalfSize) / RoadCell)),
                maxX = Math.Min(RoadCells - 1, (int)MathF.Ceiling((point.X + radius + CombatRules.ArenaHalfSize) / RoadCell)),
                minZ = Math.Max(0, (int)MathF.Floor((point.Y - radius + CombatRules.ArenaHalfSize) / RoadCell)),
                maxZ = Math.Min(RoadCells - 1, (int)MathF.Ceiling((point.Y + radius + CombatRules.ArenaHalfSize) / RoadCell));
            for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
                if (new Vector2(x * RoadCell - CombatRules.ArenaHalfSize, z * RoadCell - CombatRules.ArenaHalfSize).DistanceTo(point) <= radius) grid[z * RoadCells + x] = true;
        }
        foreach (var road in map.Roads)
            foreach (var point in Resample(road.Course.ToList(), RoadCell)) Mark(point, RoadWidth / 2);
        var decks = map.Bridges.Select(bridge => new Deck(bridge.From, (bridge.To - bridge.From).Normalized(), bridge.Length, bridge.FromHeight, bridge.ToHeight)).ToArray();
        foreach (var deck in decks)
            for (var along = 0f; along <= deck.Length; along += RoadCell / 2)
                for (var across = -DeckWidth / 2; across <= DeckWidth / 2; across += RoadCell / 2)
                    Mark(deck.From + deck.Direction * along + deck.Direction.Orthogonal() * across, RoadCell / 2);
        foreach (var street in map.Streets)
            foreach (var point in Resample(street.Course.ToList(), RoadCell)) { Mark(point, StreetWidth / 2); MarkIn(side, point, StreetWidth / 2 + 5); }
        var near = new bool[GridSize * GridSize];
        var reach = DeckWidth / 2 + CombatRules.UnitRadius + 1.5f + CellSize * 1.5f;
        for (var index = 0; index < near.Length; index++)
            near[index] = decks.Any(deck => deck.Local(Point(index)) is var (along, across) && along >= -reach && along <= deck.Length + reach && Math.Abs(across) <= reach);
        return (raster, side, decks, near);
    }

    /// <summary>Whether every road crosses deep water and lava on a bridge. Rarely a road is laid across the sea without one;
    /// generation then tries another battlefield.</summary>
    private bool RoadsBridged() => Roads.All(road => road.Course.All(point => LiquidAt(point) is not { Kind: TerrainKind.DeepWater or TerrainKind.Lava } || OnDeck(point)));
    /// <summary>Whether a bridge deck carries this point above the ground.</summary>
    internal bool OnDeck(Vector2 point) => DeckHeight(point) is { } deck && deck > GroundAt(point) + .01f;
    /// <summary>The deck surface at a point, where a deck spans it.</summary>
    private float? DeckHeight(Vector2 point)
    {
        if (_deckNear is null || !_deckNear[Node(point)]) return null;
        foreach (var deck in _decks)
        {
            var (along, across) = deck.Local(point);
            if (along >= 0 && along <= deck.Length && Math.Abs(across) <= DeckWidth / 2)
                return Mathf.Lerp(deck.FromHeight, deck.ToHeight, along / Math.Max(deck.Length, 1));
        }
        return null;
    }
    /// <summary>On a deck, a mech's footprint must stay between the rails; beside a deck, the rails and the deck itself bar it,
    /// so nothing climbs on from the side or passes beneath. Null away from decks.</summary>
    private bool? DeckFooting(Vector2 point)
    {
        if (_deckNear is null || !_deckNear[Node(point)]) return null;
        var clearance = CombatRules.UnitRadius + 1.5f;
        foreach (var deck in _decks)
        {
            var (along, across) = deck.Local(point);
            if (along < 0 || along > deck.Length) continue;
            if (Math.Abs(across) <= DeckWidth / 2 - clearance) return true;
            if (Math.Abs(across) <= DeckWidth / 2 + clearance) return false;
        }
        return null;
    }
    /// <summary>Bridges join the walkable ground at their two approaches with one navigation edge each way, routed along the deck.</summary>
    private void BridgeEdges()
    {
        foreach (var deck in _decks)
        {
            var near = deck.From - deck.Direction * 25; var far = deck.From + deck.Direction * (deck.Length + 25);
            int Approach(Vector2 end) => Enumerable.Range(0, _walkable.Length)
                .Where(index => _walkable[index] && Point(index).DistanceSquaredTo(end) <= 60 * 60)
                .OrderBy(index => Point(index).DistanceSquaredTo(end)).Where(index => CanTraverse(Point(index), end)).DefaultIfEmpty(-1).First();
            var (from, to) = (Approach(near), Approach(far));
            if (from < 0 || to < 0 || from == to || !CanTraverse(near, far)) continue;
            var cost = (Point(from).DistanceTo(near) + near.DistanceTo(far) + far.DistanceTo(Point(to))) / RoadSpeed;
            _neighbors[from].Add(new(to, cost)); _neighbors[to].Add(new(from, cost));
            _vias[(from, to)] = [near, far]; _vias[(to, from)] = [far, near];
        }
    }

    /// <summary>The farthest a road's markings look for paving around them: beyond this, a point counts as clear of it.</summary>
    private const float MarkingReach = 50;
    private (bool Start, bool End)[]? _joins;
    /// <summary>Whether each road's start and end meet another road's paving or a settlement's street: junctions, where the road is
    /// drawn beneath the paving it meets.</summary>
    public IReadOnlyList<(bool Start, bool End)> RoadJoins => _joins ??= Roads.Select((road, index) =>
    {
        bool Joins(Vector2 point) => Streets.Any(street => street.Within(point, StreetWidth / 2 + 1))
            || Roads.Where((_, other) => other != index).Any(other => other.Course.Zip(other.Course.Skip(1))
                .Any(segment => Closest(point, segment.First, segment.Second).DistanceTo(point) <= RoadWidth / 2 + 1));
        return road.Course.Count < 2 ? (false, false) : (Joins(road.Course[0]), Joins(road.Course[^1]));
    }).ToArray();

    /// <summary>Where a road's end joins onto another road: the nearest point on that road's centreline, and the direction across it
    /// toward the joining road. Null where the end does not lie on that road's paving.</summary>
    private readonly Dictionary<(int Road, int Onto, bool End), (Vector2 At, Vector2 Across)?> _joinsOnto = [];
    private (Vector2 At, Vector2 Across)? JoinOnto(int road, int onto, bool end)
    {
        if (_joinsOnto.TryGetValue((road, onto, end), out var found)) return found;
        var course = Roads[road].Course; var target = Roads[onto].Course;
        var (tip, inward) = end ? (course[^1], course[^2] - course[^1]) : (course[0], course[1] - course[0]);
        (Vector2 At, Vector2 Across)? cut = null; var nearest = RoadWidth / 2 + 1;
        for (var k = 0; k < target.Count - 1; k++)
            if (Closest(tip, target[k], target[k + 1]) is var at && at.DistanceTo(tip) <= nearest)
            {
                var across = (target[k + 1] - target[k]).Normalized().Orthogonal();
                nearest = at.DistanceTo(tip); cut = (at, across.Dot(inward) < 0 ? -across : across);
            }
        return _joinsOnto[(road, onto, end)] = cut;
    }

    /// <summary>How far a point lies outside every other road's paving and every settlement's streets, negative within them, up to
    /// <see cref="MarkingReach"/>: a road's markings show only where this is positive. Another road's paving stops a metre short of an
    /// end where it joins: where it joins this road, a metre short of this road's centreline, at whatever angle it meets it, so a road
    /// running past a junction keeps its far edge line and centreline.</summary>
    public float MarkingClearance(int road, Vector2 point)
    {
        var clearance = MarkingReach;
        foreach (var street in Streets) clearance = Math.Min(clearance, street.Distance(point) - StreetWidth / 2);
        for (var other = 0; other < Roads.Count; other++)
        {
            if (other == road) continue;
            var course = Roads[other].Course; var (start, end) = RoadJoins[other];
            if (course.Count < 2) continue;
            var outside = MarkingReach;
            for (var k = 0; k < course.Count - 1; k++)
            {
                var (from, to) = (course[k], course[k + 1]);
                if (point.DistanceSquaredTo((from + to) / 2) > MathF.Pow(from.DistanceTo(to) / 2 + RoadWidth / 2 + outside, 2)) continue;
                outside = Math.Min(outside, Closest(point, from, to).DistanceTo(point) - RoadWidth / 2);
            }
            if (outside >= clearance) continue;
            // The paving ends square across each end, a metre short of an end where the road joins; one joining this road ends along it.
            var (head, tail) = ((course[1] - course[0]).Normalized(), (course[^1] - course[^2]).Normalized());
            float Beyond((Vector2 At, Vector2 Across)? onto, Vector2 tip, Vector2 outward, bool joins) =>
                onto is { } cut ? 1 - (point - cut.At).Dot(cut.Across) : (point - tip + outward * (joins ? 1 : 0)).Dot(outward);
            outside = Math.Max(outside, Math.Max(
                Beyond(start ? JoinOnto(other, road, false) : null, course[0], -head, start),
                Beyond(end ? JoinOnto(other, road, true) : null, course[^1], tail, end)));
            clearance = Math.Min(clearance, outside);
        }
        return clearance;
    }

    private static Vector2 Closest(Vector2 point, Vector2 from, Vector2 to)
    {
        var line = to - from; var t = line.LengthSquared() < 1e-6f ? 0 : Math.Clamp((point - from).Dot(line) / line.LengthSquared(), 0, 1);
        return from + line * t;
    }

    /// <summary>The roads, bridges and streets to build, and how far rocks must keep from them.</summary>
    private sealed class RoadPlan(RoadMap map, float[] distance)
    {
        public RoadMap Map { get; } = map;
        public float Distance(Vector2 point) => distance[Node(point)];
    }

    /// <summary>Joins the settlements by roads, a minimum spanning tree with one extra link, and leads one or two roads off the map.
    /// Roads climb gently on a cut-and-filled bed, keep off standing water and cross rivers, and in the Archipelago the sea, on bridges;
    /// streets crossing a river get bridges too.</summary>
    private static RoadPlan GenerateRoads(Random random, float[] relief, IReadOnlyList<TerrainStreet> streets, IReadOnlyList<TerrainBuilding> buildings, LiquidPlan liquids)
    {
        var count = relief.Length;
        var map = liquids.Map;
        LiquidShape? Shape(int index) => map.Owners[index] >= 0 ? map.Bodies[map.Owners[index]].Shape : null;
        bool Wet(int index) => Shape(index) is LiquidShape.River or LiquidShape.Sea || liquids.Channel[index];
        // A street running into a river or the sea ends on dry ground a sample short of it; one crossing a river midway is bridged.
        streets = streets.Select(lane =>
        {
            var course = lane.Course; int first = 0, last = course.Count - 1;
            while (first <= last && Wet(Node(course[first]))) first++;
            while (last >= first && Wet(Node(course[last]))) last--;
            if (first > 0) first++;
            if (last < course.Count - 1) last--;
            return (last - first) * 10 >= 40 ? lane with { Course = course.Skip(first).Take(last - first + 1).ToArray() } : null;
        }).OfType<TerrainStreet>().ToArray();
        var lakeNear = new bool[count];
        for (var index = 0; index < count; index++)
            if (Shape(index) == LiquidShape.Lake)
            {
                lakeNear[index] = true;
                foreach (var next in Neighbours(index % GridSize, index / GridSize)) lakeNear[next] = true;
            }
        // Liquid surfaces within two cells: cutting a road never lowers ground beside liquid beneath it.
        var floor = new float[count]; Array.Fill(floor, float.NegativeInfinity);
        for (var index = 0; index < count; index++)
            if (map.Kinds[index] >= 0)
            {
                int x = index % GridSize, z = index / GridSize;
                for (var dz = -2; dz <= 2; dz++) for (var dx = -2; dx <= 2; dx++)
                    if (x + dx is >= 0 and < GridSize && z + dz is >= 0 and < GridSize)
                        floor[Index(x + dx, z + dz)] = Math.Max(floor[Index(x + dx, z + dz)], map.Surfaces[index] + .5f);
            }
        // Roads keep clear of buildings, leaving the ground they stand on alone, and meet the settlements' streets.
        // Every node whose height shapes the ground under a building, the corners of the triangles beneath it, keeps its height.
        var interior = new bool[count]; var footing = new bool[count];
        foreach (var building in buildings)
        {
            var reach = building.Reach + CellSize * 2;
            var (minX, minZ) = Cell(building.Center - new Vector2(reach, reach)); var (maxX, maxZ) = Cell(building.Center + new Vector2(reach, reach));
            for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
            {
                var distance = building.DistanceTo(Point(Index(x, z)));
                if (distance <= RoadWidth / 2 + 5) interior[Index(x, z)] = true;
                if (distance <= CellSize * 1.5f) footing[Index(x, z)] = true;
            }
        }
        var owner = new int[count]; Array.Fill(owner, -1);
        foreach (var lane in streets)
            foreach (var point in lane.Course)
            {
                var (minX, minZ) = Cell(point - new Vector2(CellSize * 2, CellSize * 2)); var (maxX, maxZ) = Cell(point + new Vector2(CellSize * 2, CellSize * 2));
                for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
                {
                    var distance = Point(Index(x, z)).DistanceTo(point);
                    if (distance <= CellSize * .75f) owner[Index(x, z)] = lane.Cluster;
                    // Every node whose height shapes the ground under the street keeps it.
                    if (distance <= CellSize * 1.5f) footing[Index(x, z)] = true;
                }
            }
        var street = owner.Select(cluster => cluster >= 0).ToArray();
        var settled = DistanceTo(index => street[index] || footing[index]);
        var settlements = streets.Select(lane => lane.Cluster).Distinct().ToArray();
        var centres = settlements.Select(cluster => streets.Where(lane => lane.Cluster == cluster).SelectMany(lane => lane.Course).ToArray())
            .Select(points => points.Aggregate(Vector2.Zero, (sum, point) => sum + point) / points.Length).ToArray();
        bool Interior(int index) => interior[index];
        bool Ring(int index, int settlement) => owner[index] == settlements[settlement] && !interior[index];
        static bool Border(int index) => index % GridSize is 0 or GridSize - 1 || index / GridSize is 0 or GridSize - 1;
        var paved = new bool[count];
        var roads = new List<TerrainRoad>(); var bridges = new List<TerrainBridge>();

        float Step(int from, int to)
        {
            // A road leaves the map edge at once rather than running along it.
            if (lakeNear[to] || Interior(to) || Border(to)) return float.PositiveInfinity;
            var length = Point(from).DistanceTo(Point(to));
            var grade = Math.Abs(relief[to] - relief[from]) / length;
            var edge = CombatRules.ArenaHalfSize - Math.Max(Math.Abs(Point(to).X), Math.Abs(Point(to).Y));
            var cost = length * (1 + 10 * grade + (grade > .3f ? 20 : 0)) * (1 + 2 * Math.Clamp(1 - edge / 300, 0, 1));
            if (paved[to]) return cost * .5f;
            // A road meets a settlement's streets rather than running along them.
            if (street[from] && street[to]) cost *= 8;
            if (Shape(to) == LiquidShape.Sea) cost *= 3;
            else if (Wet(to)) cost *= 4;
            // Each new bridge costs as much as a kilometre of road, so a road takes any shorter detour around the liquid instead.
            return Wet(to) && !Wet(from) ? cost + BridgeDetour : cost;
        }
        // Where a route reaches an existing road it ends on that road's centreline; where it reaches a settlement, on the middle of the
        // street it meets. The road (or -1) and settlement (or -1) each end lands on tell a short hop off and back onto the same one.
        (Vector2 Point, int Road, int Settlement) Anchor(int index)
        {
            var point = Point(index);
            for (var p = 0; p < settlements.Length; p++)
            {
                if (!Ring(index, p)) continue;
                var middle = streets.Where(lane => lane.Cluster == settlements[p]).SelectMany(lane => lane.Course.Zip(lane.Course.Skip(1)))
                    .Select(segment => Closest(point, segment.First, segment.Second)).MinBy(on => on.DistanceSquaredTo(point));
                return (middle, -1, p);
            }
            var best = (Point: point, Road: -1, Settlement: -1); var nearest = float.PositiveInfinity;
            for (var r = 0; r < roads.Count; r++)
                foreach (var (from, to) in roads[r].Course.Zip(roads[r].Course.Skip(1)))
                    if (Closest(point, from, to) is var on && on.DistanceTo(point) < nearest) { nearest = on.DistanceTo(point); best = (on, r, -1); }
            return nearest <= RoadWidth / 2 + CellSize * 1.5f ? best : (point, -1, -1);
        }
        // The route's stretches over open ground, each from the road or street it leaves to the one it meets, so no road runs along another.
        List<List<Vector2>>? Route(int start, Func<int, bool> goal, Vector2? target)
        {
            var route = Search(start, goal, target, Step);
            if (route is null) return null;
            bool Covered(int index) => paved[index] || street[index] && !interior[index];
            var stretches = new List<List<Vector2>>();
            for (var i = 0; i < route.Count; i++)
            {
                if (Covered(route[i])) continue;
                var first = i;
                while (i + 1 < route.Count && !Covered(route[i + 1])) i++;
                var run = route.GetRange(first, i - first + 1);
                (Vector2 Point, int Road, int Settlement)? from = first > 0 ? Anchor(route[first - 1]) : null, to = i + 1 < route.Count ? Anchor(route[i + 1]) : null;
                // A short hop off a road or street and back onto the same one is left to the road already there.
                if (from is { } a && to is { } b && run.Count < 5 && (a.Road >= 0 && a.Road == b.Road || a.Settlement >= 0 && a.Settlement == b.Settlement)) continue;
                // Every other grid node, corners cut four times: the grid's stair-steps become curves.
                var raw = run.Select(Point).ToList();
                var kept = run.Where((_, k) => k % 2 == 0 || k == run.Count - 1).Select(Point).ToList();
                if (from is { } head) { raw.Insert(0, head.Point); kept.Insert(0, head.Point); }
                if (to is { } tail) { raw.Add(tail.Point); kept.Add(tail.Point); }
                if (kept.Count < 2) continue;
                var smooth = Resample(Smooth(kept, 4), 10);
                // A cut corner that clips liquid the route itself kept clear of returns to the route, rather than needing a bridge.
                var crossings = run.Where(Wet).Select(Point).ToArray();
                for (var s = 1; s < smooth.Count - 1; s++)
                    if (Wet(Node(smooth[s])) && !crossings.Any(point => point.DistanceTo(smooth[s]) <= CellSize * 1.5f))
                        smooth[s] = raw.Zip(raw.Skip(1)).Select(segment => Closest(smooth[s], segment.First, segment.Second)).MinBy(point => point.DistanceTo(smooth[s]));
                // Both ends land exactly where they meet a road or street.
                var course = Resample(smooth, 10);
                course[0] = kept[0]; course[^1] = kept[^1];
                stretches.Add(course);
            }
            return stretches;
        }

        // Lays a road along its course: bridges where it crosses liquid, a graded bed elsewhere. False when a span is too long;
        // a check alone only tests that.
        bool Lay(List<Vector2> samples, bool check = false)
        {
            var n = samples.Count;
            if (n < 3) return false;
            var wet = samples.Select(point => Wet(Node(point))).ToArray();
            var spans = new List<(int From, int To)>();
            for (var s = 0; s < n; s++)
            {
                if (!wet[s]) continue;
                var start = s;
                while (s + 1 < n && wet[s + 1]) s++;
                if (spans.Count > 0 && start - spans[^1].To <= 6) spans[^1] = (spans[^1].From, s);
                else spans.Add((start, s));
            }
            // A road grazing a dry stretch of river trench, with no liquid under it, keeps to its bed rather than building a bridge.
            spans = spans.Where(span => Enumerable.Range(span.From, span.To - span.From + 1).Any(s => !float.IsNaN(map.Surfaces[Node(samples[s])]))).ToList();
            // A deck lands on dry ground a sample beyond the liquid at each end.
            spans = spans.Select(span => (span.From - 1, span.To + 1)).ToList();
            if (spans.Any(span => span.Item1 < 1 || span.Item2 > n - 2)) return false;
            var sea = spans.Select(span => Enumerable.Range(span.Item1, span.Item2 - span.Item1 + 1).Any(s => Shape(Node(samples[s])) == LiquidShape.Sea)).ToArray();
            for (var i = 0; i < spans.Count; i++)
                if (samples[spans[i].Item1].DistanceTo(samples[spans[i].Item2]) > (sea[i] ? SeaSpan : RiverSpan)) return false;
            if (check) return true;
            var inSpan = new int[n]; Array.Fill(inSpan, -1);
            for (var i = 0; i < spans.Count; i++) for (var s = spans[i].Item1 + 1; s < spans[i].Item2; s++) inSpan[s] = i;
            // The bed follows the ground, smoothed, and climbs no steeper than RoadGrade: half cut through rises, half filled over dips.
            var ground = samples.Select(point => Sample(relief, point)).ToArray();
            var height = (float[])ground.Clone();
            foreach (var (from, to) in spans)
                for (var s = from + 1; s < to; s++) height[s] = Mathf.Lerp(ground[from], ground[to], (s - from) / (float)(to - from));
            for (var pass = 0; pass < 3; pass++)
            {
                var smooth = (float[])height.Clone();
                for (var s = 2; s < n - 2; s++) if (inSpan[s] < 0) smooth[s] = (height[s - 1] + 2 * height[s] + height[s + 1]) / 4;
                height = smooth;
            }
            var cut = (float[])height.Clone(); var fill = (float[])height.Clone();
            for (var s = 1; s < n; s++) { cut[s] = Math.Min(cut[s], cut[s - 1] + RoadGrade * 10); fill[s] = Math.Max(fill[s], fill[s - 1] - RoadGrade * 10); }
            for (var s = n - 2; s >= 0; s--) { cut[s] = Math.Min(cut[s], cut[s + 1] + RoadGrade * 10); fill[s] = Math.Max(fill[s], fill[s + 1] - RoadGrade * 10); }
            for (var s = 0; s < n; s++) height[s] = (cut[s] + fill[s]) / 2;
            // Decks stand at least 4 m over the liquid; their approaches ramp up to them.
            for (var i = 0; i < spans.Count; i++)
            {
                var top = Enumerable.Range(spans[i].Item1, spans[i].Item2 - spans[i].Item1 + 1).Select(s => samples[s])
                    .Select(point => map.Surfaces[Node(point)]).Where(surface => !float.IsNaN(surface)).DefaultIfEmpty(float.NegativeInfinity).Max() + 4;
                height[spans[i].Item1] = Math.Max(height[spans[i].Item1], top); height[spans[i].Item2] = Math.Max(height[spans[i].Item2], top);
            }
            for (var s = 1; s < n; s++) if (inSpan[s] < 0) height[s] = Math.Max(height[s], height[s - 1] - RoadGrade * 10);
            for (var s = n - 2; s >= 0; s--) if (inSpan[s] < 0) height[s] = Math.Max(height[s], height[s + 1] - RoadGrade * 10);
            // Cut and fill the bed, with banks at RoadBank, leaving streets, the ground under buildings, liquid, river trenches and the roads already there alone.
            var laid = (bool[])paved.Clone();
            var nearest = new int[count]; Array.Fill(nearest, -1);
            var distance = new float[count]; Array.Fill(distance, float.PositiveInfinity);
            var reach = RoadWidth / 2 + 60;
            for (var s = 0; s < n; s++)
            {
                if (inSpan[s] >= 0) continue;
                var (minX, minZ) = Cell(samples[s] - new Vector2(reach, reach)); var (maxX, maxZ) = Cell(samples[s] + new Vector2(reach, reach));
                for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
                {
                    var index = Index(x, z); var d = Point(index).DistanceTo(samples[s]);
                    if (d < distance[index]) { distance[index] = d; nearest[index] = s; }
                }
            }
            for (var index = 0; index < count; index++)
            {
                if (nearest[index] < 0 || distance[index] > reach || map.Kinds[index] >= 0 || liquids.Channel[index] || street[index] || footing[index] || laid[index]) continue;
                var bed = height[nearest[index]]; var bank = Math.Max(0, distance[index] - RoadWidth / 2) * RoadBank;
                // Near a street or a building, whose ground stays as it is, the earthworks fade out rather than leave a step.
                var graded = Math.Max(Math.Clamp(relief[index], bed - bank, bed + bank), floor[index]);
                relief[index] = Mathf.Lerp(relief[index], graded, Mathf.SmoothStep(0, 1, Math.Clamp(settled[index] / SettledBlend, 0, 1)));
                paved[index] = paved[index] || distance[index] <= RoadWidth / 2 + CellSize / 2;
            }
            for (var i = 0; i < spans.Count; i++)
            {
                var (from, to) = spans[i];
                var over = Enumerable.Range(from, to - from + 1).Select(s => map.Kinds[Node(samples[s])]).Where(kind => kind >= 0).DefaultIfEmpty((sbyte)TerrainKind.Water).First();
                // A second road over the same crossing shares the bridge already there.
                if (!bridges.Any(bridge => Math.Min(bridge.From.DistanceTo(samples[from]) + bridge.To.DistanceTo(samples[to]),
                        bridge.From.DistanceTo(samples[to]) + bridge.To.DistanceTo(samples[from])) <= 120))
                    bridges.Add(new(samples[from], samples[to], height[from], height[to], (TerrainKind)over));
                foreach (var s in Enumerable.Range(from, to - from + 1)) paved[Node(samples[s])] = true;
            }
            roads.Add(new(samples.Where(Inside).ToArray()));
            return true;
        }

        // The settlements' minimum spanning tree, by distance between their streets' centres, and the shortest link left over.
        var links = new List<(int A, int B)>();
        var joined = new List<int> { 0 };
        while (joined.Count < settlements.Length)
        {
            var (a, b) = joined.SelectMany(a => Enumerable.Range(0, settlements.Length).Where(b => !joined.Contains(b)).Select(b => (a, b)))
                .MinBy(link => centres[link.a].DistanceSquaredTo(centres[link.b]));
            links.Add((a, b)); joined.Add(b);
        }
        var extra = Enumerable.Range(0, settlements.Length).SelectMany(a => Enumerable.Range(a + 1, settlements.Length - a - 1).Select(b => (a, b)))
            .Where(link => !links.Contains(link) && !links.Contains((link.b, link.a)))
            .OrderBy(link => centres[link.a].DistanceSquaredTo(centres[link.b])).Take(1);
        foreach (var (a, b) in links.Concat(extra))
        {
            var start = Enumerable.Range(0, count).Where(index => Ring(index, a) && !Wet(index) && !lakeNear[index])
                .OrderBy(index => Point(index).DistanceSquaredTo(centres[b])).DefaultIfEmpty(-1).First();
            if (start < 0) continue;
            // A link whose every stretch can be laid is built; one needing too long a bridge is not.
            var stretches = Route(start, index => Ring(index, b), centres[b]);
            if (stretches is not null && stretches.All(stretch => stretch.Count < 3 || Lay(stretch, check: true)))
                foreach (var stretch in stretches.Where(stretch => stretch.Count >= 3)) Lay(stretch);
        }
        // Through roads: from a map edge to the nearest road or street.
        var through = 1 + random.Next(2);
        for (var tries = 0; tries < 16 && through > 0; tries++)
        {
            var t = random.NextSingle() * 4; var side = (int)t; var along = (int)((.1f + (t - side) * .8f) * (GridSize - 1));
            var start = side switch { 0 => Index(along, 0), 1 => Index(GridSize - 1, along), 2 => Index(along, GridSize - 1), _ => Index(0, along) };
            if (Wet(start) || lakeNear[start]) continue;
            // The search stops at the first road or street it reaches, so a through road is one stretch.
            if (Route(start, index => !Border(index) && (paved[index] || street[index] && !interior[index]), null) is not [var course]) continue;
            // The road runs on to the very edge.
            var edge = Point(start); var outward = Math.Abs(edge.X) >= Math.Abs(edge.Y) ? new Vector2(Math.Sign(edge.X), 0) : new Vector2(0, Math.Sign(edge.Y));
            course.Insert(0, edge + outward * 20);
            if (Lay(course)) through--;
        }
        // Streets crossing a river get bridges, level with the street at each end.
        foreach (var lane in streets.Select(lane => lane.Course))
        {
            var wet = lane.Select(point => Wet(Node(point))).ToArray();
            for (var s = 0; s < lane.Count; s++)
            {
                if (!wet[s]) continue;
                var start = s;
                while (s + 1 < lane.Count && wet[s + 1]) s++;
                if (start < 1 || s > lane.Count - 2) continue;
                var over = map.Kinds[Node(lane[(start + s) / 2])];
                bridges.Add(new(lane[start - 1], lane[s + 1], Sample(relief, lane[start - 1]), Sample(relief, lane[s + 1]), over >= 0 ? (TerrainKind)over : TerrainKind.Water));
            }
        }
        foreach (var bridge in bridges)
            for (var along = 0f; along <= bridge.Length; along += 10) paved[Node(bridge.From.Lerp(bridge.To, along / Math.Max(bridge.Length, 1)))] = true;
        return new(new([.. roads], [.. bridges], [.. streets]), DistanceTo(index => paved[index] || street[index]));
    }
}
