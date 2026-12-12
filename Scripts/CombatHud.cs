using Godot;

namespace Mech;

/// <summary>The combat screen's alert feed, minimap, command strip, card readouts and enemy details (see docs/combat-design.md).</summary>
public partial class CombatScreen
{
    /// <summary>What just happened, beside the details panel.</summary>
    public CombatAlertFeed AlertFeed { get; private set; } = null!;
    public CombatMinimap Minimap { get; private set; } = null!;
    /// <summary>Whether the player wants the minimap; a short window gives its place to the details panel while that is open.</summary>
    public bool MinimapWanted { get; private set; } = true;
    private const float MinimapMinimumHeight = 680;
    /// <summary>The buttons above the unit cards, each with its hotkey.</summary>
    public HBoxContainer CommandStrip { get; private set; } = null!;
    public Button StopButton { get; private set; } = null!;
    public Button WalkButton { get; private set; } = null!;
    public Button RunButton { get; private set; } = null!;
    public Button JumpButton { get; private set; } = null!;
    public Button ViewButton { get; private set; } = null!;
    public Button LogButton { get; private set; } = null!;
    public Button HelpButton { get; private set; } = null!;
    public const float CommandStripHeight = 27;
    /// <summary>This machine's battle options, changed in the Combat menu.</summary>
    public CombatOptions Options { get; set; } = new();
    public event Action? OptionsChanged;
    /// <summary>The Combat menu's auto-pause boxes: first contact, a crippled mech, a panicking pilot.</summary>
    public CheckBox PauseOnContactBox { get; private set; } = null!;
    public CheckBox PauseOnCrippledBox { get; private set; } = null!;
    public CheckBox PauseOnPanicBox { get; private set; } = null!;
    private CombatAlertWatch? _watch;
    private bool _contactMade;
    /// <summary>Seconds each card has left to flash for an alert, by mech.</summary>
    private readonly Dictionary<string, double> _cardFlash = [];
    private const double CardFlashSeconds = 3;
    private static readonly StyleBoxFlat HudAlertBox = Ui.Box(new Color(.42f, .09f, .07f, .7f), new Color("ff6a5a"), 2);
    /// <summary>Whether a mech's card is flashing for an alert about it.</summary>
    public bool CardFlashing(string id) => _cardFlash.ContainsKey(id);

