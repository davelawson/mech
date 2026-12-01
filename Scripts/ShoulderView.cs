using Godot;

namespace Mech;

/// <summary>Shoulder view (see docs/combat-design.md): a perspective camera over the shoulder of one selected mech, facing where
/// its torso points, with its sight line to every detected enemy. The overhead camera's own state is left alone, so leaving
/// the view restores it exactly.</summary>
public partial class CombatViewport
{
    public const float ShoulderFov = 65;
    /// <summary>Wheel limits: multiples of the camera's usual distance behind the mech.</summary>
    internal const float ShoulderNearest = .7f, ShoulderFarthest = 4;
    /// <summary>The camera's place from the mech's head, in mech heights: behind, to the right and above.</summary>
    private const float ShoulderBack = 1.25f, ShoulderRight = .45f, ShoulderUp = .15f, ShoulderHead = .95f;
    private static readonly float ShoulderPitch = Mathf.DegToRad(6);
    private static readonly float ShoulderLowest = Mathf.DegToRad(-35), ShoulderHighest = Mathf.DegToRad(60);
    /// <summary>How quickly the view catches up with the torso, per second.</summary>
    private const float ShoulderTurn = 5;
    /// <summary>The camera's clearance in metres from ground, rocks and buildings, and its near plane.</summary>
    private const float ShoulderClearance = 2, ShoulderNearPlane = 1;
    /// <summary>Overlay lines nearer the camera than this are cut off; they would otherwise be projected back to front.</summary>
    private const float OverlayDepth = 1;
    public static readonly Color SightClear = new("a8f0b0"), SightBlocked = new("e5735f");

    private float _shoulderYaw, _lookYaw, _lookPitch, _shoulderZoom = 1, _overheadNear;

    /// <summary>The mech the shoulder view follows, or null under the overhead camera.</summary>
    public string? ShoulderMech { get; private set; }

    private bool CanFollow(CombatUnit unit) => unit.Side == CombatSide.Friendly && !unit.Defeated && !unit.OffField && !Simulation!.AwaitingDrop(unit);
    /// <summary>The selected mechs the view can follow, in deployment order whatever order they were selected in.</summary>
    private string[] ShoulderGroup() => Simulation is null ? []
        : [.. Simulation.Units.Where(unit => Selection.Contains(unit.Id) && CanFollow(unit)).Select(unit => unit.Id)];

    /// <summary>T: the next selected mech's shoulder, or back to the overhead camera after the last.</summary>
    public void CycleShoulderView()
    {
        CancelDrag();
        var group = ShoulderGroup();
        var next = Array.IndexOf(group, ShoulderMech) + 1;
        if (next < group.Length) EnterShoulderView(group[next]); else LeaveShoulderView();
    }
    private void EnterShoulderView(string id)
    {
        if (ShoulderMech is null)
        {
            _overheadNear = Camera.Near; _shoulderZoom = 1;
            Camera.Projection = Camera3D.ProjectionType.Perspective; Camera.Fov = ShoulderFov; Camera.Near = ShoulderNearPlane;
            BattlefieldTerrainView.SetPerspectiveSky(_environment?.Environment, true);
        }
        ShoulderMech = id; _lookYaw = _lookPitch = 0;
        _shoulderYaw = TorsoYaw(Simulation!.Unit(id));
        UpdateCamera();
    }
    /// <summary>Restores the overhead camera as it was.</summary>
    public void LeaveShoulderView()
    {
        if (ShoulderMech is null) return;
        ShoulderMech = null;
        Camera.Projection = Camera3D.ProjectionType.Orthogonal; Camera.Near = _overheadNear;
        BattlefieldTerrainView.SetPerspectiveSky(_environment?.Environment, false);
        UpdateCamera();
    }
    private static float TorsoYaw(CombatUnit unit) => Mathf.Atan2(-unit.TorsoFacing.X, -unit.TorsoFacing.Y);

