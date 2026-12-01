using Godot;

namespace Mech;

/// <summary>A weapon's row in the details panel, on one line: its on/off switch, name and location, its hit chance or why it is not firing, and
/// its shots, over a bar that fills as it reloads. Its to-hit calculation is the tooltip.</summary>
public partial class WeaponToggle : Button
{
    public const float RowHeight = 22;
    private const int FontSize = 12;
    private readonly Func<ToHitReadout> _readout = null!;
    private readonly CombatWeapon _weapon = null!;
    private string _status = "";
    private string? _chance;
    private int? _shots;
    private double _pendingUntil;
    /// <summary>The share of its cooldown the weapon has recovered; 1 when loaded.</summary>
    public float Loaded { get; private set; } = 1;
    /// <summary>The whole row in words, with the weapon's status in full.</summary>
    public string Summary => $"{Title} · {_status}" + (_shots is { } shots ? $" · {shots} shots" : "") + (_chance is { } chance ? $" · {chance} hit" : "");
    private string Title => $"{_weapon.Spec.Name}{(_weapon.Spec.Rear ? " (rear)" : "")} · {DraftCatalog.Abbreviation(_weapon.Spec.Location)}";
    public WeaponToggle() { }
    /// <param name="index">The row's place in the list. Godot tells tooltips apart by text alone, so it keeps the rows of two
    /// like-named weapons distinct; <see cref="_MakeCustomTooltip"/> replaces the text itself.</param>
    public WeaponToggle(CombatWeapon weapon, int index, Func<ToHitReadout> readout)
    {
        _weapon = weapon; _readout = readout; ToggleMode = true; ButtonPressed = weapon.Enabled; FocusMode = FocusModeEnum.None;
        CustomMinimumSize = new Vector2(0, RowHeight); SizeFlagsHorizontal = SizeFlags.ExpandFill;
        TooltipText = $"{weapon.Spec.Name} {index + 1}";
        foreach (var state in new[] { "normal", "pressed", "disabled" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        foreach (var state in new[] { "hover", "hover_pressed" }) AddThemeStyleboxOverride(state, new StyleBoxFlat { BgColor = new Color("262f25") });
        // An order takes a moment to reach the leader's battle and come back; the switch waits for it rather than flickering.
        Toggled += _ => { _pendingUntil = Time.GetTicksMsec() / 1000d + 1; QueueRedraw(); };
    }
    public override GodotObject? _MakeCustomTooltip(string forText) => new ToHitTooltip(_readout);

    /// <summary>Shows the weapon's state: its status, its hit chance against a target it has, and the shots left to an ammo weapon.</summary>
    public void Display(string status, string? chance, int? shots)
    {
        (_status, _chance, _shots) = (status, chance, shots);
        Loaded = (float)Math.Clamp(1 - _weapon.Remaining / Math.Max(.01, CombatRules.Cooldown(_weapon.Spec)), 0, 1);
        if (ButtonPressed == _weapon.Enabled) _pendingUntil = 0;
        else if (Time.GetTicksMsec() / 1000d >= _pendingUntil) SetPressedNoSignal(_weapon.Enabled);
        QueueRedraw();
    }
    /// <summary>A status shortened to fit beside the name; null when the hit chance says enough.</summary>
    public static string? ShortStatus(string status) => status switch
    {
        "Ready" => null, _ when status.StartsWith("Ready in", StringComparison.Ordinal) => null,
        "Thermal shutdown" => "Shutdown", "Out of ammunition" => "No ammo", "Line of fire blocked" => "Blocked", "Outside firing arc" => "Out of arc",
        "Turning to target" => "Turning", "Unavailable" => "Lost", CombatSimulation.TooHot => "Too hot",
        _ when status.StartsWith("Saving ammo", StringComparison.Ordinal) => "Saving ammo", _ => status
    };
    public override void _Draw()
    {
        if (_weapon is null) return;
        var font = ThemeDB.FallbackFont; var lost = Disabled; var baseline = (Size.Y - 3) / 2 + 4;
        var box = new Rect2(4, (Size.Y - 3 - 11) / 2, 11, 11);
        if (ButtonPressed && !lost) DrawRect(box.Grow(-2), CombatPaperdoll.Healthy);
        DrawRect(box, lost ? Ui.Line : Ui.Muted, false, 1);
        float Width(string text) => font.GetStringSize(text, fontSize: FontSize).X;
        var right = Size.X - 4;
        if (_shots is { } shots)
        {
            var text = $"×{shots}";
            DrawString(font, new(right - Width(text), baseline), text, HorizontalAlignment.Left, -1, FontSize, shots == 0 ? CombatPaperdoll.CriticalDamage : Ui.Muted);
        }
        right -= 36;
        var state = ShortStatus(_status) ?? _chance;
        if (state is not null)
        {
            // Having nothing to shoot at is no fault of the weapon's; everything else that holds it is worth a colour.
            var color = ShortStatus(_status) is null ? Ui.Text : lost || _status is "No target" or "Hold fire" or "Disabled" ? Ui.Muted : CombatPaperdoll.ModerateDamage;
            DrawString(font, new(right - Width(state), baseline), state, HorizontalAlignment.Left, -1, FontSize, color);
            right -= Width(state) + 8;
        }
        var nameColor = lost ? new Color(CombatPaperdoll.CriticalDamage, .7f) : ButtonPressed ? Ui.Text : Ui.Muted;
        // DrawString trims the name at the width it is given.
        DrawString(font, new(22, baseline), Title, HorizontalAlignment.Left, Math.Max(20, right - 22), FontSize, nameColor);
        var track = new Rect2(22, Size.Y - 4, Math.Max(1, Size.X - 26), 2);
        DrawRect(track, CombatPaperdoll.BarTrack);
        if (!lost) DrawRect(new Rect2(track.Position, new Vector2(track.Size.X * Loaded, track.Size.Y)), Loaded >= 1 ? CombatPaperdoll.Healthy : Ui.Gold);
    }
}

/// <summary>The to-hit tooltip, kept current while it is open.</summary>
public partial class ToHitTooltip : PanelContainer
{
    private readonly Func<ToHitReadout> _readout = null!;
    private readonly VBoxContainer _lines = new() { MouseFilter = MouseFilterEnum.Ignore };
    private ToHitReadout? _shown;
    public ToHitTooltip() { }
    public ToHitTooltip(Func<ToHitReadout> readout)
    {
        _readout = readout;
        // Solid, so the rows and battlefield behind it don't show through the figures.
        AddThemeStyleboxOverride("panel", Ui.Box(Ui.Background, Ui.Line));
        _lines.AddThemeConstantOverride("separation", 2); AddChild(_lines); Refresh();
    }
    public override void _Process(double delta)
    {
        // Let the tooltip's popup shrink as well as grow with its lines.
        if (Refresh() && GetParent() is Window popup) popup.ResetSize();
    }
    private bool Refresh()
    {
        var readout = _readout();
        if (_shown is { } shown && shown.Title == readout.Title && shown.Note == readout.Note && shown.Result == readout.Result
            && shown.Lines.SequenceEqual(readout.Lines)) return false;
        _shown = readout;
        foreach (var child in _lines.GetChildren()) { _lines.RemoveChild(child); child.QueueFree(); }
        Ui.Label(_lines, readout.Title, 12, Ui.Gold);
        if (readout.Note is { } note) Ui.Label(_lines, note, 12, Ui.Muted);
        if (readout.Lines.Count > 0)
        {
            var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
            grid.AddThemeConstantOverride("h_separation", 24); grid.AddThemeConstantOverride("v_separation", 2); _lines.AddChild(grid);
            foreach (var (label, value) in readout.Lines)
            {
                Ui.Label(grid, label, 12).SizeFlagsHorizontal = SizeFlags.ExpandFill;
                Ui.Label(grid, value, 12).HorizontalAlignment = HorizontalAlignment.Right;
            }
            _lines.AddChild(new HSeparator { MouseFilter = MouseFilterEnum.Ignore });
        }
        Ui.Label(_lines, readout.Result, 12, readout.Lines.Count > 0 ? Ui.Gold : Ui.Muted);
        return true;
    }
}