    private void CreateHud()
    {
        AlertFeed = new CombatAlertFeed(); AddChild(AlertFeed);
        AlertFeed.Chosen += ShowAlert;
        Minimap = new CombatMinimap { Battlefield = Battlefield }; AddChild(Minimap);
        CommandStrip = new HBoxContainer { FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled, MouseFilter = MouseFilterEnum.Ignore };
        CommandStrip.AddThemeConstantOverride("separation", 4); AddChild(CommandStrip);
        StopButton = StripButton("Stop [Z]", "Stop the selected mechs and clear their orders", StopUnits);
        WalkButton = StripButton("Walk [X]", "Set the desired speed to walking", () => Send(new MovementCommand([.. _selected], MovementMode.Walk)));
        RunButton = StripButton("Run [C]", "Set the desired speed to running", () => Send(new MovementCommand([.. _selected], MovementMode.Run)));
        JumpButton = StripButton("Jump [J]", "Jump: then right-click the landing point", ToggleJump);
        RangeOverlayButton = StripButton("", "Cycle the selection's rings: sensor range, weapon range, firing arcs", CycleRangeOverlay);
        ViewButton = StripButton("View [T]", "Look over the next selected mech's shoulder, then back overhead", () => { Battlefield.CycleShoulderView(); RefreshDetails(); });
        LogButton = StripButton("Log [~]", "Show or hide the battle log", ToggleBattleLog);
        HelpButton = StripButton("Help [?]", "Show or hide the controls", ToggleControls);
    }
    private Button StripButton(string text, string tooltip, Action press)
    {
        var button = Ui.Button(CommandStrip, text); button.TooltipText = tooltip; HudButton(button);
        // Tighter than other buttons, so the strip fits beside the details panel in the smallest window.
        foreach (var state in new[] { "normal", "disabled", "hover", "pressed", "hover_pressed" })
        {
            var box = (StyleBoxFlat)button.GetThemeStylebox(state).Duplicate(); box.ContentMarginLeft = box.ContentMarginRight = 8; box.ContentMarginTop = box.ContentMarginBottom = 3;
            button.AddThemeStyleboxOverride(state, box);
        }
        button.AddThemeFontSizeOverride("font_size", 12); button.CustomMinimumSize = new Vector2(0, CommandStripHeight);
        button.Pressed += press;
        return button;
    }
    /// <summary>Lays out the overlays that follow the cards and the details panel, and tells the battlefield what they leave uncovered.</summary>
    private void LayoutHud(float cardsTop, float sidebarLeft)
    {
        var strip = CommandStrip.GetCombinedMinimumSize();
        Ui.Place(CommandStrip, UnitCardGap, cardsTop - 6 - CommandStripHeight, Math.Max(0, Math.Min(strip.X, UnitBarWidth)), CommandStripHeight);
        Battlefield.SafeArea = new Rect2(0, 0, _sidebar.Visible ? sidebarLeft : Size.X, Math.Max(1, cardsTop - 6 - CommandStripHeight - 4));
        Minimap.Visible = ShowsMinimap;
        var map = Mathf.Round(Math.Clamp(Size.Y * .19f, 130, 190));
        Ui.Place(Minimap, Size.X - 8 - map, Size.Y - 8 - map, map, map);
        // Alerts sit beside the details panel, below the time panel and its notices where the window is too narrow to pass them.
        var width = Math.Clamp(Size.X * .2f, 200, 300); var right = (_sidebar.Visible ? sidebarLeft : Size.X) - 8;
        var below = right - width < _timePanel.Position.X + _timePanel.Size.X + 8;
        AlertFeed.Limit = Size.Y < MinimapMinimumHeight ? 3 : 6;
        Ui.Place(AlertFeed, right - width, below ? _timePanel.Position.Y + _timePanel.Size.Y + 44 : 8, width, AlertFeed.Limit * (CombatAlertFeed.LineHeight + CombatAlertFeed.LineGap));
    }
    private bool ShowsMinimap => MinimapWanted && Simulation is not null && Modal is not (CombatModal.OpponentSelection or CombatModal.ForceSelection)
        && (Size.Y >= MinimapMinimumHeight || !_sidebar.Visible);
    /// <summary>M: shows or hides the minimap.</summary>
    public void ToggleMinimap() { MinimapWanted = !MinimapWanted; Layout(); }
    /// <summary>Selects every mech of the player's lance still on the battlefield.</summary>
    public void SelectAll()
    {
        if (Simulation is null) return;
        Battlefield.CancelDrag(); Battlefield.InspectedEnemy = null;
        SelectUnits([.. OwnUnits.Where(unit => !unit.OffField && !unit.Defeated).Select(unit => unit.Id)], false);
    }

