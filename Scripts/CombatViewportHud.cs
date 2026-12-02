using Godot;

namespace Mech;

/// <summary>The battlefield's screen-space overlay (see docs/combat-design.md): dark casing under every mark so it reads on any ground, labels
/// with condition bars that keep clear of one another, icons once mechs are too small to see, markers for what lies off screen, the shot preview,
/// and framing that keeps its subject out from under the panels.</summary>
public partial class CombatViewport
{
    // Dark casing: marks keep their own colour, and a dark edge under them keeps them readable on snow and sand.
    public static readonly Color Casing = new(.04f, .06f, .08f, .8f);
    private const float CasingWidth = 2.5f;
    private static readonly Color TextCasing = new("101820");
    /// <summary>The casing under a mark: as faded as the mark, but firmer, since it carries the contrast.</summary>
    private static Color CasingFor(Color color) => new(Casing, Casing.A * Math.Min(1, color.A * 1.4f));
    private void CasedLine(Vector2 from, Vector2 to, Color color, float width)
    { DrawLine(from, to, CasingFor(color), width + CasingWidth, true); DrawLine(from, to, color, width, true); }
    private void CasedPolyline(Vector2[] points, Color color, float width)
    { DrawPolyline(points, CasingFor(color), width + CasingWidth, true); DrawPolyline(points, color, width, true); }
    private void CasedArc(Vector2 at, float radius, Color color, float width, int segments = 32)
    { DrawArc(at, radius, 0, Mathf.Tau, segments, CasingFor(color), width + CasingWidth, true); DrawArc(at, radius, 0, Mathf.Tau, segments, color, width, true); }
    private void CasedDot(Vector2 at, float radius, Color color) { DrawCircle(at, radius + 1.25f, CasingFor(color)); DrawCircle(at, radius, color); }
    private void CasedDashes(Vector2 from, Vector2 to, Color color, float width, float dash)
    { DrawLine(from, to, new Color(Casing, Casing.A * .6f), width + CasingWidth, true); DrawDashedLine(from, to, color, width, dash, true); }
    private void OutlinedText(Font font, Vector2 at, string text, int size, Color color)
    {
        DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, 4, new Color(TextCasing, color.A));
        DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
    }

    private Rect2? _safeArea;
    /// <summary>The part of the battlefield no panel covers, in local coordinates; the whole view until the HUD sets it. Framing centres here.</summary>
    public Rect2 SafeArea { get => _safeArea ?? new Rect2(Vector2.Zero, Size); set => _safeArea = value; }
    /// <summary>The centre of the uncovered battlefield, where framed points come to rest.</summary>
    public Vector2 ViewCenter => SafeArea.GetCenter();

    /// <summary>Points the camera so a battlefield point lies at <see cref="ViewCenter"/>, at the present zoom and angle.</summary>
    private void Frame(Vector2 point)
    {
        FocusOn(point); UpdateCamera();
        var offset = ViewCenter - Size / 2;
        if (offset != Vector2.Zero) SlideView(-offset * Camera.Size / Math.Max(1, Size.Y), bounded: false);
    }
    /// <summary>Carries the camera to a battlefield point at once, keeping zoom and angle, as a click on the minimap does.</summary>
    public void CentreOn(Vector2 point)
    {
        if (Simulation is null) return;
        LeaveShoulderView(); _glideTime = -1; Frame(InArena(point));
    }
    private static Vector2 InArena(Vector2 point)
    {
        var half = CombatRules.ArenaHalfSize;
        return new(Math.Clamp(point.X, -half, half), Math.Clamp(point.Y, -half, half));
    }
    /// <summary>Moves the view across the camera plane, in metres right and down, and rests the pivot on the ground beneath its new centre.</summary>
    private void SlideView(Vector2 metres, bool bounded = true)
    {
        PivotOnto(_focus + Camera.Basis.X * metres.X - Camera.Basis.Y * metres.Y, bounded);
        UpdateCamera();
    }
    /// <summary>Rests the pivot on the ground along the view axis through a point; with an orthographic camera that slide leaves the picture
    /// unchanged. A bounded pivot stays inside the arena, or no further out than framing already took it.</summary>
    private void PivotOnto(Vector3 axis, bool bounded)
    {
        var half = CombatRules.ArenaHalfSize; var horizontal = Mathf.Cos(_pitch);
        var limit = bounded ? new Vector2(Math.Max(half, Math.Abs(_focus.X)), Math.Max(half, Math.Abs(_focus.Z))) : Vector2.Inf;
        var view = -new Vector3(Mathf.Sin(_yaw) * horizontal, Mathf.Sin(_pitch), Mathf.Cos(_yaw) * horizontal);
        var origin = axis - view * OrbitRadius;
        // Beyond the arena there is no ground to rest on, only the level of the pivot.
        var level = axis + view * ((_focus.Y - axis.Y) / view.Y);
        var hit = Simulation?.Terrain.RayDistance(origin, view, Camera.Far) is { } distance ? origin + view * distance : level;
        if (Math.Abs(hit.X) > half || Math.Abs(hit.Z) > half) hit = level;
        if (Math.Abs(hit.X) <= limit.X && Math.Abs(hit.Z) <= limit.Y) _focus = hit;
        else FocusOn(new Vector2(Math.Clamp(hit.X, -limit.X, limit.X), Math.Clamp(hit.Z, -limit.Y, limit.Y)));
    }
    /// <summary>The point of the pivot's level under a screen point, off the arena included.</summary>
    public Vector2 LevelPoint(Vector2 screen)
    {
        var from = Camera.ProjectRayOrigin(screen * _surface.Density); var direction = Camera.ProjectRayNormal(screen * _surface.Density);
        var point = from + direction * ((_focus.Y - from.Y) / direction.Y);
        return new(point.X, point.Z);
    }
    /// <summary>Zooms the overhead camera, keeping the ground under a screen point where it is.</summary>
    private void ZoomAt(float factor, Vector2 at)
    {
        var before = Camera.Size;
        Camera.Size = Math.Clamp(before * factor, MinimumZoom, 8400);
        // A glide keeps its course; only the zoom changes.
        if (Gliding || Camera.Size == before) { QueueRedraw(); return; }
        SlideView((at - Size / 2) * (before - Camera.Size) / Math.Max(1, Size.Y));
    }

    /// <summary>Metres across one pixel of the overhead view beyond which mechs are too small to make out, and icons stand in for them.</summary>
    public const float IconMetresPerPixel = 2.6f;
    /// <summary>The view is zoomed out far enough for icons.</summary>
    public bool IconsShown => ShoulderMech is null && Camera.Size / Math.Max(1, Size.Y) > IconMetresPerPixel;
    private const float IconRadius = 7, IconPickRadius = 11;
    /// <summary>The shown mech whose icon is under a point, the nearest first; null while icons are not shown.</summary>
    private CombatUnit? PickIcon(Vector2 at) => !IconsShown ? null
        : Simulation!.Units.Where(Shown).Select(unit => (Unit: unit, Distance: ScreenPoint(unit.Position).DistanceTo(at)))
            .Where(item => item.Distance <= IconPickRadius).OrderBy(item => item.Unit.Defeated).ThenBy(item => item.Distance).Select(item => item.Unit).FirstOrDefault();
    /// <summary>A friendly's icon is an arrowhead along its heading, an enemy's a diamond, and a defeated mech's a grey cross.</summary>
    private void DrawIcon(CombatUnit unit)
    {
        var at = ScreenPoint(unit.Position);
        if (unit.Defeated)
        {
            var arm = new Vector2(5, 5);
            CasedLine(at - arm, at + arm, Ui.Muted, 2); CasedLine(at + new Vector2(-arm.X, arm.Y), at + new Vector2(arm.X, -arm.Y), Ui.Muted, 2);
            return;
        }
        Vector2[] shape;
        if (unit.Side == CombatSide.Friendly)
        {
            var heading = (ScreenPoint(unit.Position + unit.Facing * 60) - at).Normalized();
            if (heading == Vector2.Zero) heading = Vector2.Up;
            var across = heading.Orthogonal();
            shape = [at + heading * IconRadius * 1.3f, at - heading * IconRadius + across * IconRadius, at - heading * IconRadius * .4f, at - heading * IconRadius - across * IconRadius];
        }
        else shape = [at + Vector2.Up * IconRadius, at + Vector2.Right * IconRadius, at + Vector2.Down * IconRadius, at + Vector2.Left * IconRadius];
        DrawColoredPolygon(shape, MechModel.TeamColor(unit.Side, unit.Lance));
        DrawPolyline([.. shape, shape[0]], Casing, 2, true);
    }

    /// <summary>A mech's label: its text and, for a friendly, its stress face, over its condition bar and a friendly's heat bar, and
    /// at the bottom a row of speed and jank icons, one per whole point of each.</summary>
    internal sealed class MechLabel
    {
        public required CombatUnit Unit { get; init; }
        public required string Text { get; init; }
        public required Color Color { get; init; }
        /// <summary>The point above the mech the label stands on when nothing is in its way.</summary>
        public required Vector2 Anchor { get; init; }
        public required Vector2 Size { get; init; }
        public required float TextWidth { get; init; }
        public bool Stress { get; init; }
        public bool Condition { get; init; }
        public bool Heat { get; init; }
        public int SpeedIcons { get; init; }
        public int JankIcons { get; init; }
        public Rect2 Rect { get; set; }
    }
    private const float LabelText = 15, ConditionHeight = 4, HeatHeight = 2, StressIconSize = 14, StressIconGap = 3;
    /// <summary>The evasiveness row's icons, the gap between two icons of a kind, and between the speed and jank icons.</summary>
    internal const float EvasivenessIconSize = 10, EvasivenessIconGap = 1, EvasivenessGroupGap = 4;
    private static float EvasivenessRowWidth(int speed, int jank) =>
        (speed + jank) * (EvasivenessIconSize + EvasivenessIconGap) - (speed + jank > 0 ? EvasivenessIconGap : 0)
        + (speed > 0 && jank > 0 ? EvasivenessGroupGap - EvasivenessIconGap : 0);
    /// <summary>The condition bar's width over a mech, and a heat bar's beneath it.</summary>
    public const float LabelBarWidth = 44;
    private List<MechLabel> _labels = [];
    /// <summary>The labels as last drawn, each where it ended up.</summary>
    internal IReadOnlyList<MechLabel> Labels => _labels;
    private MechLabel? LabelFor(CombatUnit unit, Color color, Font font)
    {
        var over = Ground(unit.Position, _models[unit.Id].Height + 4.5f * CombatRules.BodyScale);
        if (!InFront(over)) return null;
        var friendly = unit.Side == CombatSide.Friendly;
        var detailed = friendly || Simulation!.DetailsVisible(CombatSide.Friendly, unit.Id);
        // Friendlies show only their callsign; enemies show their chassis.
        var text = friendly ? unit.Warrior.Callsign : InspectedEnemy == unit.Id && detailed ? unit.Spec.DisplayName : unit.Spec.Chassis;
        // A white flag marks a surrendered mech; a fleeing one says so.
        if (unit.Surrendered) { text = $"⚑ {text}"; color = Colors.White; }
        else if (unit.Fleeing) text += " · Fleeing";
        // A wreck reads as destroyed even though its pilot ejected; only an intact empty mech says so.
        else if (unit.Ejected && unit.Status != CombatStatus.Destroyed) text += " · Ejected";
        // Enemy stress is never shown, and an enemy's condition only once its details are.
        var stress = friendly && !unit.Defeated; var condition = detailed && !unit.Defeated; var heat = friendly && !unit.Defeated;
        // Every mech still in the fight shows its evasiveness, whatever is known of its details.
        var speedIcons = unit.Defeated ? 0 : CombatRules.EvasivenessIcons(unit.SpeedEvasiveness);
        var jankIcons = unit.Defeated ? 0 : CombatRules.EvasivenessIcons(unit.JankEvasiveness);
        var width = font.GetStringSize(text, fontSize: 12).X;
        var block = new Vector2(Math.Max(Math.Max(width + (stress ? StressIconGap + StressIconSize : 0), condition ? LabelBarWidth + 2 : 0),
                EvasivenessRowWidth(speedIcons, jankIcons)),
            LabelText + (condition ? ConditionHeight + 2 : 0) + (heat ? HeatHeight + 1 : 0) + (speedIcons + jankIcons > 0 ? EvasivenessIconSize + 2 : 0));
        var anchor = Unproject(over);
        if (IconsShown) anchor = new(anchor.X, Math.Min(anchor.Y, ScreenPoint(unit.Position).Y - IconRadius - 5));
        return new() { Unit = unit, Text = text, Color = color, Anchor = anchor, Size = block, TextWidth = width, Stress = stress, Condition = condition, Heat = heat,
            SpeedIcons = speedIcons, JankIcons = jankIcons,
            Rect = new Rect2(anchor.X - block.X / 2, anchor.Y - block.Y, block.X, block.Y) };
    }
    /// <summary>Lifts each label clear of those nearer the bottom of the screen.</summary>
    internal static void Spread(IReadOnlyList<MechLabel> labels)
    {
        var placed = new List<Rect2>();
        foreach (var label in labels.OrderByDescending(item => item.Anchor.Y).ThenBy(item => item.Anchor.X))
        {
            var rect = label.Rect;
            for (var i = 0; i < labels.Count; i++)
            {
                var blocking = placed.Where(other => other.Grow(1).Intersects(rect)).ToArray();
                if (blocking.Length == 0) break;
                rect.Position = new(rect.Position.X, blocking.Min(other => other.Position.Y) - rect.Size.Y - 2);
            }
            label.Rect = rect; placed.Add(rect);
        }
    }
    /// <summary>Green while the head and center torso are mostly whole, then yellow, orange and red as the worse of them goes.</summary>
    public static Color ConditionBarColor(CombatUnit unit) => unit.VitalFraction switch
    {
        > .75f => CombatPaperdoll.Healthy, > .5f => CombatPaperdoll.LightDamage, > .25f => CombatPaperdoll.ModerateDamage, _ => CombatPaperdoll.CriticalDamage
    };
    private void DrawLabels(Font font)
    {
        // A lifted label keeps a thin line down to its mech, beneath every label.
        foreach (var label in _labels)
            if (label.Anchor.Y - label.Rect.End.Y > 10) CasedLine(new(label.Anchor.X, label.Rect.End.Y + 1), label.Anchor, new Color(label.Color, .6f), 1);
        foreach (var label in _labels)
        {
            var rect = label.Rect; var unit = label.Unit;
            var at = new Vector2(rect.GetCenter().X - (label.TextWidth + (label.Stress ? StressIconGap + StressIconSize : 0)) / 2, rect.Position.Y + 11);
            OutlinedText(font, at, label.Text, 12, label.Color);
            if (label.Stress)
                DrawTextureRect(CombatPaperdoll.StressIcon(unit.Stress), new Rect2(at + new Vector2(label.TextWidth + StressIconGap, -StressIconSize + 2),
                    new Vector2(StressIconSize, StressIconSize)), false, CombatPaperdoll.StressColor(unit.Stress));
            DrawEvasiveness(label);
            if (!label.Condition) continue;
            var left = rect.GetCenter().X - LabelBarWidth / 2; var top = rect.Position.Y + LabelText;
            DrawRect(new Rect2(left - 1, top - 1, LabelBarWidth + 2, ConditionHeight + 2 + (label.Heat ? HeatHeight + 1 : 0)), new Color(TextCasing, .9f));
            DrawRect(new Rect2(left, top, LabelBarWidth * unit.ConditionFraction, ConditionHeight), ConditionBarColor(unit));
            if (!label.Heat) continue;
            var heatColor = unit.Shutdown ? new Color("ed735e") : unit.Heat >= CombatRules.HotHeat ? new Color("e7a185") : unit.Heat >= CombatRules.WarmHeat ? Ui.Gold : Ui.Muted;
            DrawRect(new Rect2(left, top + ConditionHeight + 1, LabelBarWidth * CombatPaperdoll.HeatFraction(unit), HeatHeight), heatColor);
        }
    }

    /// <summary>The label's bottom row, beneath its bars: a speed icon per whole point of speed evasiveness, then a jank icon
    /// per whole point of jank evasiveness, centred, each on a dark edge.</summary>
    private void DrawEvasiveness(MechLabel label)
    {
        if (label.SpeedIcons + label.JankIcons == 0) return;
        var rect = label.Rect;
        var top = rect.Position.Y + LabelText + (label.Condition ? ConditionHeight + 2 : 0) + (label.Heat ? HeatHeight + 1 : 0) + 1;
        var x = rect.GetCenter().X - EvasivenessRowWidth(label.SpeedIcons, label.JankIcons) / 2;
        var size = new Vector2(EvasivenessIconSize, EvasivenessIconSize);
        void Icons(int count, bool jank)
        {
            var (icon, tint) = CombatPaperdoll.EvasivenessIcon(jank);
            for (var i = 0; i < count; i++, x += EvasivenessIconSize + EvasivenessIconGap)
            {
                foreach (var offset in new[] { Vector2.Left, Vector2.Right, Vector2.Up, Vector2.Down })
                    DrawTextureRect(icon, new Rect2(new Vector2(x, top) + offset, size), false, new Color(TextCasing, .9f));
                DrawTextureRect(icon, new Rect2(new Vector2(x, top), size), false, tint);
            }
        }
        Icons(label.SpeedIcons, false);
        if (label.SpeedIcons > 0 && label.JankIcons > 0) x += EvasivenessGroupGap - EvasivenessIconGap;
        Icons(label.JankIcons, true);
    }

    /// <summary>How far inside the uncovered battlefield's edge a marker sits; more at the top, under the time panel.</summary>
    private const float EdgeInset = 16, EdgeTop = 84;
    /// <summary>An arrow at the edge of the view for each friendly and detected enemy still in the fight but off screen.</summary>
    internal IReadOnlyList<(CombatUnit Unit, Vector2 At, Vector2 Direction)> EdgeMarkers
    {
        get
        {
            if (Simulation is null || ShoulderMech is not null || Simulation.Drop is not null) return [];
            var area = SafeArea; var inner = new Rect2(area.Position + new Vector2(EdgeInset, EdgeTop), (area.Size - new Vector2(EdgeInset * 2, EdgeTop + EdgeInset)).Max(Vector2.One));
            var centre = inner.GetCenter();
            return Simulation.Units.Where(unit => !unit.Defeated && Shown(unit)).Select(unit => (unit, at: ScreenPoint(unit.Position)))
                .Where(item => !area.HasPoint(item.at)).Select(item =>
                {
                    var away = item.at - centre;
                    var reach = Math.Min(inner.Size.X / 2 / Math.Max(.001f, Math.Abs(away.X)), inner.Size.Y / 2 / Math.Max(.001f, Math.Abs(away.Y)));
                    return (item.unit, centre + away * Math.Min(1, reach), away.Normalized());
                }).ToArray();
        }
    }
    private void DrawEdgeMarkers()
    {
        foreach (var (unit, at, direction) in EdgeMarkers)
        {
            var across = direction.Orthogonal() * 6;
            Vector2[] arrow = [at + direction * 9, at - direction * 4 + across, at - direction * 4 - across];
            DrawColoredPolygon(arrow, MechModel.TeamColor(unit.Side, unit.Lance));
            DrawPolyline([.. arrow, arrow[0]], Selection.Contains(unit.Id) ? Ui.Gold : Casing, 2, true);
        }
    }

    private ShotPreview[] _previews = [];
    private string? _previewTarget;
    private double _previewedAt = double.MinValue;
    private const double PreviewSeconds = .15;
    /// <summary>What each selected friendly could fire at the enemy under the pointer, looked up a few times a second.</summary>
    public IReadOnlyList<ShotPreview> ShotPreviews
    {
        get
        {
            var ranges = HoverRanges;
            if (ranges.Count == 0) { _previewTarget = null; return _previews = []; }
            var target = ranges[0].Enemy;
            if (_previewTarget == target.Id && Now - _previewedAt < PreviewSeconds && _previews.Select(item => item.Shooter).SequenceEqual(ranges.Select(item => item.Friendly)))
                return _previews;
            _previewTarget = target.Id; _previewedAt = Now;
            return _previews = [.. ranges.Select(item => Simulation!.PreviewShot(item.Friendly, target))];
        }
    }
    private static readonly Color PreviewLine = new("9cdae3");
    /// <summary>A line from each selected friendly to the enemy under the pointer, and a box beside it with what each could fire.</summary>
    private void DrawShotPreviews(Font font)
    {
        var previews = ShotPreviews;
        if (previews.Count == 0) return;
        var target = previews[0].Target;
        foreach (var preview in previews)
            if (ScreenLine(Ground(preview.Shooter.Position, BattlefieldTerrain.EyeHeight), Ground(target.Position, BattlefieldTerrain.EyeHeight)) is { } line)
                CasedDashes(line.From, line.To, new Color(preview.Best is null ? SightBlocked : PreviewLine, .9f), 2, 7);
        const int size = 12; const float row = 16, pad = 6;
        // A defeated enemy has nothing to shoot at; only the ranges are worth a line.
        var rows = previews.Select(item => (Name: item.Shooter.Warrior.Callsign, Range: FormattableString.Invariant($"{item.Distance:0} m"),
            Shot: target.Defeated ? target.Status.ToString() : item.Text, Clear: item.Best is not null && !target.Defeated)).ToArray();
        float Width(string text) => font.GetStringSize(text, fontSize: size).X;
        var title = $"{(Simulation!.DetailsVisible(CombatSide.Friendly, target.Id) ? target.Spec.DisplayName : target.Spec.Chassis)} · {target.Spec.Tonnage}t";
        var names = rows.Max(item => Width(item.Name)) + 10; var distances = rows.Max(item => Width(item.Range)) + 10;
        var box = new Vector2(Math.Max(Width(title), names + distances + rows.Max(item => Width(item.Shot))) + pad * 2, row * (rows.Length + 1) + pad * 2 - 2);
        var area = SafeArea; var beside = ScreenPoint(target.Position) + new Vector2(26, 14);
        var limit = (area.End - box - new Vector2(4, 4)).Max(area.Position + new Vector2(4, 4));
        var at = beside.Clamp(area.Position + new Vector2(4, 4), limit);
        DrawRect(new Rect2(at, box), new Color(0, 0, 0, .78f)); DrawRect(new Rect2(at, box), Ui.Line, false, 1);
        DrawString(font, at + new Vector2(pad, pad + 10), title, HorizontalAlignment.Left, -1, size, MechModel.TeamColor(CombatSide.Enemy));
        for (var i = 0; i < rows.Length; i++)
        {
            var line = at + new Vector2(pad, pad + 10 + row * (i + 1));
            DrawString(font, line, rows[i].Name, HorizontalAlignment.Left, -1, size, Ui.Gold);
            DrawString(font, line + new Vector2(names, 0), rows[i].Range, HorizontalAlignment.Left, -1, size, Ui.Text);
            DrawString(font, line + new Vector2(names + distances, 0), rows[i].Shot, HorizontalAlignment.Left, -1, size, rows[i].Clear ? SightClear : SightBlocked);
        }
    }
}