    private void AdvanceShoulderView(double delta)
    {
        if (ShoulderMech is null || Simulation is null) return;
        if (!CanFollow(Simulation.Unit(ShoulderMech))) { LeaveShoulderView(); return; }
        if (!Selection.Contains(ShoulderMech))
        {
            if (ShoulderGroup() is [var first, ..]) EnterShoulderView(first); else LeaveShoulderView();
            return;
        }
        _shoulderYaw = Mathf.LerpAngle(_shoulderYaw, TorsoYaw(Simulation.Unit(ShoulderMech)), 1 - Mathf.Exp(-ShoulderTurn * (float)delta));
        UpdateCamera();
    }
    private void PlaceShoulderCamera()
    {
        var unit = Simulation!.Unit(ShoulderMech!); var terrain = Simulation.Terrain; var height = _models[unit.Id].Height;
        var basis = Basis.FromEuler(new Vector3(-ShoulderPitch + _lookPitch, _shoulderYaw + _lookYaw, 0));
        var head = Ground(unit.Position, unit.Altitude + height * ShoulderHead);
        var reach = (basis.X * ShoulderRight + Vector3.Up * ShoulderUp + basis.Z * ShoulderBack * _shoulderZoom) * height;
        // Ground, a rock or a building behind the mech pulls the camera in, and up so the mech does not fill the view.
        var distance = reach.Length();
        var share = terrain.RayDistance(head, reach / distance, distance + ShoulderClearance) is { } hit
            ? Math.Clamp((hit - ShoulderClearance) / distance, 0, 1) : 1;
        var position = head + reach * share + Vector3.Up * (1 - share) * height * .45f;
        position.Y = Math.Max(position.Y, terrain.HeightAt(new Vector2(position.X, position.Z)) + ShoulderClearance);
        Camera.Transform = new Transform3D(basis, position);
    }
    /// <summary>Turns the view away from the torso's direction: positive yaw to the left, positive pitch up.</summary>
    private void Look(float yaw, float pitch)
    {
        _lookYaw += yaw;
        _lookPitch = Math.Clamp(_lookPitch + pitch, -ShoulderHighest + ShoulderPitch, -ShoulderLowest + ShoulderPitch);
        UpdateCamera();
    }
    private void ZoomShoulder(float factor)
    {
        _shoulderZoom = Math.Clamp(_shoulderZoom * factor, ShoulderNearest, ShoulderFarthest);
        UpdateCamera();
    }

    /// <summary>The followed mech's sight line to each detected enemy still in the fight: eye to eye as the simulation checks it,
    /// with how far along the line terrain stops it, or null when it is clear.</summary>
    public IReadOnlyList<(CombatUnit Enemy, Vector3 From, Vector3 To, float? BlockedAt)> SightLines
    {
        get
        {
            if (Simulation is null || ShoulderMech is null) return [];
            var mech = Simulation.Unit(ShoulderMech);
            return Simulation.Units.Where(unit => unit.Side == CombatSide.Enemy && !unit.Defeated && Shown(unit))
                .Select(enemy => (enemy, Eye(mech), Eye(enemy), Simulation.SightBlockedAt(mech, enemy))).ToArray();
        }
    }
    private Vector3 Eye(CombatUnit unit) => Ground(unit.Position, BattlefieldTerrain.EyeHeight + unit.Altitude);
    private void DrawSightLines()
    {
        foreach (var (_, from, to, blockedAt) in SightLines)
        {
            if (blockedAt is not { } blocked) { DrawWorldLine(from, to, new Color(SightClear, .9f), 2); continue; }
            var stop = from.Lerp(to, blocked); var color = new Color(SightBlocked, .75f);
            DrawWorldLine(from, stop, color, 2);
            if (!InFront(stop)) continue;
            // A cross marks where the line is stopped.
            var at = Unproject(stop); var arm = new Vector2(5, 5);
            CasedLine(at - arm, at + arm, SightBlocked, 2);
            CasedLine(at + new Vector2(-arm.X, arm.Y), at + new Vector2(arm.X, -arm.Y), SightBlocked, 2);
        }
    }