    private void StartAlerts(CombatSimulation simulation)
    {
        AlertFeed.Clear(); _cardFlash.Clear(); _contactMade = simulation.Contacts(CombatSide.Friendly).Count > 0;
        _watch = new CombatAlertWatch(simulation, Slot);
    }
    /// <summary>Looks for what happened since the last look: each alert joins the feed, flashes its mech's card and may pause the battle.</summary>
    private void RefreshAlerts()
    {
        if (_watch is null || Modal is CombatModal.Results) return;
        var pause = false;
        foreach (var alert in _watch.Poll())
        {
            if (alert.Voice is { } clip && SoundPlayer.For(this) is { } sound) { if (alert.Chatter) sound.TryVoice(clip); else sound.QueueVoice(clip); }
            // A Radio alert is only a MechWarrior's call: no line, flash or pause.
            if (alert.Kind == AlertKind.Radio) continue;
            AlertFeed.Add(alert);
            if (alert.UnitId is { } id && alert.Level is AlertLevel.Warning or AlertLevel.Critical) _cardFlash[alert.UnitId!] = CardFlashSeconds;
            // Contact pauses only for the first of the battle.
            pause |= Options.Pauses(alert.Kind) && (alert.Kind != AlertKind.Contact || !_contactMade);
            _contactMade |= alert.Kind == AlertKind.Contact;
        }
        if (pause && Simulation is { Outcome: CombatOutcome.Ongoing, Drop: null } battle && Modal == CombatModal.None && !battle.PauseHolds.Contains(Slot))
            Order(new PauseCommand(true));
    }
    private void AdvanceAlerts(double delta)
    {
        AlertFeed.Advance(delta);
        foreach (var (id, left) in _cardFlash.ToArray()) if (left <= delta) _cardFlash.Remove(id); else _cardFlash[id] = left - delta;
    }
    /// <summary>An alert's line: carries the camera to its mech, or where an enemy was last seen.</summary>
    public void ShowAlert(CombatAlert alert)
    {
        if (Simulation is null || alert.UnitId is not { } id) return;
        var unit = Simulation.Unit(id);
        if (unit.Side == CombatSide.Friendly) { if (!unit.OffField) Battlefield.GlideTo(unit.Position); }
        else if (Simulation.Contacts(CombatSide.Friendly).TryGetValue(id, out var contact))
            Battlefield.GlideTo(contact.Detected ? unit.Position : contact.LastKnownPosition);
    }
    /// <summary>The Combat menu's auto-pause boxes.</summary>
    private void AddAutoPause()
    {
        Ui.Label(_modalContent, "Pause automatically on", 14, Ui.Gold);
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 16); _modalContent.AddChild(row);
        CheckBox Box(string text, bool on, Action<bool> set)
        {
            var box = Ui.Outlined(new CheckBox { Text = text, ButtonPressed = on }); row.AddChild(box);
            box.Toggled += value => { set(value); OptionsChanged?.Invoke(); };
            return box;
        }
        PauseOnContactBox = Box("First contact", Options.PauseOnContact, value => Options.PauseOnContact = value);
        PauseOnCrippledBox = Box("Own mech crippled", Options.PauseOnCrippled, value => Options.PauseOnCrippled = value);
        PauseOnPanicBox = Box("Own pilot panicking", Options.PauseOnPanic, value => Options.PauseOnPanic = value);
    }

    private static void Mark(Button button, bool on) => button.AddThemeColorOverride("font_color", on ? Ui.Gold : Ui.Text);
    private void RefreshStrip(CombatUnit[] active)
    {
        var dropping = Simulation!.Drop is not null;
        StopButton.Disabled = WalkButton.Disabled = RunButton.Disabled = JumpButton.Disabled = active.Length == 0 || dropping;
        Mark(WalkButton, active.Length > 0 && active.All(unit => unit.Movement == MovementMode.Walk));
        Mark(RunButton, active.Length > 0 && active.All(unit => unit.Movement == MovementMode.Run));
        Mark(JumpButton, SettingJump); Mark(ViewButton, Battlefield.ShoulderMech is not null);
        Mark(LogButton, BattleLog.Visible); Mark(HelpButton, ControlsPanel.Visible);
        RangeOverlayButton.Text = RangeOverlayLabel(Battlefield.Overlay);
    }

    /// <summary>Each unit card's lines: what the mech is doing, what it shoots at, and its condition. Narrow cards have no room for them.</summary>
    public List<Label> UnitReadouts { get; } = [];
    /// <summary>Each unit card's hotkey.</summary>
    public List<Label> UnitHotkeys { get; } = [];
    private const float ReadoutMinimumWidth = 200, UnitDollShare = .54f;
    private void AddCardReadouts(Button card, int index)
    {
        var hotkey = Ui.Label(card, $"{index + 1}", 13, Ui.Gold); hotkey.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        hotkey.OffsetLeft = 7; hotkey.OffsetTop = 5; UnitHotkeys.Add(hotkey);
        var lines = Ui.Label(card, "", 12); lines.VerticalAlignment = VerticalAlignment.Top; lines.ClipText = true; lines.ClipContents = true;
        lines.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; UnitReadouts.Add(lines);
    }
    private void LayoutCardReadouts(float cardWidth)
    {
        var shown = cardWidth >= ReadoutMinimumWidth;
        for (var i = 0; i < UnitReadouts.Count; i++)
        {
            UnitDolls[i].OffsetRight = -6; UnitReadouts[i].Visible = shown;
            if (!shown) continue;
            // Short cards set their lines closer, so all of them stay inside.
            var tight = UnitDollHeight < 70;
            UnitReadouts[i].AddThemeFontSizeOverride("font_size", tight ? 10 : 12); UnitReadouts[i].AddThemeConstantOverride("line_spacing", tight ? 0 : 2);
            var split = Mathf.Round(cardWidth * UnitDollShare);
            UnitDolls[i].OffsetRight = split - cardWidth;
            Ui.Place(UnitReadouts[i], split + 6, UnitCardTextHeight, cardWidth - split - 12, UnitDollHeight);
        }
    }
    private void RefreshCardReadouts(int index, CombatUnit unit) => UnitReadouts[index].Text = Simulation!.LandsAt(unit) is not null ? Simulation.OrderText(unit)
        : unit.Defeated ? unit.Status.ToString()
        : string.Join("\n", new[] { Simulation!.OrderText(unit).Replace(" · ", "\n"), Simulation.TargetText(unit).Replace("Priority: ", "◎ "),
            $"Heat {unit.Heat:0} · {Mathf.CeilToInt(unit.ConditionFraction * 100)}%" }.Where(line => line.Length > 0));

    private readonly List<Label> _contactRanges = [];
    private readonly List<Label> _contactMarks = [];
    /// <summary>Each contact card's range and tonnage, in card order.</summary>
    public IReadOnlyList<Label> ContactRanges => _contactRanges;
    /// <summary>Each contact card's priority mark, shown while one of the player's mechs has it as priority target.</summary>
    public IReadOnlyList<Label> ContactMarks => _contactMarks;
    /// <summary>The mech contact ranges are measured from: the primary selection, or the player's nearest mech still in the fight.</summary>
    private float? RangeTo(Vector2 point)
    {
        if (_selected.FirstOrDefault() is { } id && Simulation!.Unit(id) is { Defeated: false } primary) return primary.Position.DistanceTo(point);
        var own = OwnUnits.Where(unit => !unit.Defeated).Select(unit => unit.Position.DistanceTo(point)).ToArray();
        return own.Length == 0 || Simulation!.Drop is not null ? null : own.Min();
    }
    private void RefreshContactReadouts(int index, CombatUnit enemy, CombatContact? contact)
    {
        var detected = contact?.Detected == true;
        _contactRanges[index].Text = enemy.Defeated ? enemy.Status.ToString()
            : !detected ? $"{Math.Max(0, Simulation!.Elapsed - (contact?.LastSeenAt ?? Simulation.Elapsed)):0} s ago"
            : (RangeTo(enemy.Position) is { } range ? $"{range:0} m · " : "") + $"{enemy.Spec.Tonnage}t";
        _contactMarks[index].Visible = !enemy.Defeated && OwnUnits.Any(unit => !unit.Defeated && unit.PriorityTarget == enemy.Id);
    }

    private Label _orderInfo = null!;
    private HBoxContainer _priorityRow = null!;
    private Label _priorityInfo = null!;
    /// <summary>Drops the selection's priority target; shown beside it while there is one.</summary>
    public Button ClearPriorityButton { get; private set; } = null!;
    private Label _enemyInfo = null!;
    /// <summary>The selection's orders and priority target.</summary>
    private void RefreshOrders(CombatUnit[] active)
    {
        var dropping = Simulation!.Drop is not null;
        _orderInfo.Visible = active.Length > 0 && !dropping;
        var orders = active.Select(Simulation.OrderText).Distinct().ToArray();
        // Mechs on the same kind of order rarely have the same way to go.
        var kinds = orders.Select(order => order.Split(" · ")[0]).Distinct().ToArray();
        _orderInfo.Text = orders.Length == 0 ? "" : orders.Length == 1 ? $"Order: {orders[0]}" : kinds.Length == 1 ? $"Orders: {kinds[0]}" : "Orders: mixed";
        var targets = active.Select(unit => unit.PriorityTarget).Distinct().ToArray();
        _priorityRow.Visible = !dropping && targets.Any(target => target is not null);
        _priorityInfo.Text = targets.Length > 1 ? "Priority: mixed" : targets is [{ } only] ? $"Priority: {Simulation.Unit(only).Spec.Chassis}" : "";
    }
    /// <summary>The mech stands on the battlefield: not inbound, awaiting its drop, extracted or fled.</summary>
    private bool OnField(CombatUnit unit) => unit.Status is not (CombatStatus.Inbound or CombatStatus.Extracted or CombatStatus.Fled)
        && !Simulation!.AwaitingDrop(unit);
    /// <summary>"Light vegetation" or "Heavy vegetation" on a line of its own while trees stand around a mech on the field; empty otherwise.</summary>
    private string VegetationText(CombatUnit unit) => !OnField(unit) ? "" : Simulation!.Vegetation(unit) switch
        {
            VegetationLevel.Heavy => "\nHeavy vegetation",
            VegetationLevel.Light => "\nLight vegetation",
            _ => "",
        };
    /// <summary>An inspected enemy's known weapons, and each selected mech's best shot at it. Weapons stay unknown until its details are.</summary>
    private string EnemyText(CombatUnit enemy, bool detailed)
    {
        var lines = new List<string>();
        var shooters = _selected.Select(Simulation!.Unit).Where(unit => !unit.Defeated).ToArray();
        if (shooters.Length > 0 && !enemy.Defeated)
        {
            lines.Add("YOUR BEST SHOTS");
            foreach (var shooter in shooters)
                lines.Add($"{shooter.Warrior.Callsign} · {Simulation.PreviewShot(shooter, enemy) switch { var shot => $"{shot.Distance:0} m · {shot.Text}" }}");
            lines.Add("");
        }
        if (!detailed) return string.Join("\n", lines).TrimEnd();
        lines.Add("KNOWN WEAPONS");
        foreach (var group in enemy.Weapons.GroupBy(weapon => (weapon.Spec.Name, weapon.Spec.Rear, weapon.MaximumRange, Intact: enemy.WeaponIntact(weapon)))
            .OrderByDescending(group => group.Key.Intact).ThenByDescending(group => group.Key.MaximumRange))
            lines.Add($"{(group.Count() > 1 ? $"{group.Count()} × " : "")}{group.Key.Name}{(group.Key.Rear ? " (rear)" : "")} · "
                + (group.Key.Intact ? $"{group.Key.MaximumRange:0} m" : "destroyed"));
        return string.Join("\n", lines);
    }
}

