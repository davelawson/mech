using Godot;

namespace Mech;

/// <summary>Battle controls reference, toggled with ? (Shift+/). It is not a modal: the battle keeps running and every
/// order and hotkey still works while it is open.</summary>
public partial class CombatControlsPanel : PanelContainer
{
    public event Action? CloseRequested;
    public Button CloseButton { get; private set; } = null!;
    private VBoxContainer _body = null!;
    private bool? _coop;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Line));
        var column = new VBoxContainer(); AddChild(column);
        var header = new HBoxContainer(); column.AddChild(header);
        var title = Ui.Label(header, "CONTROLS  [?]", 14, Ui.Gold); title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CloseButton = Ui.Button(header, "×"); CloseButton.TooltipText = "Hide controls [?]";
        CloseButton.Pressed += () => CloseRequested?.Invoke();
        _body = RosterUi.Scroll(column, margin: 6);
        Display(false);
        Hide();
    }

    /// <summary>Fills the reference; co-op battles add the ping and the leader-only speed notes.</summary>
    public void Display(bool coop)
    {
        if (_body is null || _coop == coop) return;
        _coop = coop; RosterUi.Clear(_body);
        Section("SELECTION",
            ("Click / drag", "Select a friendly mech / box-select a group"),
            ("Shift+click", "Add to or remove from the selection"),
            ("1–4 / Shift+1–4", "Select / toggle a deployment slot (or click its card, which shows its number)"),
            ("5", "Select the whole lance"),
            ("Click an enemy", "Inspect it; the friendly selection stays as the range reference"),
            ("Hover an enemy", "Each selected mech's range to it and best shot: the weapon, its chance to hit and how many weapons bear, or why none does"),
            ("Hover the paperdoll", "Systems installed in that location, by condition"));
        (string, string)[] orders =
        [
            ("Right-click ground", "Move there"),
            ("Right-click enemy", "Set it as the priority target"),
            ("Right-click friendly", "Follow it"),
            ("Alt / Ctrl+right-click", "The same, also setting Walk / Run"),
            ("Shift+right-click", "Queue a Move or Follow behind the other orders (up to 20 waiting)"),
            ("Z", "Stop and clear orders"),
            ("J, then right-click", "Jump to the ground point, within each mech's range circle (Escape cancels)"),
            ("✕ by the priority", "Sidebar: drop the selection's priority target"),
        ];
        Section("ORDERS", coop ? [.. orders, ("V", "Ping the ground under the cursor for every player")] : orders);
        Section("FIRING AND WEAPONS",
            ("G / F", "Hold fire / Fire at will"),
            ("R", "Cycle the selection's rings: sensor range, weapon range (a circle per maximum range, in hangar weapon colours), "
                + "firing arcs (a wedge per mount arc and range). The command strip's button does the same."),
            ("Weapon toggles", "The WEAPONS list in the sidebar switches each weapon of the primary selection on or off, with its hit chance, shots left and a bar that fills as it reloads. "
                + "A disabled weapon stays off whatever the orders; it is not weapon loss and comes back on when toggled."),
            ("Ammo gauge", "The yellow gauge under the speed gauge shows ammunition left. Drag its pointer to set ammo economy for the selection: "
                + "fully left, ammo weapons fire freely; each step right accepts one less penalty modifier (range, movement, cover, heat, "
                + "damage), until fully right fires only shots with no net penalty. Energy weapons are unaffected."));
        Section("HEAT LIMIT",
            ("Drag / click heat bar", "Set the heat limit (0–60) on the sidebar paperdoll's heat bar, for the whole selection, "
                + "shut-down mechs included, also while paused."),
            ("", "Weapons and jumps wait while heat is above the limit. A volley may carry heat past it. Every mech starts at 20."));
        Section("SPEED",
            ("Speed gauge", "Drag or click the gauge under the sidebar paperdoll to set the selection's desired speed, "
                + "from 10 km/h up to the running speed (it snaps to the walk and run notches). Hover it for the actual and desired speed."),
            ("X / C", "Set the desired speed to the walking / running speed"),
            ("", "Walking or running is read from actual speed: faster than walking speed counts as running for heat and aim."),
            ("Maintain Range", "Tick the box to keep the slider's distance from the priority target when there is no Move or "
                + "Follow order. The slider sets that distance, applied when you let go."),
            ("Space", coop ? "Pause or resume (your own pause; the battle waits while any player holds one)" : "Pause or resume"),
            (", / .", "Run at 1x / fast-forward at 4x" + (coop ? " (your own pick; the battle runs at 4x only once every player picks it)" : "")),
            ("", "Orders can be given while paused."));
        Section("STRESS AND EJECTION",
            ("Stress", "Each MechWarrior is Calm, Steady, Excited, Stressed or Panicked, shown on the unit card and above the paperdoll. "
                + "A nerve check every 5 s (2d6 + Grit + heat, damage, injuries, being shot at, losses, being outnumbered) moves it a step. "
                + "Stressed plays every skill but Grit 1 worse, Panicked 2. No pilot grows Stressed before their mech is damaged. "
                + "A Panicked pilot who fails again may eject, but only once their mech has taken internal damage."),
            ("", "Pull stressed pilots out of the fight: not being shot at calms them."),
            ("Eject", "Sidebar button, pressed twice to confirm: the pilot ejects, injured but alive, and the mech is left disabled. "
                + "A destroyed center torso always ejects the pilot."),
            ("Surrender", "An enemy that loses every weapon, or is crippled and losing, may offer to surrender. The battle pauses: "
                + (coop ? "the leader " : "") + "Accept takes the pilot hostage (no salvage of that mech); Refuse makes an unarmed mech flee."));
        Section("CAMERA",
            ("WASD / arrows / middle-drag", "Pan (hold Shift for 5× speed)"),
            ("Wheel", "Zoom about the cursor (scrolls a panel under it)"),
            ("Minimap", "Click or drag to carry the camera there"),
            ("Right-drag, Q/E, Shift+middle-drag", "Rotate"),
            ("T", "Shoulder view: look over the next selected mech's shoulder, then back overhead. Lines to detected enemies show "
                + "which sight lines are clear (green) or stopped by terrain (red, with a cross). Moving the camera returns overhead."),
            ("Backtick (`)", "Frame the selection"),
            ("Home", "Arena overview"));
        Section("BATTLEFIELD MARKS",
            ("Bars over a mech", "Its condition: as long as the armour and structure left, coloured by the worse of head and center torso. "
                + "Beneath it, thinner, a friendly's heat. An enemy's shows once its details are known."),
            ("Icons", "Zoomed out, arrowheads are friendlies, diamonds enemies and crosses wrecks; click them as you would the mech"),
            ("Edge arrows", "Mechs in the fight but off screen"));
        Section("PANELS",
            ("?", "Show or hide these controls (the battle keeps running)"),
            ("~ (Shift+`)", "Show or hide the battle log"),
            ("M", "Show or hide the minimap"),
            ("Command strip", "The buttons above the unit cards: Stop, Walk, Run, Jump, rings, view, log and these controls, each with its hotkey"),
            ("Alerts", "What just happened, beside the sidebar: click a line to carry the camera there. The Combat menu can pause the battle "
                + "on first contact, when one of your mechs is crippled, or when one of your pilots panics."),
            ("Escape", "Close these controls; otherwise open the combat menu"));
    }

    private void Section(string heading, params (string Input, string Action)[] rows)
    {
        RosterUi.Text(_body, heading, 12, Ui.Gold);
        var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 4);
        _body.AddChild(grid);
        foreach (var (input, action) in rows)
        {
            var key = RosterUi.Text(grid, input, 12, Ui.Gold); key.CustomMinimumSize = new Vector2(110, 0);
            key.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            var text = RosterUi.Text(grid, action, 12); text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            text.VerticalAlignment = VerticalAlignment.Top;
        }
    }
}