    private Vector3 Ground(Vector2 point, float height = 0) => World(point, (Simulation?.Terrain.HeightAt(point) ?? 0) + height);
    private float Depth(Vector3 world) => (world - Camera.Position).Dot(-Camera.Basis.Z);
    /// <summary>Whether a world point can be drawn: always under the overhead camera, only ahead of it in the shoulder view.</summary>
    private bool InFront(Vector3 world) => ShoulderMech is null || Depth(world) >= OverlayDepth;
    /// <summary>A world line on screen. The shoulder view keeps only the part ahead of the camera and near the screen.</summary>
    internal (Vector2 From, Vector2 To)? ScreenLine(Vector3 from, Vector3 to)
    {
        if (ShoulderMech is null) return (Unproject(from), Unproject(to));
        var start = Depth(from); var end = Depth(to);
        if (start < OverlayDepth && end < OverlayDepth) return null;
        if (start < OverlayDepth) from = from.Lerp(to, (OverlayDepth - start) / (end - start));
        else if (end < OverlayDepth) to = to.Lerp(from, (OverlayDepth - end) / (start - end));
        return ClipToScreen(Unproject(from), Unproject(to));
    }
    private (Vector2 From, Vector2 To)? ClipToScreen(Vector2 from, Vector2 to)
    {
        var bounds = new Rect2(Vector2.Zero, Size).Grow(100); var along = to - from;
        float enter = 0, exit = 1;
        for (var axis = 0; axis < 2; axis++)
        {
            var near = bounds.Position[axis] - from[axis]; var far = bounds.End[axis] - from[axis];
            if (Math.Abs(along[axis]) < 1e-5f) { if (near > 0 || far < 0) return null; continue; }
            enter = Math.Max(enter, Math.Min(near / along[axis], far / along[axis]));
            exit = Math.Min(exit, Math.Max(near / along[axis], far / along[axis]));
        }
        return enter < exit ? (from + along * enter, from + along * exit) : null;
    }
    /// <param name="cased">Whether a dark casing lies under the line; effects draw without one.</param>
    private void DrawWorldLine(Vector3 from, Vector3 to, Color color, float width, bool cased = true)
    {
        if (ScreenLine(from, to) is not { } line) return;
        if (cased) CasedLine(line.From, line.To, color, width); else DrawLine(line.From, line.To, color, width, true);
    }
    private void DrawWorldPolyline(IEnumerable<Vector3> world, Color color, float width, bool cased = true)
    {
        foreach (var run in ScreenRuns(world)) if (cased) CasedPolyline(run, color, width); else DrawPolyline(run, color, width, true);
    }
    /// <summary>The casing alone of a line drawn in several parts, so no part's casing lies over the one before it.</summary>
    private void DrawWorldCasing(IEnumerable<Vector3> world, Color color, float width)
    { foreach (var run in ScreenRuns(world)) DrawPolyline(run, CasingFor(color), width + CasingWidth, true); }
    /// <summary>A world polyline on screen. Each stretch left after clipping is its own run.</summary>
    private List<Vector2[]> ScreenRuns(IEnumerable<Vector3> world)
    {
        var points = world.ToArray();
        if (points.Length < 2) return [];
        if (ShoulderMech is null) return [points.Select(Unproject).ToArray()];
        var runs = new List<Vector2[]>(); var run = new List<Vector2>();
        void Flush() { if (run.Count > 1) runs.Add(run.ToArray()); run.Clear(); }
        for (var i = 1; i < points.Length; i++)
        {
            if (ScreenLine(points[i - 1], points[i]) is not { } line) { Flush(); continue; }
            if (run.Count > 0 && run[^1].DistanceSquaredTo(line.From) > .01f) Flush();
            if (run.Count == 0) run.Add(line.From);
            run.Add(line.To);
        }
        Flush();
        return runs;
    }
    private void DrawWorldCircle(Vector2 center, float radius, float height, int segments, Color color, float width) =>
        DrawWorldPolyline(Enumerable.Range(0, segments + 1)
            .Select(segment => Ground(center + Vector2.FromAngle(segment * Mathf.Tau / segments) * radius, height)), color, width);
}