/// <summary>A phosphor oscilloscope trace of a mech's detection signature: the larger the signature, the taller, faster and hotter the
/// wave. The share itself shows only on hover. See docs/ui/unit-details.md.</summary>
public sealed partial class SignatureScope : Control
{
    /// <summary>The smallest and largest signatures the trace spans: stopped, cold, in heavy woods, and jumping fast at shutdown heat.</summary>
    private const float Least = CombatRules.HeavyVegetationSignature * CombatRules.StillSignature,
        Most = CombatRules.FullSpeedSignature * CombatRules.JumpingSignature * CombatRules.MaxHeatSignature;
    private static readonly Color Cool = new("8fc77e"), Warm = new("e0b450"), Hot = new("ff6a5a");
    private float _signature = 1;
    private float _phase;

    public SignatureScope() => MouseFilter = MouseFilterEnum.Stop;

    /// <summary>The signature shown, as a multiple of the range tonnage and Sensors give.</summary>
    public float Signature
    {
        get => _signature;
        set
        {
            if (Math.Abs(_signature - value) < 1e-4f && TooltipText != "") return;
            _signature = value;
            TooltipText = $"Signature {value * 100:0}%";
            QueueRedraw();
        }
    }
    /// <summary>Where the signature sits between <see cref="Least"/> and <see cref="Most"/>, 0–1, evenly by ratio.</summary>
    public float Level => Math.Clamp(MathF.Log(_signature / Least) / MathF.Log(Most / Least), 0, 1);

