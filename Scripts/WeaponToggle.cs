using Godot;

namespace Mech;

/// <summary>A weapon's row in the details panel: its on/off switch, with its to-hit calculation as the tooltip.</summary>
public partial class WeaponToggle : CheckButton
{
    private readonly Func<ToHitReadout> _readout = null!;
    public WeaponToggle() { }
    /// <param name="index">The row's place in the list. Godot tells tooltips apart by text alone, so it keeps the rows of two
    /// like-named weapons distinct; <see cref="_MakeCustomTooltip"/> replaces the text itself.</param>
    public WeaponToggle(CombatWeapon weapon, int index, Func<ToHitReadout> readout)
    {
        _readout = readout; ButtonPressed = weapon.Enabled; AutowrapMode = TextServer.AutowrapMode.WordSmart;
        TooltipText = $"{weapon.Spec.Name} {index + 1}";
    }
    public override GodotObject? _MakeCustomTooltip(string forText) => new ToHitTooltip(_readout);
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
