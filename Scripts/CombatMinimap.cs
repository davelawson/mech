using Godot;

namespace Mech;

/// <summary>The minimap: the whole arena, north up, with every mech the player can see, lost contacts, the mission's places, pings and the part of the
/// battlefield on screen. Clicking or dragging on it carries the camera there. It shows nothing the battlefield would not.</summary>
public partial class CombatMinimap : Control
{
    public CombatViewport Battlefield { get; set; } = null!;
    /// <summary>Pixels along each side of the terrain picture.</summary>
    private const int Samples = 96;
    private BattlefieldTerrain? _pictured;
    private ImageTexture? _picture;
    private bool _dragging;

    public CombatMinimap()
    {
        MouseFilter = MouseFilterEnum.Stop; ClipContents = true; MouseDefaultCursorShape = CursorShape.PointingHand;
        FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
    }
    /// <summary>Where a battlefield point lies on the map.</summary>
    public Vector2 MapPoint(Vector2 ground) => (ground / (2 * CombatRules.ArenaHalfSize) + Vector2.One * .5f) * Size;
    /// <summary>The battlefield point at a place on the map.</summary>
    public Vector2 GroundAt(Vector2 at) => (at / Size.Max(Vector2.One) - Vector2.One * .5f) * 2 * CombatRules.ArenaHalfSize;