    public override void _Process(double delta)
    {
        _phase = (_phase + (float)delta * (1.5f + Level * 9)) % MathF.Tau;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, Size);
        DrawRect(rect, new Color("0c130f"));
        var mid = Size.Y * .5f;
        DrawLine(new Vector2(1, mid), new Vector2(Size.X - 1, mid), new Color("1f3227"), 1);
        var level = Level;
        var color = level < .5f ? Cool.Lerp(Warm, level * 2) : Warm.Lerp(Hot, level * 2 - 1);
        var amplitude = (mid - 2.5f) * (.15f + .85f * level);
        var cycles = 1.5f + level * 6;
        var samples = Math.Max(24, (int)(Size.X / 2));
        var points = new Vector2[samples];
        for (var i = 0; i < samples; i++)
        {
            var t = i / (float)(samples - 1);
            var wave = MathF.Sin(t * MathF.Tau * cycles - _phase) + level * .35f * MathF.Sin(t * MathF.Tau * cycles * 2.7f + _phase * 1.9f);
            points[i] = new Vector2(2 + t * (Size.X - 4), Math.Clamp(mid - wave * amplitude, 2, Size.Y - 2));
        }
        DrawPolyline(points, new Color(color, .9f), 1.4f, antialiased: true);
        DrawRect(rect, new Color("2a3d30"), false, 1);
    }
}