    /// <summary>Paints a battle's terrain: the biome's ground lit from the northwest and shaded by its woods, its cliffs in dark rock, its
    /// liquids, rocks, roads and buildings.</summary>
    public void Display(CombatSimulation simulation)
    {
        var terrain = simulation.Terrain;
        if (_pictured == terrain) return;
        _pictured = terrain;
        var palette = BattlefieldTerrainView.For(terrain.Biome);
        var image = Image.CreateEmpty(Samples, Samples, false, Image.Format.Rgb8);
        var step = 2 * CombatRules.ArenaHalfSize / Samples;
        for (var y = 0; y < Samples; y++) for (var x = 0; x < Samples; x++)
        {
            var at = new Vector2((x + .5f) * step, (y + .5f) * step) - Vector2.One * CombatRules.ArenaHalfSize;
            Color color;
            if (terrain.Contains(TerrainKind.Lava, at)) color = new Color("c8501e");
            else if (terrain.LiquidAt(at) is not null || terrain.Contains(TerrainKind.Water, at) || terrain.Contains(TerrainKind.DeepWater, at) || terrain.Contains(TerrainKind.Ice, at))
                color = palette.Water;
            else if (terrain.OnRoad(at)) color = palette.Grid.Darkened(.25f);
            else if (terrain.Contains(TerrainKind.Rock, at)) color = palette.Rock;
            else if (Cliff(terrain, at, step)) color = palette.Steep.Darkened(.6f);
            else
            {
                var height = terrain.GroundAt(at);
                var slope = terrain.GroundAt(at + new Vector2(step, step) * .5f) - terrain.GroundAt(at - new Vector2(step, step) * .5f);
                color = palette.Low.Lerp(palette.High, Math.Clamp(height / palette.HighAt, 0, 1));
                color = slope > 0 ? color.Lightened(Math.Min(.25f, slope * .012f)) : color.Darkened(Math.Min(.35f, -slope * .014f));
                color = color.Lerp(palette.Forest, .85f * terrain.WoodlandAt(at));
            }
            // Dimmed, so the marks on it stand out on every biome.
            image.SetPixel(x, y, color.Darkened(.3f));
        }
        foreach (var building in terrain.Buildings)
        {
            var at = (building.Center + Vector2.One * CombatRules.ArenaHalfSize) / step;
            if (at.X >= 0 && at.Y >= 0 && at.X < Samples && at.Y < Samples) image.SetPixel((int)at.X, (int)at.Y, new Color("2c2b2a"));
        }
        _picture = ImageTexture.CreateFromImage(image); QueueRedraw();
    }
    /// <summary>Whether any of a grid of points across a pixel's ground lies on a cliff, so even a narrow cliff shows.</summary>
    private static bool Cliff(BattlefieldTerrain terrain, Vector2 at, float step)
    {
        for (var i = 0; i < 4; i++) for (var j = 0; j < 4; j++)
        {
            var point = at + new Vector2((i + .5f) / 4 - .5f, (j + .5f) / 4 - .5f) * step;
            if (terrain.Cliff(point) && terrain.LiquidAt(point) is null) return true;
        }
        return false;
    }
    public override void _Process(double delta) { if (IsVisibleInTree()) QueueRedraw(); }
    public override void _GuiInput(InputEvent input)
    {
        if (Battlefield is not { CommandsEnabled: true, Simulation: not null }) { _dragging = false; return; }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            _dragging = button.Pressed;
            if (button.Pressed) Battlefield.CentreOn(GroundAt(button.Position));
        }
        else if (input is InputEventMouseMotion motion && _dragging) Battlefield.CentreOn(GroundAt(motion.Position));
        AcceptEvent();
    }
    /// <summary>The uncovered battlefield's corners on the ground: the part of the arena on screen.</summary>
    internal Vector2[] ViewOutline()
    {
        if (Battlefield.ShoulderMech is not null) return [];
        var area = Battlefield.SafeArea;
        return [.. new[] { area.Position, new Vector2(area.End.X, area.Position.Y), area.End, new Vector2(area.Position.X, area.End.Y) }
            .Select(corner => MapPoint(Battlefield.LevelPoint(corner)))];
    }
    public override void _Draw()
    {
        var area = new Rect2(Vector2.Zero, Size);
        if (_picture is not null) DrawTextureRect(_picture, area, false); else DrawRect(area, Ui.Background);
        if (Battlefield?.Simulation is not { } battle) return;
        var scale = Size.X / (2 * CombatRules.ArenaHalfSize);
        void Place(Vector2 at, float radius, Color color, float width)
        { DrawArc(MapPoint(at), radius * scale, 0, Mathf.Tau, 24, CombatViewport.Casing, width + 1.5f, true); DrawArc(MapPoint(at), radius * scale, 0, Mathf.Tau, 24, color, width, true); }
        foreach (var zone in battle.ControlZones)
            Place(zone.Center, zone.Radius, zone.Contested ? Ui.Gold : zone.Owner == CombatSide.Friendly ? ControlZoneBar.CompanyColor : ControlZoneBar.OppositionColor, 1.5f);
        if (battle.Patrol is { } patrol)
            for (var i = 0; i < patrol.Layout.Locations.Length; i++)
                Place(patrol.Layout.Locations[i], Math.Max(CombatRules.PatrolVisitRadius, 5 / Math.Max(.0001f, scale)), i == patrol.Layout.PatrolPoints ? CombatViewport.ExtractionColor
                    : i < patrol.Visited ? CombatViewport.PatrolVisited : i == patrol.Visited ? Ui.Gold : Ui.Muted, 1.5f);
        if (battle.Drop is { } drop)
        {
            void Zone(DropZone zone, Color color)
            {
                var corners = zone.Corners.Select(MapPoint).ToArray();
                DrawColoredPolygon(corners, new Color(color, .25f)); DrawPolyline([.. corners, corners[0]], color, 1, true);
            }
            Zone(drop.Zone, CombatViewport.DropZoneColor);
            if (drop.EnemyZone is { } enemyZone) Zone(enemyZone, CombatViewport.EnemyDropZoneColor);
            foreach (var site in drop.Sites)
                if (site.Site is { } at) Place(at, CombatRules.DropSiteRadius, MechModel.TeamColor(CombatSide.Friendly, site.Slot), 1.5f);
        }
        if (ViewOutline() is { Length: 4 } view) DrawPolyline([.. view, view[0]], new Color(1, 1, 1, .85f), 1, true);
        foreach (var contact in battle.Contacts(CombatSide.Friendly).Values.Where(item => !item.Detected))
            DrawArc(MapPoint(contact.LastKnownPosition), 3, 0, Mathf.Tau, 12, MechModel.TeamColor(CombatSide.Enemy), 1, true);
        foreach (var unit in battle.Units.Where(Battlefield.Shown).OrderBy(unit => !unit.Defeated))
        {
            var at = MapPoint(unit.Position); var color = unit.Defeated ? Ui.Muted : MechModel.TeamColor(unit.Side, unit.Lance);
            DrawCircle(at, 4, new Color(CombatViewport.Casing, 1)); DrawCircle(at, 3, color);
            if (Battlefield.Selection.Contains(unit.Id)) DrawArc(at, 6, 0, Mathf.Tau, 20, Ui.Gold, 1.5f, true);
        }
        foreach (var ping in Battlefield.Pings) DrawArc(MapPoint(ping.Point), 8, 0, Mathf.Tau, 20, ping.Color, 2, true);
        DrawRect(area, Ui.Line, false, 2);
    }
}
