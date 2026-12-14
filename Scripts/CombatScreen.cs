using Godot;

namespace Mech;

public enum CombatModal { None, OpponentSelection, ForceSelection, Menu, MissionDetails, Results }

public partial class CombatScreen : Control
{
    public event Action? Closed;
    public CombatSimulation? Simulation { get; private set; }
    public CombatViewport Battlefield { get; private set; } = null!;
    public CombatModal Modal { get; private set; }
    public CombatPaperdoll Paperdoll { get; private set; } = null!;
    /// <summary>The primary friendly's MechWarrior: portrait beside name and stress, with the skills as the tooltip, and the Eject button.</summary>
    public HBoxContainer PilotRow { get; private set; } = null!;
    public TextureRect PilotPortrait { get; private set; } = null!;
    public Label PilotInfo { get; private set; } = null!;
    /// <summary>The sidebar's scrolling area, below the pinned title and paperdoll.</summary>
    public ScrollContainer SidebarScroll { get; private set; } = null!;
    public Button MissionDetailsButton { get; private set; } = null!;
    public Button MissionDetailsBackButton { get; private set; } = null!;
    public CombatLogPanel BattleLog { get; private set; } = null!;
    /// <summary>The controls reference toggled with ?; it never pauses the battle.</summary>
    public CombatControlsPanel ControlsPanel { get; private set; } = null!;
    public List<Button> ForceChoices { get; } = [];
    public PanelContainer ModalPanel => _modalPanel;
    public Label BiomeClimateLabel => _biomeClimate;
    public Label? MissionOppositionLabel { get; private set; }
    public IReadOnlyList<MechPreview> ForceMechPreviews => _forceCards.Select(card => card.Preview).ToArray();
    public IReadOnlyList<TextureRect> ForcePilotPortraits => _forceCards.Select(card => card.Portrait).ToArray();
    public Button RandomizedEnemyButton { get; private set; } = null!;
    public Button MirrorMatchButton { get; private set; } = null!;
    public Button PatrolButton { get; private set; } = null!;
    public Button TakeAndHoldButton { get; private set; } = null!;
    /// <summary>The company's standing, which sets a simulated patrol's opposition as it would an offer's.</summary>
    public Reputation Reputation { get; set; } = new();
    public SimulationOpponent Opponent { get; private set; }
    public LineEdit TerrainSeedInput { get; private set; } = null!;
    public Button NewTerrainButton { get; private set; } = null!;
    /// <summary>Random, then each biome in <see cref="Biomes.All"/> order.</summary>
    public OptionButton BiomePicker { get; private set; } = null!;
    private Label _biomeClimate = null!;
    private Label _biomeDesc = null!;
    private Label _forceTitle = null!;
    private Label _forceHint = null!;
    private GridContainer? _forceGrid;
    private readonly List<PanelContainer> _infoCards = [];
    private readonly List<ForceCard> _forceCards = [];
    private sealed record ForceCard(Button Button, MarginContainer Padding, PanelContainer PreviewFrame, MechPreview Preview,
        Label MechName, Label Tonnage, Label Status, PanelContainer CheckBadge, Label CheckMark, PanelContainer PortraitFrame,
        TextureRect Portrait, Label PilotName, Label[] SkillLabels, Label[] SkillValues, string? UnavailableReason);
    private static StyleBoxFlat CardBox(Color fill, Color border, int width = 1)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(width); return box;
    }
    private static StyleBoxFlat PaddedBox(Color fill, Color border, int width, int horizontal, int vertical)
    {
        var box = Ui.Box(fill, border, width);
        box.ContentMarginLeft = box.ContentMarginRight = horizontal;
        box.ContentMarginTop = box.ContentMarginBottom = vertical;
        return box;
    }
    private static readonly StyleBoxFlat CardNormal = CardBox(new Color("131814"), Ui.Line);
    private static readonly StyleBoxFlat CardHover = CardBox(new Color("1c261d"), Ui.Gold);
    private static readonly StyleBoxFlat CardSelected = CardBox(new Color("283625"), Ui.Gold, 2);
    private static readonly StyleBoxFlat CardSelectedHover = CardBox(new Color("31412d"), Ui.Gold, 2);
    private static readonly StyleBoxFlat CardDisabled = CardBox(new Color("111512"), new Color("252c25"));
    private static readonly StyleBoxFlat CardFocus = CardBox(Colors.Transparent, Ui.Gold, 2);
    private static readonly StyleBoxFlat CheckOnBox = CardBox(Ui.Gold, Ui.Gold, 2);
    private static readonly StyleBoxFlat CheckOffBox = CardBox(Ui.Background, new Color("6b7468"), 2);
    private static readonly StyleBoxFlat PortraitFrameBox = PaddedBox(Ui.Panel, Ui.Line, 1, 1, 1);
    private static readonly StyleBoxFlat PreviewFrameBox = PaddedBox(new Color("0d120f"), new Color("273027"), 1, 2, 2);
    private static readonly StyleBoxFlat InfoCardNormal = PaddedBox(Ui.Background, Ui.Line, 1, 12, 8);
    private static readonly StyleBoxFlat InfoCardCompact = PaddedBox(Ui.Background, Ui.Line, 1, 10, 6);
    private static readonly StyleBoxFlat ForceModalNormal = PaddedBox(Ui.Panel, Ui.Gold, 2, 16, 12);
    private static readonly StyleBoxFlat ForceModalCompact = PaddedBox(Ui.Panel, Ui.Gold, 2, 12, 8);
    public Button LaunchButton { get; private set; } = null!;
    public Button BackButton { get; private set; } = null!;
    /// <summary>The time panel's buttons, in cassette-player order.</summary>
    public Button PauseButton { get; private set; } = null!;
    public Button PlayButton { get; private set; } = null!;
    public Button FastForwardButton { get; private set; } = null!;
    /// <summary>The mission's elapsed time, at the top of the time panel.</summary>
    public Label TimeLabel { get; private set; } = null!;
    /// <summary>The highlighted time button, this player's own pick: "Pause" while their toggle holds the battle, otherwise "1x" or "4x".</summary>
    public string TimeMode { get; private set; } = "Pause";
    public Button ResumeButton { get; private set; } = null!;
    public Button EndButton { get; private set; } = null!;
    public Button AudioButton { get; private set; } = null!;
    public Button ReturnButton { get; private set; } = null!;
    public List<Button> UnitButtons { get; } = [];
    /// <summary>The compact paperdoll on each unit card, in card order.</summary>
    public List<CombatPaperdoll> UnitDolls { get; } = [];
    /// <summary>Each friendly card's stress face, tinted with the level's colour; hidden once the mech is defeated.</summary>
    public List<TextureRect> UnitFaces { get; } = [];
    /// <summary>Each card's status glyph in its top left corner; hidden while the mech is active and on its feet.</summary>
    public List<TextureRect> UnitStatusIcons { get; } = [];
    /// <summary>Cards stop growing at this width; the row stays left-justified.</summary>
    public const float MaxUnitCardWidth = 260;
    private const float StressFaceSize = 18;
    /// <summary>The gap between unit cards, and between the first card and the window's left edge, as a share of the window width.</summary>
    public const float UnitCardGapShare = .02f;
    private float _unitBarHeight;
    public IReadOnlyList<string> Selected => _selected;
    /// <summary>The local player's slot: force selection offers its lance, and its orders go to that lance's mechs.</summary>
    public int Slot { get; set; } = Campaign.LeaderSlot;
    /// <summary>The players' names by slot in a co-op campaign; null in single-player.</summary>
    public IReadOnlyList<string>? PlayerNames { get; set; }
    /// <summary>Where the local player's orders go when the leader's machine steps the battle; null carries them out here.</summary>
    public Action<CombatCommand>? Orders { get; set; }
    /// <summary>A co-op mission: every player deploys from their own lance, and only the leader launches, withdraws and leaves the results.</summary>
    public bool Coop { get; private set; }
    /// <summary>The local player leads the battle: always so outside a co-op mission.</summary>
    public bool Leading { get; private set; } = true;
    /// <summary>A co-op player other than the leader has marked their force ready.</summary>
    public bool ForceReady { get; private set; }
    /// <summary>Every player's force selection, in a co-op mission.</summary>
    public Label DeploymentStatus { get; private set; } = null!;
    /// <summary>A co-op player other than the leader chose their force and readiness.</summary>
    public event Action<string[], bool>? ForceChosen;
    /// <summary>The co-op leader launches with their own force on this terrain seed.</summary>
    public event Action<string[], int>? LaunchRequested;
    /// <summary>The local player marked a point of the battlefield for everyone.</summary>
    public event Action<Vector2>? PingRequested;
    /// <summary>The co-op leader stops waiting for a disconnected player, ending the game.</summary>
    public event Action? StopWaitingRequested;
    /// <summary>The Combat menu's Audio button: open the audio settings over the paused battle.</summary>
    public event Action? AudioRequested;
    /// <summary>Who the co-op game is waiting for, over the battlefield and force selection.</summary>
    public PanelContainer WaitingBanner { get; private set; } = null!;
    public PanelContainer SurrenderBanner { get; private set; } = null!;
    /// <summary>The drop phase's banner: how to choose a drop site, every player's progress, Ready and, for the leader, Force Start.</summary>
    public PanelContainer DropBanner { get; private set; } = null!;
    public Label DropText { get; private set; } = null!;
    public Button DropReadyButton { get; private set; } = null!;
    public Button ForceDropButton { get; private set; } = null!;
    /// <summary>Why the last drop site was turned away, shown on the banner for a moment; null otherwise.</summary>
    public string? DropNotice => _dropNoticeSeconds > 0 ? _dropNotice : null;
    private string? _dropNotice;
    private double _dropNoticeSeconds;
    private int _dropBounced;
    private bool _dropping;
    /// <summary>The drop phase is over and none of the player's mechs has touched down yet.</summary>
    private bool _awaitingLanding;
    public Label SurrenderText { get; private set; } = null!;
    public Button AcceptSurrenderButton { get; private set; } = null!;
    public Button RefuseSurrenderButton { get; private set; } = null!;
    public Button EjectButton { get; private set; } = null!;
    public Label WaitingText { get; private set; } = null!;
    public Button StopWaitingButton { get; private set; } = null!;
    private bool _othersReady;
    /// <summary>Jump targeting is armed: the next ground right-click sends the selection on a jump.</summary>
    public bool SettingJump { get; private set; }
    private ForceRoster _roster = null!;
    private MissionOffer? _mission;
    /// <summary>The company's tonnage in lances when the battle began, which Mission Details rates the opposition against.</summary>
    private int _launchTonnage;
    private Func<CombatSimulation, SalvageClaim[], string>? _settle;
    private string? _settlement;
    /// <summary>A won mission's salvage, offered on the results before the leader settles; empty otherwise.</summary>
    public IReadOnlyList<SalvageOption> SalvagePool { get; private set; } = [];
    public Dictionary<SalvageClaim, CheckBox> SalvageChoices { get; } = [];
    public Label SalvageCount { get; private set; } = null!;
    public Button ClaimSalvageButton { get; private set; } = null!;
    public Button TakeNothingButton { get; private set; } = null!;
    /// <summary>Deployed to the current mission, whose result is settled into the campaign, rather than a simulation.</summary>
    public bool MissionMode => _mission is not null;
    /// <summary>The roster this deployment was opened with: pending hangar loadouts included.</summary>
    public ForceRoster Roster => _roster;
    private readonly List<string> _selected = [];
    private readonly List<string> _forceIds = [];
    private readonly List<(CombatWeapon Weapon, WeaponToggle Control)> _weaponControls = [];
    private PanelContainer _timePanel = null!;
    private readonly Dictionary<Button, TimeControlIcon> _timeIcons = [];
    private PanelContainer _sidebar = null!;
    private HBoxContainer _unitBar = null!;
    private Control _shade = null!;
    private PanelContainer _modalPanel = null!;
    private VBoxContainer _modalContent = null!;
    /// <summary>The overlays' translucent fill, which darkens the battlefield beneath without hiding it.</summary>
    public static readonly Color HudFill = new(0, 0, 0, .68f);
    private static readonly StyleBoxFlat HudBox = Ui.Box(HudFill, new Color(Ui.Line, .8f));
    private static readonly StyleBoxFlat HudHoverBox = Ui.Box(new Color(.1f, .14f, .1f, .75f), Ui.Gold);
    private static readonly StyleBoxFlat HudSelectedBox = Ui.Box(new Color(.16f, .22f, .15f, .78f), Ui.Gold);
    /// <summary>A button drawn as a translucent overlay in every state but focus.</summary>
    private static void HudButton(Button button)
    {
        button.AddThemeStyleboxOverride("normal", HudBox); button.AddThemeStyleboxOverride("disabled", HudBox);
        button.AddThemeStyleboxOverride("hover", HudHoverBox); button.AddThemeStyleboxOverride("pressed", HudSelectedBox);
        button.AddThemeStyleboxOverride("hover_pressed", HudSelectedBox);
    }
    private static readonly Dictionary<string, StyleBoxFlat> HudStates = new() { ["normal"] = HudBox, ["hover"] = HudHoverBox, ["pressed"] = HudSelectedBox };
    /// <summary>One card per enemy contact, in the order they were first detected, at the top left of the battlefield.</summary>
    public List<Button> ContactButtons { get; } = [];
    /// <summary>The enemy each contact card stands for, in card order.</summary>
    public IReadOnlyList<string> ContactIds => _contactIds;
    private readonly List<string> _contactIds = [];
    private readonly List<CombatPaperdoll> _contactDolls = [];
    private readonly List<TextureRect> _contactIcons = [];
    private Control _contactBar = null!;
    public static readonly Vector2 ContactCardSize = new(86, 94);
    private const float ContactCardGap = 4;
    /// <summary>The mission's objective, floating at the top left below the contact cards.</summary>
    public Label ObjectiveLabel { get; private set; } = null!;
    /// <summary>One bar per control zone, directly under the objective, and the mission's line on what is coming below them.</summary>
    public VBoxContainer ZonePanel { get; private set; } = null!;
    public IReadOnlyList<ControlZoneBar> ZoneBars => _zoneBars;
    private readonly List<ControlZoneBar> _zoneBars = [];
    public Label ReinforcementLabel { get; private set; } = null!;
    /// <summary>A notice for the local player, such as a refused jump, in red below the time panel; it fades after a few seconds.</summary>
    public PanelContainer NoticeStrip { get; private set; } = null!;
    public Label NoticeLabel { get; private set; } = null!;
    /// <summary>The notice on show, or null once it has faded.</summary>
    public string? Notice => _noticeSeconds > 0 ? _notice : null;
    private string? _notice;
    private double _noticeSeconds;
    public const double NoticeSeconds = 3, NoticeFadeSeconds = .5;
    /// <summary>The details panel shows only while a friendly is selected or an enemy inspected.</summary>
    public PanelContainer Sidebar => _sidebar;
    private Label _selectionTitle = null!;
    private Label _unitInfo = null!;
    /// <summary>The primary friendly's detection signature, as a trace with its share on hover.</summary>
    public SignatureScope SignatureScope { get; private set; } = null!;
    private HBoxContainer _signatureRow = null!;
    private Label _targetInfo = null!;
    private Label _forceCount = null!;
    private Label _groupInfo = null!;
    private VBoxContainer _settings = null!;
    private VBoxContainer _weapons = null!;
    private Label _weaponsTitle = null!;
    /// <summary>Maintain Range: the checkbox and its reading, over the preferred-distance slider.</summary>
    public CheckBox MaintainRangeToggle { get; private set; } = null!;
    public HSlider DistanceSlider { get; private set; } = null!;
    public Label DistanceValue { get; private set; } = null!;
    private bool _draggingDistance;
    /// <summary>Hold fire: ticked while every selected mech still in the fight holds its fire.</summary>
    public CheckBox HoldFireToggle { get; private set; } = null!;
    /// <summary>Shows the battlefield's current range overlay; pressing it, or R, moves to the next.</summary>
    public Button RangeOverlayButton { get; private set; } = null!;
    private bool _refreshing;
    private bool _resumeRunning;
    private string? _primary;
    private double _uiElapsed;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        var background = new ColorRect { Color = new Color("111b21"), MouseFilter = MouseFilterEnum.Ignore };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(background);
        Battlefield = new CombatViewport(); AddChild(Battlefield);
        Battlefield.SelectionRequested += SelectUnits;
        Battlefield.CommandRequested += IssueCommand;
        CreateHud();
        BattleLog = new CombatLogPanel(); AddChild(BattleLog);
        // The tactical view has one global focus: its panels never take keyboard focus, so hotkeys always reach the battle.
        BattleLog.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        BattleLog.CloseRequested += ToggleBattleLog;
        ControlsPanel = new CombatControlsPanel { FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled }; AddChild(ControlsPanel);
        ControlsPanel.CloseRequested += ToggleControls;
        // The time panel, contacts, objective and notices float over the battlefield, which fills the window.
        _timePanel = new PanelContainer { FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled }; AddChild(_timePanel);
        var panelBox = (StyleBoxFlat)HudBox.Duplicate(); panelBox.ContentMarginTop = panelBox.ContentMarginBottom = 3;
        _timePanel.AddThemeStyleboxOverride("panel", panelBox);
        var timeBody = new VBoxContainer(); timeBody.AddThemeConstantOverride("separation", 0); _timePanel.AddChild(timeBody);
        TimeLabel = Ui.Label(timeBody, "00:00", 20); TimeLabel.HorizontalAlignment = HorizontalAlignment.Center;
        var timeButtons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; timeButtons.AddThemeConstantOverride("separation", 4);
        timeBody.AddChild(timeButtons);
        PauseButton = TimeButton(timeButtons, TimeControlIcon.Glyph.Pause, "Pause  [Space]"); PauseButton.Pressed += TogglePause;
        PlayButton = TimeButton(timeButtons, TimeControlIcon.Glyph.Play, "1x  [,]"); PlayButton.Pressed += () => SetSpeed(1);
        FastForwardButton = TimeButton(timeButtons, TimeControlIcon.Glyph.FastForward, "4x  [.]");
        FastForwardButton.Pressed += () => SetSpeed(CombatSimulation.FastTimeScale);
        _contactBar = new Control { FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled, MouseFilter = MouseFilterEnum.Ignore }; AddChild(_contactBar);
        ObjectiveLabel = Ui.Label(this, "", 14, Ui.Gold); ObjectiveLabel.Visible = false;
        ObjectiveLabel.AddThemeConstantOverride("outline_size", 5); ObjectiveLabel.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, .85f));
        ZonePanel = new VBoxContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore, FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled };
        ZonePanel.AddThemeConstantOverride("separation", 4); AddChild(ZonePanel);
        ReinforcementLabel = Ui.Label(ZonePanel, "", 13, Ui.Text); ReinforcementLabel.Visible = false;
        ReinforcementLabel.AddThemeConstantOverride("outline_size", 4); ReinforcementLabel.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, .85f));
        NoticeStrip = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore }; NoticeStrip.AddThemeStyleboxOverride("panel", HudBox); AddChild(NoticeStrip);
        NoticeLabel = Ui.Label(NoticeStrip, "", 14, new Color("ec5a4a"));
        _sidebar = new PanelContainer { FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled }; _sidebar.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Line)); AddChild(_sidebar);
        // The title and paperdoll stay pinned at the top; only the details below them scroll.
        var column = new VBoxContainer(); column.AddThemeConstantOverride("separation", 6); _sidebar.AddChild(column);
        _selectionTitle = RosterUi.Text(column, "Select a BattleMech", 19, Ui.Gold);
        _selectionTitle.HorizontalAlignment = HorizontalAlignment.Center;
        Paperdoll = new CombatPaperdoll { Visible = false }; column.AddChild(Paperdoll);
        var body = RosterUi.Scroll(column, margin: 10); body.AddThemeConstantOverride("separation", 4);
        SidebarScroll = body.GetParent().GetParent<ScrollContainer>();
        PilotRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass }; PilotRow.AddThemeConstantOverride("separation", 8); body.AddChild(PilotRow);
        PilotPortrait = RosterUi.Picture(PilotRow, "", new Vector2(40, 40));
        PilotInfo = RosterUi.Text(PilotRow, "", 12); PilotInfo.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        // Ejecting cannot be undone, so the first press only arms the button and a second press within a few seconds ejects. It sits with the
        // pilot, away from the buttons pressed all the time.
        EjectButton = Ui.Button(PilotRow, "Eject"); EjectButton.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        EjectButton.CustomMinimumSize = new Vector2(74, 0); EjectButton.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        EjectButton.AddThemeFontSizeOverride("font_size", 12); EjectButton.AddThemeColorOverride("font_color", new Color("e7a185"));
        EjectButton.TooltipText = "The MechWarrior ejects: they survive, injured, and the mech is left disabled. Press twice to confirm.";
        EjectButton.Pressed += PressEject;
        // Dragging the heat bar's handle sets the limit for the whole selection, shut-down mechs included.
        Paperdoll.HeatLimitChanged += limit => Send(new HeatLimitCommand([.. _selected], limit));
        // Dragging the speed gauge's pointer sets the same desired speed for the whole selection; X, C, J and Z remain hotkeys only.
        Paperdoll.DesiredSpeedChanged += speed => Send(new SpeedCommand([.. _selected], speed));
        Paperdoll.AmmoEconomyChanged += economy => Send(new AmmoEconomyCommand(
            [.. _selected.Where(id => Simulation?.Unit(id).HasAmmoWeapons == true)], economy));
        _unitInfo = RosterUi.Text(body, "", 12);
        _signatureRow = new HBoxContainer(); _signatureRow.AddThemeConstantOverride("separation", 8); body.AddChild(_signatureRow);
        Ui.Label(_signatureRow, "Signature", 12, Ui.Muted).VerticalAlignment = VerticalAlignment.Center;
        SignatureScope = new SignatureScope { CustomMinimumSize = new Vector2(0, 18), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _signatureRow.AddChild(SignatureScope);
        _orderInfo = RosterUi.Text(body, "", 12);
        _priorityRow = new HBoxContainer { Visible = false }; _priorityRow.AddThemeConstantOverride("separation", 6); body.AddChild(_priorityRow);
        _priorityInfo = Ui.Label(_priorityRow, "", 12, Ui.Gold);
        ClearPriorityButton = Ui.Button(_priorityRow, "✕"); ClearPriorityButton.TooltipText = "Clear the selection's priority target";
        var small = Ui.Box(Ui.Panel, Ui.Line); small.ContentMarginTop = small.ContentMarginBottom = 0; small.ContentMarginLeft = small.ContentMarginRight = 6;
        ClearPriorityButton.AddThemeStyleboxOverride("normal", small); ClearPriorityButton.AddThemeFontSizeOverride("font_size", 11);
        ClearPriorityButton.Pressed += () => Send(new PriorityCommand([.. _selected], null));
        _targetInfo = RosterUi.Text(body, "", 12, Ui.Gold);
        _settings = new VBoxContainer(); _settings.AddThemeConstantOverride("separation", 4); body.AddChild(_settings);
        _groupInfo = RosterUi.Text(_settings, "", 12, Ui.Muted);
        HoldFireToggle = Plain(new CheckBox { Text = "Hold fire [F]", SizeFlagsHorizontal = SizeFlags.ShrinkBegin }); _settings.AddChild(HoldFireToggle);
        HoldFireToggle.AddThemeFontSizeOverride("font_size", 13);
        HoldFireToggle.Toggled += on => { if (!_refreshing) SetHoldFire(on); };
        // The slider has a line of its own, so each step is wide enough to pick.
        var maintain = new VBoxContainer(); maintain.AddThemeConstantOverride("separation", 0); _settings.AddChild(maintain);
        var range = new HBoxContainer(); range.AddThemeConstantOverride("separation", 6); maintain.AddChild(range);
        MaintainRangeToggle = Plain(new CheckBox()); range.AddChild(MaintainRangeToggle);
        MaintainRangeToggle.Toggled += on => { if (!_refreshing) Send(new MaintainRangeCommand([.. _selected], on)); };
        var rangeLabel = Ui.Label(range, "Maintain Range", 13); rangeLabel.VerticalAlignment = VerticalAlignment.Center;
        rangeLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        // The wheel zooms the battlefield, never the slider.
        DistanceSlider = new HSlider { MinValue = 0, MaxValue = CombatRules.HighestPreferredStep,
            Step = CombatRules.PreferredDistanceStep, Scrollable = false, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter };
        maintain.AddChild(DistanceSlider);
        var slot = new StyleBoxFlat { BgColor = new Color("48544a"), ContentMarginTop = 3, ContentMarginBottom = 3 }; slot.SetCornerRadiusAll(2);
        DistanceSlider.AddThemeStyleboxOverride("slider", slot);
        DistanceValue = Ui.Label(range, "", 13); DistanceValue.VerticalAlignment = VerticalAlignment.Center;
        DistanceValue.CustomMinimumSize = new Vector2(48, 0); DistanceValue.HorizontalAlignment = HorizontalAlignment.Right;
        DistanceSlider.DragStarted += () => _draggingDistance = true;
        DistanceSlider.ValueChanged += value => { if (_draggingDistance) DistanceValue.Text = $"{value:0} m"; };
        // One command when the slider is let go, rather than one per step dragged through.
        DistanceSlider.DragEnded += changed =>
        {
            _draggingDistance = false;
            if (changed) Send(new DistanceCommand([.. _selected], (float)DistanceSlider.Value)); else RefreshDetails();
        };
        _weaponsTitle = RosterUi.Text(body, "WEAPONS", 12, Ui.Gold);
        _weapons = new VBoxContainer(); _weapons.AddThemeConstantOverride("separation", 1); body.AddChild(_weapons);
        _enemyInfo = RosterUi.Text(body, "", 12);
        _unitBar = new HBoxContainer { FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled }; AddChild(_unitBar);
        WaitingBanner = new PanelContainer { Visible = false }; WaitingBanner.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Gold, 2));
        var waiting = new HBoxContainer(); waiting.AddThemeConstantOverride("separation", 14); WaitingBanner.AddChild(waiting);
        WaitingText = Ui.Label(waiting, "", 15, Ui.Gold); WaitingText.VerticalAlignment = VerticalAlignment.Center;
        StopWaitingButton = Ui.Button(waiting, "Stop Waiting"); StopWaitingButton.Pressed += () => StopWaitingRequested?.Invoke();
        StopWaitingButton.TooltipText = "End the co-op game. The campaign resumes from the save made when this mission launched.";
        _shade = new Control { MouseFilter = MouseFilterEnum.Stop }; _shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(_shade);
        var tint = new ColorRect { Color = new Color(0, 0, 0, .83f), MouseFilter = MouseFilterEnum.Stop };
        tint.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _shade.AddChild(tint);
        _modalPanel = new PanelContainer(); _modalPanel.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Gold, 2)); _shade.AddChild(_modalPanel);
        _modalContent = new VBoxContainer(); _modalContent.AddThemeConstantOverride("separation", 12); _modalPanel.AddChild(_modalContent);
        // Right-click goes back from Mission Details, as Escape does; the battle's own right-click orders are disabled under a modal.
        void BackOnRightClick(InputEvent input)
        {
            if (Modal == CombatModal.MissionDetails && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
            { CloseMissionDetails(); AcceptEvent(); }
        }
        _shade.GuiInput += BackOnRightClick; _modalPanel.GuiInput += BackOnRightClick;
        SurrenderBanner = new PanelContainer { Visible = false }; SurrenderBanner.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Gold, 2));
        var surrender = new HBoxContainer(); surrender.AddThemeConstantOverride("separation", 14); SurrenderBanner.AddChild(surrender);
        SurrenderText = Ui.Label(surrender, "", 15, Ui.Gold); SurrenderText.VerticalAlignment = VerticalAlignment.Center;
        AcceptSurrenderButton = Ui.Sound(Ui.Button(surrender, "Accept"), Cue.UiConfirm);
        AcceptSurrenderButton.TooltipText = "Take the pilot hostage, to be ransomed if the mission succeeds. The mech cannot be salvaged.";
        AcceptSurrenderButton.Pressed += () => AnswerSurrender(true);
        RefuseSurrenderButton = Ui.Button(surrender, "Refuse");
        RefuseSurrenderButton.TooltipText = "Refuse: an armed mech fights on, an unarmed one tries to flee the battlefield.";
        RefuseSurrenderButton.Pressed += () => AnswerSurrender(false);
        AddChild(SurrenderBanner);
        DropBanner = new PanelContainer { Visible = false, FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled };
        DropBanner.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Gold, 2));
        var drop = new HBoxContainer(); drop.AddThemeConstantOverride("separation", 14); DropBanner.AddChild(drop);
        DropText = Ui.Label(drop, "", 14, Ui.Gold); DropText.VerticalAlignment = VerticalAlignment.Center;
        DropReadyButton = Ui.Sound(Ui.Button(drop, "Ready"), Cue.UiConfirm); DropReadyButton.Pressed += ToggleDropReady;
        DropReadyButton.TooltipText = "Confirm your lance's drop site. The battle begins, paused, once every player is ready.";
        ForceDropButton = Ui.Button(drop, "Force Start"); ForceDropButton.Pressed += ForceDrop;
        ForceDropButton.TooltipText = "Begin now: every lance without a drop site drops at a random one in the zone.";
        AddChild(DropBanner);
        Battlefield.DropRequested += ChooseDropSite;
        Battlefield.DropSiteProblem = point => Simulation?.DropSiteProblem(Slot, point);
        Battlefield.LanceLabel = PlayerName;
        // The banner stays above force selection and the combat menu.
        AddChild(WaitingBanner);
        _modalPanel.MinimumSizeChanged += () => { if (Modal == CombatModal.Menu) PlaceModal(); };
        Resized += Layout; Layout(); Hide();
    }
    /// <summary>Shows who the game is waiting for, or hides the banner when nobody is missing. Only the leader may stop waiting,
    /// and only during the battle.</summary>
    public void ShowWaiting(IReadOnlyList<string> absent, bool canStop)
    {
        WaitingBanner.Visible = absent.Count > 0;
        WaitingText.Text = absent.Count == 0 ? "" : $"Waiting for {string.Join(" and ", absent)} to reconnect…";
        StopWaitingButton.Visible = canStop;
        PlaceBanner();
    }
    /// <summary>The oldest waiting surrender: the leader answers it, the others wait. The battle stays paused until it is answered.</summary>
    /// <summary>Shows the drop phase's banner while it lasts.</summary>
    private void RefreshDrop()
    {
        var drop = Simulation?.Drop;
        // Once the drop phase ends, the camera moves to where the player's own lance will land.
        if (_dropping && drop is null) { _dropping = false; _awaitingLanding = true; Battlefield.ResetToSelection(OwnUnits); }
        DropBanner.Visible = drop is not null && Modal == CombatModal.None;
        Battlefield.DropPlacing = drop is not null && !drop.Site(Slot).Ready;
        if (drop is null) return;
        var own = drop.Site(Slot);
        if (own.Bounced > _dropBounced) { _dropNotice = "That drop site was taken by another lance."; _dropNoticeSeconds = 3; SoundPlayer.For(this)?.Play(Cue.UiError); }
        _dropBounced = own.Bounced;
        var others = drop.Sites.Where(site => site.Slot != Slot).Select(site => $"{PlayerName(site.Slot)}: "
            + (site.Ready ? "Ready" : site.Site is null ? "Choosing" : "Placed"));
        DropText.Text = "DROP PHASE · " + (own.Ready ? "Ready · waiting for the other players" : own.Site is null
                ? "Left-click inside the drop zone to choose your lance's drop site"
                : "Left-click to move your drop site, then press Ready\nYour mechs land somewhere inside it when the drop ends")
            + (drop.Sites.Count > 1 ? "\n" + string.Join("  ·  ", others) : "") + (DropNotice is { } notice ? $"\n{notice}" : "");
        DropReadyButton.Text = own.Ready ? "Not Ready" : "Ready"; DropReadyButton.Disabled = own.Site is null;
        ForceDropButton.Visible = Leading && drop.Sites.Count > 1;
        DropBanner.Size = Vector2.Zero;
        var size = DropBanner.GetCombinedMinimumSize();
        Ui.Place(DropBanner, (Size.X - size.X) / 2, BannerTop + (WaitingBanner.Visible ? WaitingBanner.Size.Y + 6 : 0),
            size.X, size.Y);
    }
    /// <summary>The player's first mech to touch down from its DropShip is selected, unless they have already selected one.</summary>
    private void SelectFirstLanded()
    {
        if (!_awaitingLanding || Simulation?.Drop is not null || OwnUnits.FirstOrDefault(unit => !unit.OffField) is not { } landed) return;
        _awaitingLanding = false;
        if (_selected.Count == 0) SelectUnits([landed.Id], false);
    }
    /// <summary>Chooses the local player's drop site, as a left-click on the battlefield does.</summary>
    public void ChooseDropSite(Vector2 point)
    {
        if (Simulation?.Drop is not { } drop || drop.Site(Slot).Ready || Modal != CombatModal.None) return;
        if (Simulation.DropSiteProblem(Slot, point) is { } problem)
        { _dropNotice = $"Cannot drop there: {problem}."; _dropNoticeSeconds = 3; SoundPlayer.For(this)?.Play(Cue.UiError); RefreshDetails(); return; }
        Send(new DropSiteCommand(point));
    }
    public void ToggleDropReady()
    {
        if (Simulation?.Drop is not { } drop || drop.Site(Slot).Site is null) return;
        Send(new DropReadyCommand(!drop.Site(Slot).Ready));
    }
    public void ForceDrop()
    {
        if (Simulation?.Drop is null || !Leading) return;
        Send(new ForceDropCommand());
    }
    private void RefreshSurrender()
    {
        var offer = Simulation is { Outcome: CombatOutcome.Ongoing } battle && battle.SurrenderOffers.Count > 0 ? battle.Unit(battle.SurrenderOffers[0]) : null;
        SurrenderBanner.Visible = offer is not null && Modal == CombatModal.None;
        if (offer is null) return;
        var name = Simulation!.DetailsVisible(CombatSide.Friendly, offer.Id) ? offer.Spec.DisplayName : offer.Spec.Chassis;
        var reason = offer.Unarmed ? "has lost every weapon" : "is badly damaged";
        SurrenderText.Text = $"{Simulation.SlotLabel(offer)} {name} {reason} and offers to surrender."
            + (Leading ? "" : " Waiting for the leader to answer…");
        AcceptSurrenderButton.Visible = RefuseSurrenderButton.Visible = Leading;
        SurrenderBanner.Size = Vector2.Zero;
        var size = SurrenderBanner.GetCombinedMinimumSize();
        Ui.Place(SurrenderBanner, (Size.X - size.X) / 2, BannerTop + (WaitingBanner.Visible ? WaitingBanner.Size.Y + 6 : 0),
            size.X, size.Y);
    }
    private void AnswerSurrender(bool accept)
    {
        if (Simulation is null || Simulation.SurrenderOffers.Count == 0 || !Leading) return;
        Send(new SurrenderAnswerCommand(Simulation.SurrenderOffers[0], accept));
    }
    /// <summary>Arms the Eject button on the first press, and ejects every selected mech still in the fight on a second press
    /// within <see cref="EjectConfirmSeconds"/>.</summary>
    private void PressEject()
    {
        if (Simulation is null) return;
        if (_ejectArmed > 0) { _ejectArmed = 0; Send(new EjectCommand([.. _selected])); return; }
        _ejectArmed = EjectConfirmSeconds; RefreshDetails();
    }
    private const double EjectConfirmSeconds = 4;
    private double _ejectArmed;
    /// <summary>Where banners begin: below the time panel and any notice beneath it.</summary>
    private float BannerTop => _timePanel.Position.Y + _timePanel.Size.Y + 6 + (NoticeStrip.Visible ? NoticeStrip.Size.Y + 6 : 0);
    private void PlaceBanner()
    {
        WaitingBanner.Size = Vector2.Zero;
        var banner = WaitingBanner.GetCombinedMinimumSize();
        Ui.Place(WaitingBanner, (Size.X - banner.X) / 2, BannerTop, banner.X, banner.Y);
    }
    private void Layout()
    {
        if (_timePanel is null) return;
        var sidebar = SidebarWidth;
        Ui.Place(Battlefield, 0, 0, Size.X, Size.Y);
        _timePanel.Size = Vector2.Zero;
        var timePanel = _timePanel.GetCombinedMinimumSize();
        Ui.Place(_timePanel, Mathf.Round((Size.X - timePanel.X) / 2), 8, timePanel.X, timePanel.Y);
        // Unit cards shrink on short windows so the battlefield keeps its height.
        var unitBar = _unitBarHeight = Math.Clamp(Size.Y * .155f, 78, 140);
        var cardsTop = Size.Y - 8 - unitBar; var stripTop = cardsTop - 6 - CommandStripHeight;
        // Contact cards fill rows from the top left, stopping short of the time panel.
        var contactWidth = Math.Max(ContactCardSize.X, _timePanel.Position.X - 16);
        var perRow = Math.Max(1, (int)((contactWidth + ContactCardGap) / (ContactCardSize.X + ContactCardGap)));
        for (var i = 0; i < ContactButtons.Count; i++)
            Ui.Place(ContactButtons[i], i % perRow * (ContactCardSize.X + ContactCardGap), i / perRow * (ContactCardSize.Y + ContactCardGap),
                ContactCardSize.X, ContactCardSize.Y);
        var rows = (ContactButtons.Count + perRow - 1) / perRow;
        var contactHeight = rows == 0 ? 0 : rows * ContactCardSize.Y + (rows - 1) * ContactCardGap;
        Ui.Place(_contactBar, 8, 8, contactWidth, contactHeight);
        var top = 8 + (rows > 0 ? contactHeight + 8 : 0);
        ObjectiveLabel.Size = Vector2.Zero;
        var objective = ObjectiveLabel.GetCombinedMinimumSize();
        Ui.Place(ObjectiveLabel, 12, top, objective.X, objective.Y);
        if (ObjectiveLabel.Visible) top += objective.Y + 8;
        ZonePanel.Size = Vector2.Zero;
        var zones = ZonePanel.GetCombinedMinimumSize();
        Ui.Place(ZonePanel, 12, top, zones.X, zones.Y);
        if (ZonePanel.Visible) top += zones.Y + 8;
        var logWidth = BattleLog.Visible ? Math.Clamp(Size.X * .29f, 290, 420) : 0;
        Ui.Place(BattleLog, 8, top, logWidth, Math.Max(0, Math.Min(stripTop - 8 - top, 12 * 56 + 56)));
        // The details panel floats over the battlefield's right edge, down to the minimap, or to the window's foot without it.
        LayoutHud(cardsTop, Size.X - sidebar);
        Ui.Place(_sidebar, Size.X - sidebar, 8, sidebar - 8, (Minimap.Visible ? Minimap.Position.Y - 8 : Size.Y) - 8);
        // The controls lie beside the details panel, or at the right edge while it is hidden, below the time panel where they would meet it.
        var controls = Math.Clamp(Size.X * .3f, 300, 440); var controlsLeft = (_sidebar.Visible ? Size.X - sidebar - 8 : Size.X - 12) - controls;
        var controlsTop = controlsLeft < _timePanel.Position.X + _timePanel.Size.X + 8 ? _timePanel.Position.Y + _timePanel.Size.Y + 8 : 8;
        Ui.Place(ControlsPanel, controlsLeft, controlsTop, controls, stripTop - 8 - controlsTop);
        // Shrink the cards first: a container never sizes below its children's current minimum.
        LayoutUnitCards();
        Ui.Place(_unitBar, UnitCardGap, cardsTop, UnitBarWidth, unitBar);
        PlaceNotice();
        if (WaitingBanner is not null) PlaceBanner();
        PlaceModal();
    }
    private void PlaceModal()
    {
        // The results' tables need nearly the whole screen; the Combat menu and force selection fit their contents.
        var results = Modal == CombatModal.Results; var menu = Modal == CombatModal.Menu; var force = Modal == CombatModal.ForceSelection;
        if (force) LayoutForceSelection(Size.X <= 1040 || Size.Y <= 560);
        var width = results ? Mathf.Round(Size.X * .9f) : force ? Math.Min(1120, Size.X - 24) : Math.Min(menu ? 600 : 760, Size.X - 48);
        if (menu || force) _modalPanel.Size = new Vector2(width, 0);
        var height = results ? Mathf.Round(Size.Y * .9f)
            : menu ? Math.Min(_modalPanel.GetCombinedMinimumSize().Y, Size.Y - 48)
            : force ? Math.Min(Size.Y <= 560 ? _modalPanel.GetCombinedMinimumSize().Y
                : Math.Max(_modalPanel.GetCombinedMinimumSize().Y, Math.Min(_forceCards.Count <= 2 ? 470 : 640, Size.Y - 48)), Size.Y - 24)
            : Math.Min(650, Size.Y - 48);
        Ui.Place(_modalPanel, Mathf.Round((Size.X - width) / 2), Mathf.Round((Size.Y - height) / 2), width, height);
    }
    private void PlaceNotice()
    {
        NoticeStrip.Size = Vector2.Zero;
        var notice = NoticeStrip.GetCombinedMinimumSize();
        Ui.Place(NoticeStrip, Mathf.Round((Size.X - notice.X) / 2), _timePanel.Position.Y + _timePanel.Size.Y + 6, notice.X, notice.Y);
    }
    /// <summary>Shows a notice to the local player in red below the time panel, fading after a few seconds.</summary>
    public void Notify(string text)
    {
        _notice = text; _noticeSeconds = NoticeSeconds; NoticeLabel.Text = text;
        NoticeStrip.Modulate = Colors.White; NoticeStrip.Show(); PlaceNotice();
    }
    private void FadeNotice(double delta)
    {
        if (_noticeSeconds <= 0) return;
        _noticeSeconds = Math.Max(0, _noticeSeconds - delta);
        NoticeStrip.Modulate = new Color(1, 1, 1, (float)Math.Min(1, _noticeSeconds / NoticeFadeSeconds));
        if (_noticeSeconds == 0) NoticeStrip.Hide();
    }
    public void Open(ForceRoster roster, string selectedMechId)
    {
        Reset(roster, null, null);
        ShowOpponentSelection();
    }
    /// <summary>Deploys to a mission: force selection straight away, on the mission system's biome. The battle's result is
    /// passed to <paramref name="settle"/> once, which returns the settlement to show.</summary>
    /// <summary>In a co-op mission the leader passes <paramref name="settle"/>; every other player passes null and is shown the
    /// leader's settlement.</summary>
    public void OpenMission(ForceRoster roster, MissionOffer offer, string selectedMechId, Func<CombatSimulation, SalvageClaim[], string>? settle, bool coop = false)
    {
        Reset(roster, offer, settle);
        Coop = coop; Leading = !coop || settle is not null;
        ShowForceSelection();
    }
    private void Reset(ForceRoster roster, MissionOffer? mission, Func<CombatSimulation, SalvageClaim[], string>? settle)
    {
        _roster = roster; _mission = mission; _settle = settle; _settlement = null; SalvagePool = []; SalvageChoices.Clear(); _resultsTab = 0; ExpandedResults.Clear();
        WaitingBanner.Hide();
        Coop = false; Leading = true; ForceReady = false; _othersReady = false; Orders = null;
        Simulation = null; _primary = null; _selected.Clear(); SettingJump = false;
        _noticeSeconds = 0; NoticeStrip.Hide(); ObjectiveLabel.Hide(); ObjectiveLabel.Text = ""; _sidebar.Hide();
        ShowZones(null); AlertFeed.Clear(); _watch = null; Minimap.Hide(); CommandStrip.Hide();
        BattleLog.Hide(); ControlsPanel.Hide(); Layout();
        Show();
    }
    private Biome MissionBiome => StarChart.Instance[_mission!.SystemId].Biome ?? Biome.Valley;
    private void BeginModal(CombatModal modal, string? title)
    {
        Modal = modal; Battlefield.CommandsEnabled = false; Battlefield.CancelDrag(); ControlsPanel.Hide();
        Battlefield.MouseFilter = MouseFilterEnum.Ignore;
        _forceCards.Clear(); _infoCards.Clear(); _forceGrid = null; MissionOppositionLabel = null;
        _modalPanel.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Gold, 2));
        _modalContent.AddThemeConstantOverride("separation", 12);
        RosterUi.Clear(_modalContent);
        if (title is not null) Ui.Label(_modalContent, title, 24, Ui.Gold);
        _shade.Show();
        Layout();
    }
    private HBoxContainer ModalActions()
    {
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        buttons.AddThemeConstantOverride("separation", 10); _modalContent.AddChild(buttons); return buttons;
    }
    private void ShowOpponentSelection()
    {
        BeginModal(CombatModal.OpponentSelection, "Choose your opponent");
        RosterUi.Text(_modalContent, "Choose an opponent, then select your force and terrain. A patrol's or a Take and Hold's opposition is rolled from your reputation, as an offer's would be. Your campaign will be preserved.", 14);
        // Each choice sits beside its description, so all of them fit the minimum window.
        Button Choice(string name, string text, SimulationOpponent opponent)
        {
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 14); _modalContent.AddChild(row);
            var button = Ui.Button(row, name); button.CustomMinimumSize = new Vector2(170, 0); button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            RosterUi.Text(row, text, 14, Ui.Muted).SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.Pressed += () => { Opponent = opponent; ShowForceSelection(); };
            return button;
        }
        RandomizedEnemyButton = Choice("Randomized enemy", "A fresh enemy draft matches your deployed count and weight categories. Your units keep their current condition.",
            SimulationOpponent.Randomized);
        MirrorMatchButton = Choice("Mirror match", "Face the same mechs and pilot skills. Both sides start fully repaired and supplied.", SimulationOpponent.Mirror);
        PatrolButton = Choice("Patrol", "Visit each patrol point, then reach the extraction zone, past enemy groups that wake on contact. Your units keep their current condition.",
            SimulationOpponent.Patrol);
        TakeAndHoldButton = Choice("Take and Hold", "Take the objective settlement from its garrison, then hold it against reinforcement waves. Your units keep their current condition.",
            SimulationOpponent.TakeAndHold);
        BackButton = Ui.Sound(Ui.Button(ModalActions(), "Back to hangar"), Cue.UiCancel); BackButton.Pressed += Exit;
        RandomizedEnemyButton.GrabFocus(); RosterUi.TrapFocus(_shade);
    }
    private void ShowForceSelection()
    {
        BeginModal(CombatModal.ForceSelection, null);
        // Header: mission/simulation title and live selection counter.
        var header = new HBoxContainer(); header.AddThemeConstantOverride("separation", 12); _modalContent.AddChild(header);
        _forceTitle = Ui.Label(header, _mission?.Name ?? OpponentName(Opponent), 22, Ui.Gold);
        _forceTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill; _forceTitle.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _forceTitle.ClipText = true; _forceTitle.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var headerRight = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; headerRight.AddThemeConstantOverride("separation", 1); header.AddChild(headerRight);
        _forceCount = Ui.Label(headerRight, "", 14, Ui.Gold); _forceCount.HorizontalAlignment = HorizontalAlignment.Right;
        _forceHint = Ui.Label(headerRight, "Enter a seed from −2147483648 to 2147483647", 11, new Color("e7a185"));
        _forceHint.HorizontalAlignment = HorizontalAlignment.Right; _forceHint.Visible = false;

        // Structured info strip: mission/simulation briefing beside battlefield settings.
        var infoStrip = new HBoxContainer(); infoStrip.AddThemeConstantOverride("separation", 10); _modalContent.AddChild(infoStrip);
        PanelContainer InfoCard(float stretch)
        {
            var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = stretch };
            card.AddThemeStyleboxOverride("panel", InfoCardNormal); infoStrip.AddChild(card); _infoCards.Add(card); return card;
        }
        var briefingBody = new VBoxContainer(); briefingBody.AddThemeConstantOverride("separation", 3); InfoCard(1.06f).AddChild(briefingBody);
        Ui.Label(briefingBody, _mission is not null ? StarChart.Instance[_mission.SystemId].Name : "Campaign preserved", 11,
            _mission is not null ? Ui.Gold : new Color("8fc77e"));
        if (_mission is not null)
        {
            var summary = _mission.Kind == MissionKind.Patrol ? $"Patrol: {MissionsPanel.PatrolText(_mission)}"
                : _mission.Kind == MissionKind.TakeAndHold ? $"Take and Hold: {MissionsPanel.TakeAndHoldText(_mission)}"
                : $"{_mission.Employer.ShortName} vs. {_mission.Opponent.ShortName}";
            RosterUi.Text(briefingBody, summary, 12, Ui.Text);
            MissionOppositionLabel = RosterUi.Text(briefingBody,
                $"Expected opposition: {string.Join(" · ", MissionsPanel.OppositionStrengths(_mission, _roster.LanceTonnage))}", 12, Ui.Gold);
            RosterUi.Text(briefingBody, "Damage, losses and result settle into your campaign.", 11, Ui.Muted);
        }
        else
        {
            var rules = Opponent switch
            {
                SimulationOpponent.Mirror => "Mirrors your selected BattleMechs and pilot skills.\nBoth sides start fully repaired and supplied.",
                SimulationOpponent.Patrol => "Visit each patrol point, then extract past passive enemy groups.\nOpposition rolled from reputation · units keep current condition.",
                SimulationOpponent.TakeAndHold => "Take the objective settlement from its garrison and hold against waves.\nOpposition rolled from reputation · units keep current condition.",
                _ => "Fresh enemy draft matching your count and weight classes.\nUnits deploy in their current condition."
            };
            RosterUi.Text(briefingBody, rules, 12, Ui.Text);
        }

        var fieldBody = new VBoxContainer(); fieldBody.AddThemeConstantOverride("separation", 4); InfoCard(1f).AddChild(fieldBody);
        _biomeClimate = Ui.Label(fieldBody, "", 11, Ui.Gold);
        _biomeClimate.ClipText = true; _biomeClimate.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _biomeClimate.MouseFilter = MouseFilterEnum.Pass;
        var biomeRow = new HBoxContainer(); biomeRow.AddThemeConstantOverride("separation", 8); fieldBody.AddChild(biomeRow);
        var biomeLabel = Ui.Label(biomeRow, "Biome", 12, Ui.Muted); biomeLabel.CustomMinimumSize = new Vector2(40, 0);
        BiomePicker = new OptionButton { FitToLongestItem = false, CustomMinimumSize = new Vector2(118, 0) };
        BiomePicker.AddItem("Random");
        foreach (var biome in Biomes.All) BiomePicker.AddItem(biome.Name);
        biomeRow.AddChild(BiomePicker);
        // A mission is fought on its system's biome.
        if (_mission is not null) { BiomePicker.Select(1 + Biomes.All.ToList().FindIndex(spec => spec.Biome == MissionBiome)); BiomePicker.Disabled = true; }
        _biomeDesc = Ui.Label(biomeRow, "", 11, Ui.Muted);
        _biomeDesc.SizeFlagsHorizontal = SizeFlags.ExpandFill; _biomeDesc.ClipText = true;
        _biomeDesc.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; _biomeDesc.MouseFilter = MouseFilterEnum.Pass;
        BiomePicker.ItemSelected += _ => RefreshForceSelection();
        var seedRow = new HBoxContainer(); seedRow.AddThemeConstantOverride("separation", 8); fieldBody.AddChild(seedRow);
        const string seedTip = "Natural terrain: the same seed and biome recreate a battlefield. Combat rolls vary independently.";
        var seedLabel = Ui.Label(seedRow, "Seed", 12, Ui.Muted); seedLabel.CustomMinimumSize = new Vector2(40, 0);
        seedLabel.TooltipText = seedTip; seedLabel.MouseFilter = MouseFilterEnum.Pass;
        TerrainSeedInput = new LineEdit { Text = Random.Shared.Next().ToString(System.Globalization.CultureInfo.InvariantCulture),
            MaxLength = 11, SizeFlagsHorizontal = SizeFlags.ExpandFill, PlaceholderText = "Whole number", TooltipText = seedTip };
        seedRow.AddChild(TerrainSeedInput);
        NewTerrainButton = Ui.Button(seedRow, "New terrain"); NewTerrainButton.TooltipText = seedTip;
        NewTerrainButton.Pressed += () => { TerrainSeedInput.Text = Random.Shared.Next().ToString(System.Globalization.CultureInfo.InvariantCulture); RefreshForceSelection(); };
        TerrainSeedInput.TextChanged += _ => RefreshForceSelection();
        // The leader's terrain seed recreates the battlefield on every player's machine.
        seedRow.Visible = Leading;

        // Force selection: 2x2 grid of BattleMech + MechWarrior cards, sized to fit without scrolling.
        _forceGrid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        _forceGrid.AddThemeConstantOverride("h_separation", 10); _forceGrid.AddThemeConstantOverride("v_separation", 10);
        _modalContent.AddChild(_forceGrid);
        ForceChoices.Clear(); _forceIds.Clear(); _forceCards.Clear();
        // Only the player's own lance deploys, so only its mechs are listed.
        var offered = _roster.Mechs.Where(item => item.Lance == Slot).ToArray();
        // Every available mech in the lance starts selected.
        var preselected = offered.Where(item => CombatSimulation.UnavailableReason(_roster, item) is null).Take(ForceRoster.LanceSize).ToHashSet();
        if (offered.Length == 0)
            RosterUi.Text(_forceGrid, "No BattleMechs in this lance. Assign BattleMechs in the hangar.", 13, Ui.Muted);
        foreach (var mech in offered)
        {
            var card = AddForceCard(_forceGrid, mech, preselected.Contains(mech));
            ForceChoices.Add(card.Button); _forceIds.Add(mech.Id); _forceCards.Add(card);
        }
        if (offered.Length == 1) _forceGrid.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        // Footer: co-op readiness on the left, navigation & launch actions on the right.
        var footer = new HBoxContainer(); footer.AddThemeConstantOverride("separation", 10); _modalContent.AddChild(footer);
        DeploymentStatus = RosterUi.Text(footer, "", 12, Ui.Muted);
        DeploymentStatus.SizeFlagsHorizontal = SizeFlags.ExpandFill; DeploymentStatus.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        DeploymentStatus.Visible = Coop;
        if (!Coop) footer.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        BackButton = Ui.Sound(Ui.Button(footer, "Back to hangar"), Cue.UiCancel); BackButton.Pressed += Exit;
        BackButton.CustomMinimumSize = new Vector2(130, 34);
        // Only the leader closes force selection; it returns every player to the hangar.
        BackButton.Visible = Leading;
        LaunchButton = Ui.Sound(Ui.Button(footer, _mission is null ? "Launch simulation" : Leading ? "Launch mission" : "Ready"), Cue.UiConfirm); LaunchButton.Pressed += Launch;
        LaunchButton.CustomMinimumSize = new Vector2(150, 34);
        RefreshForceSelection(); PlaceModal();
        (BackButton.Visible ? BackButton : LaunchButton).CallDeferred(Control.MethodName.GrabFocus);
        RosterUi.TrapFocus(_shade);
    }
    private ForceCard AddForceCard(GridContainer grid, OwnedMech mech, bool selected)
    {
        var reason = CombatSimulation.UnavailableReason(_roster, mech); var warrior = _roster.Pilot(mech);
        var button = new Button { ToggleMode = true, FocusMode = FocusModeEnum.All, Disabled = reason is not null, ButtonPressed = selected,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        button.AddThemeStyleboxOverride("normal", CardNormal); button.AddThemeStyleboxOverride("hover", CardHover);
        button.AddThemeStyleboxOverride("pressed", CardSelected); button.AddThemeStyleboxOverride("hover_pressed", CardSelectedHover);
        button.AddThemeStyleboxOverride("disabled", CardDisabled); button.AddThemeStyleboxOverride("focus", CardFocus);
        button.TooltipText = $"{mech.Spec.DisplayName} · {mech.Spec.Tonnage}t · {CombatRules.CompactMovement(mech.Spec)}\n"
            + (reason ?? (warrior is null ? mech.Status : $"{warrior.Spec.DisplayName} ({warrior.Spec.Experience})\n{RosterUi.SkillLines(warrior.Spec)}\n{mech.Status}"));
        grid.AddChild(button);

        var padding = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        padding.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        button.AddChild(padding);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 10); padding.AddChild(row);

        var previewFrame = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ExpandFill };
        previewFrame.AddThemeStyleboxOverride("panel", PreviewFrameBox); row.AddChild(previewFrame);
        var preview = new MechPreview { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        previewFrame.AddChild(preview); preview.Display(mech);

        var details = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        details.AddThemeConstantOverride("separation", 5); row.AddChild(details);

        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; top.AddThemeConstantOverride("separation", 6); details.AddChild(top);
        var mechName = Ui.Label(top, mech.Spec.DisplayName, 15, Ui.Text);
        mechName.SizeFlagsHorizontal = SizeFlags.ExpandFill; mechName.ClipText = true; mechName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var tonnage = Ui.Label(top, $"{mech.Spec.Tonnage}t", 12, Ui.Muted);
        var damage = HangarScreen.DamageNotice(mech);
        var statusText = reason is not null ? ShortUnavailableReason(mech, warrior) : damage ?? "Operational";
        var statusColor = reason is not null ? new Color("e7a185") : damage is null ? new Color("8fb87a")
            : mech.InternalsDamaged || mech.SystemsDamaged ? new Color("e77c6a") : new Color("e0b458");
        var status = Ui.Label(top, statusText, 11, statusColor);
        var checkBadge = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, Visible = reason is null };
        checkBadge.AddThemeStyleboxOverride("panel", CheckOffBox); top.AddChild(checkBadge);
        var checkMark = Ui.Label(checkBadge, "", 13, Ui.Background);
        checkMark.HorizontalAlignment = HorizontalAlignment.Center; checkMark.VerticalAlignment = VerticalAlignment.Center;

        details.AddChild(new ColorRect { Color = new Color(Ui.Line, .8f), CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });

        var pilotRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ExpandFill };
        pilotRow.AddThemeConstantOverride("separation", 10); details.AddChild(pilotRow);
        var portraitFrame = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        portraitFrame.AddThemeStyleboxOverride("panel", PortraitFrameBox); pilotRow.AddChild(portraitFrame);
        var portrait = RosterUi.Picture(portraitFrame, "", new Vector2(64, 64));
        portrait.Texture = warrior is not null ? RosterUi.Portrait(warrior.Spec) : RosterUi.PlaceholderPortrait;
        if (reason is not null) portrait.Modulate = new Color(1, 1, 1, .45f);

        var pilotInfo = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        pilotInfo.AddThemeConstantOverride("separation", 3); pilotRow.AddChild(pilotInfo);
        Label pilotName;
        var skillLabels = new List<Label>(); var skillValues = new List<Label>();
        if (warrior is not null)
        {
            pilotName = Ui.Label(pilotInfo, warrior.Spec.DisplayName, 13, reason is null ? Ui.Text : Ui.Muted);
            pilotName.ClipText = true; pilotName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            if (reason is not null)
            {
                var unavailable = Ui.Label(pilotInfo, reason, 11, new Color("e7a185"));
                unavailable.ClipText = true; unavailable.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            }
            var skills = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            skills.AddThemeConstantOverride("h_separation", 8); skills.AddThemeConstantOverride("v_separation", 1); pilotInfo.AddChild(skills);
            foreach (var (name, rating) in new[] { ("Gunnery", warrior.Spec.Gunnery), ("Piloting", warrior.Spec.Piloting), ("Sensors", warrior.Spec.Sensors), ("Grit", warrior.Spec.Grit) })
            {
                var cell = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                cell.AddThemeConstantOverride("separation", 4); skills.AddChild(cell);
                var key = Ui.Label(cell, name, 12, Ui.Muted);
                var val = Ui.Label(cell, WarriorSkills.Descriptor(rating), 12, reason is null ? SkillColor(rating) : Ui.Muted);
                val.ClipText = true; val.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; val.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                skillLabels.Add(key); skillValues.Add(val);
            }
        }
        else
        {
            pilotName = Ui.Label(pilotInfo, reason ?? "No assigned MechWarrior", 12, new Color("e7a185"));
            pilotName.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            Ui.Label(pilotInfo, "Assign a MechWarrior in the hangar.", 11, Ui.Muted).ClipText = true;
        }
        button.Toggled += _ => RefreshForceSelection();
        return new ForceCard(button, padding, previewFrame, preview, mechName, tonnage, status, checkBadge, checkMark, portraitFrame, portrait, pilotName,
            [.. skillLabels], [.. skillValues], reason);
    }
    private static string ShortUnavailableReason(OwnedMech mech, RosterWarrior? warrior)
    {
        if (mech.Repair is { } repair) return repair.Refit ? repair.Started is null ? "Refit queued" : "Being refitted"
            : repair.Started is null ? "Repair queued" : "Under repair";
        if (!mech.Operational) return "Not operational";
        if (warrior is null) return "No pilot";
        if (!warrior.Ready) return "Pilot injured";
        return "Unavailable";
    }
    private static Color SkillColor(int rating) => rating switch { <= 3 => Ui.Gold, 4 => new Color("c9d49a"), 5 => Ui.Text, _ => Ui.Muted };
    private void LayoutForceSelection(bool compact)
    {
        if (_forceGrid is null) return;
        _modalPanel.AddThemeStyleboxOverride("panel", compact ? ForceModalCompact : ForceModalNormal);
        _modalContent.AddThemeConstantOverride("separation", compact ? 6 : 10);
        _forceTitle.AddThemeFontSizeOverride("font_size", compact ? 18 : 22);
        foreach (var card in _infoCards) card.AddThemeStyleboxOverride("panel", compact ? InfoCardCompact : InfoCardNormal);
        _forceGrid.AddThemeConstantOverride("h_separation", compact ? 8 : 10);
        _forceGrid.AddThemeConstantOverride("v_separation", compact ? 8 : 10);
        var cardHeight = compact ? 98 : 144;
        var previewSize = compact ? new Vector2(82, 82) : new Vector2(120, 120);
        var portraitSize = compact ? new Vector2(52, 52) : new Vector2(68, 68);
        var padH = compact ? 8 : 10; var padV = compact ? 6 : 8;
        var skillKeyWidth = compact ? 44 : 52;
        foreach (var card in _forceCards)
        {
            card.Button.CustomMinimumSize = new Vector2(0, cardHeight);
            card.Padding.AddThemeConstantOverride("margin_left", padH); card.Padding.AddThemeConstantOverride("margin_right", padH);
            card.Padding.AddThemeConstantOverride("margin_top", padV); card.Padding.AddThemeConstantOverride("margin_bottom", padV);
            card.PreviewFrame.CustomMinimumSize = previewSize;
            card.Portrait.CustomMinimumSize = portraitSize;
            card.MechName.AddThemeFontSizeOverride("font_size", compact ? 13 : 15);
            card.PilotName.AddThemeFontSizeOverride("font_size", compact ? 12 : 13);
            foreach (var label in card.SkillLabels) { label.AddThemeFontSizeOverride("font_size", compact ? 11 : 12); label.CustomMinimumSize = new Vector2(skillKeyWidth, 0); }
            foreach (var label in card.SkillValues) label.AddThemeFontSizeOverride("font_size", compact ? 11 : 12);
        }
    }
    private void RefreshForceSelection()
    {
        var count = ForceChoices.Count(item => item.ButtonPressed);
        var tonnage = _forceIds.Where((_, i) => ForceChoices[i].ButtonPressed).Sum(id => _roster.Mechs.Single(item => item.Id == id).Spec.Tonnage);
        _forceCount.Text = tonnage > 0 ? $"{count} / 4 selected · {tonnage}t" : $"{count} / 4 selected";
        if (Coop && !Leading) LaunchButton.Text = ForceReady ? "Not Ready" : "Ready";
        var climateWasVisible = _biomeClimate.Visible;
        if (SelectedBiome is { } chosen)
        {
            var spec = Biomes.Spec(chosen);
            _biomeClimate.Visible = true;
            _biomeClimate.Text = spec.ClimateText;
            _biomeDesc.Text = spec.Description;
            _biomeClimate.TooltipText = _biomeDesc.TooltipText = $"{spec.Name}: {spec.ClimateText}\n{spec.Description}";
        }
        else
        {
            _biomeClimate.Visible = false;
            _biomeClimate.Text = "";
            _biomeDesc.Text = "A random biome is chosen at launch.";
            _biomeClimate.TooltipText = _biomeDesc.TooltipText = "";
        }
        var validSeed = int.TryParse(TerrainSeedInput.Text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _);
        var hintWasVisible = _forceHint.Visible;
        _forceHint.Visible = !validSeed;
        if (Modal == CombatModal.ForceSelection && (climateWasVisible != _biomeClimate.Visible || hintWasVisible != _forceHint.Visible))
            PlaceModal();
        LaunchButton.Disabled = !ForceReady && (count is < 1 or > 4 || !validSeed) || Coop && Leading && !_othersReady;
        LaunchButton.TooltipText = Coop && Leading && !_othersReady ? "Every other player must be ready." : "";
        for (var i = 0; i < ForceChoices.Count; i++)
        {
            var unavailable = _forceCards[i].UnavailableReason is not null;
            var selected = ForceChoices[i].ButtonPressed;
            ForceChoices[i].Disabled = ForceReady || unavailable || (count >= ForceRoster.LanceSize && !selected);
            var card = _forceCards[i];
            card.MechName.AddThemeColorOverride("font_color", unavailable ? Ui.Muted : selected ? Ui.Gold : Ui.Text);
            card.CheckBadge.AddThemeStyleboxOverride("panel", selected ? CheckOnBox : CheckOffBox);
            card.CheckMark.Text = selected ? "✓" : "";
        }
    }
    private Biome? SelectedBiome => BiomePicker.Selected > 0 ? Biomes.All[BiomePicker.Selected - 1].Biome : null;
    /// <summary>Picks a biome for the next launch; null picks Random.</summary>
    public void ChooseBiome(Biome? biome)
    {
        BiomePicker.Select(biome is { } chosen ? 1 + Biomes.All.ToList().FindIndex(spec => spec.Biome == chosen) : 0);
        RefreshForceSelection();
    }
    private void Launch()
    {
        if (LaunchButton.Disabled) return;
        var force = _forceIds.Where((_, i) => ForceChoices[i].ButtonPressed).ToArray();
        if (Coop && !Leading) { ForceReady = !ForceReady; RefreshForceSelection(); ForceChosen?.Invoke(force, ForceReady); return; }
        var terrainSeed = int.Parse(TerrainSeedInput.Text, System.Globalization.CultureInfo.InvariantCulture);
        if (Coop) { LaunchRequested?.Invoke(force, terrainSeed); return; }
        var biome = SelectedBiome ?? Biomes.All[Random.Shared.Next(Biomes.All.Count)].Biome;
        Begin(_mission is not null ? CombatSimulation.DeployMission(_roster, force, _mission, terrainSeed: terrainSeed, dropPhase: true)
            : Opponent == SimulationOpponent.Patrol ? CombatSimulation.DeployMission(_roster, force,
                MissionGenerator.SimulatedPatrol(new MissionRandom((ulong)Random.Shared.NextInt64()), Reputation, _roster.LanceMechCount), terrainSeed: terrainSeed, biome: biome,
                dropPhase: true)
            : Opponent == SimulationOpponent.TakeAndHold ? CombatSimulation.DeployMission(_roster, force,
                MissionGenerator.SimulatedTakeAndHold(new MissionRandom((ulong)Random.Shared.NextInt64()), Reputation, _roster.LanceMechCount), terrainSeed: terrainSeed, biome: biome,
                dropPhase: true)
            : CombatSimulation.Deploy(_roster, force, terrainSeed: terrainSeed, opponent: Opponent, biome: biome, dropPhase: true));
    }
    /// <summary>Shows every player's force selection. The leader may launch once every other player is ready.</summary>
    public void ShowDeployment(IReadOnlyList<DeploymentSeat> seats, bool othersReady)
    {
        if (Modal != CombatModal.ForceSelection || !Coop) return;
        _othersReady = othersReady;
        if (!Leading && seats.FirstOrDefault(seat => seat.Slot == Slot) is { } own) ForceReady = own.Ready;
        DeploymentStatus.Text = string.Join("   |   ", seats.Select(seat => $"{ForceRoster.LanceName(seat.Slot)} · {PlayerName(seat.Slot)} · "
            + (seat.Slot == Campaign.LeaderSlot ? "launches when everyone is ready" : seat.Ready ? $"Ready · {seat.Mechs.Length} {(seat.Mechs.Length == 1 ? "mech" : "mechs")}" : "Choosing")));
        RefreshForceSelection();
    }
    private string PlayerName(int slot) => PlayerNames?.ElementAtOrDefault(slot) ?? ForceRoster.LanceName(slot);
    /// <summary>The local player's own lance in this battle, which they order.</summary>
    private IEnumerable<CombatUnit> OwnUnits => Simulation!.Units.Where(unit => Simulation.Commands(Slot, unit));
    /// <summary>Shows a battle: one launched here, or a replica of the leader's.</summary>
    public void Begin(CombatSimulation simulation)
    {
        EjectButton.TooltipText = _roster.Has(Specialty.Ejection)
            ? "Ejection Specialist · 50% chance to avoid the ejection injury. The mech is disabled. Press twice to confirm."
            : "The MechWarrior ejects: they survive, injured, and the mech is left disabled. Press twice to confirm.";
        Simulation = simulation; _launchTonnage = _roster.LanceTonnage;
        // A battle on screen waits for the leader to answer a surrender; a replica only shows the leader's.
        if (!simulation.Replica) simulation.PromptSurrender = true;
        _ejectArmed = 0; Battlefield.Overlay = RangeOverlay.Sensors;
        Battlefield.Slot = Slot; Battlefield.Display(Simulation); Minimap.Display(Simulation); CommandStrip.Show(); _shade.Hide(); Modal = CombatModal.None; Battlefield.CommandsEnabled = true;
        BattleLog.Hide(); BattleLog.Display(Simulation); Layout();
        Battlefield.MouseFilter = MouseFilterEnum.Stop;
        RosterUi.Clear(_unitBar); UnitButtons.Clear(); UnitDolls.Clear(); UnitFaces.Clear(); UnitStatusIcons.Clear(); UnitReadouts.Clear(); UnitHotkeys.Clear();
        RosterUi.Clear(_contactBar); ContactButtons.Clear(); _contactIds.Clear(); _contactDolls.Clear(); _contactIcons.Clear(); _contactRanges.Clear(); _contactMarks.Clear();
        StartAlerts(simulation);
        ShowZones(simulation);
        foreach (var unit in OwnUnits)
        {
            var button = Ui.Button(_unitBar, CardText(unit));
            button.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; HudButton(button);
            button.ClipText = true; button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            // The stress face sits in the top right corner, clear of the names; clicks pass through it.
            var face = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore };
            button.AddChild(face);
            face.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
            face.OffsetLeft = -6 - StressFaceSize; face.OffsetRight = -6; face.OffsetTop = 6; face.OffsetBottom = 6 + StressFaceSize;
            UnitFaces.Add(face);
            // The status glyph mirrors it at the left, beside the hotkey.
            var status = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore, Visible = false };
            button.AddChild(status);
            status.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
            status.OffsetLeft = 20; status.OffsetRight = 20 + StressFaceSize; status.OffsetTop = 6; status.OffsetBottom = 6 + StressFaceSize;
            UnitStatusIcons.Add(status);
            // The doll sits below the names; clicks pass through it to the card.
            var doll = new CombatPaperdoll { Compact = true };
            button.AddChild(doll);
            doll.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
            UnitButtons.Add(button); UnitDolls.Add(doll); AddCardReadouts(button, UnitButtons.Count - 1);
            button.Pressed += () => PressUnitCard(unit.Id, Input.IsKeyPressed(Key.Shift));
        }
        LayoutUnitCards();
        SelectUnits([OwnUnits.First().Id], false);
        _dropBounced = simulation.Drop?.Site(Slot).Bounced ?? 0; _dropNoticeSeconds = 0; _dropping = simulation.Drop is not null; _awaitingLanding = false;
        Battlefield.GrabFocus(); RefreshDetails();
    }
    /// <summary>A unit card: selects its mech, or, when that mech alone is already selected, carries the camera to it.
    /// Nothing for a mech that left the battlefield.</summary>
    public void PressUnitCard(string id, bool additive)
    {
        if (Simulation is null || Simulation.Unit(id).OffField) return;
        if (!additive && Battlefield.InspectedEnemy is null && _selected.Count == 1 && _selected[0] == id) { Battlefield.GlideTo(Simulation.Unit(id).Position); return; }
        Battlefield.InspectedEnemy = null; SelectUnits([id], additive);
    }
    /// <summary>A contact card: carries the camera to the enemy, or where it was last seen, and inspects it while it is detected.</summary>
    public void PressContactCard(string id)
    {
        if (Simulation is null || !Simulation.Contacts(CombatSide.Friendly).TryGetValue(id, out var contact)) return;
        if (contact.Detected) Battlefield.InspectedEnemy = id;
        // The details panel opens first, so the enemy comes to rest clear of it.
        RefreshDetails();
        Battlefield.GlideTo(contact.Detected ? Simulation.Unit(id).Position : contact.LastKnownPosition);
    }
    private void AddContactCard(CombatUnit enemy)
    {
        var card = new Button { FocusMode = FocusModeEnum.None, ClipText = true }; HudButton(card);
        _contactBar.AddChild(card);
        var doll = new CombatPaperdoll { Silhouette = true }; card.AddChild(doll);
        doll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // The silhouette grows with the chassis: a 100-ton mech fills the card, a 20-ton one about two thirds of it.
        var trim = Mathf.Lerp(14, 0, Math.Clamp((enemy.Spec.Tonnage - 20) / 80f, 0, 1));
        doll.OffsetLeft = 6; doll.OffsetRight = -6; doll.OffsetTop = 4 + trim; doll.OffsetBottom = -35;
        Label Line(string text, float top, Color color)
        {
            var label = Ui.Label(card, text, 11, color); label.HorizontalAlignment = HorizontalAlignment.Center;
            label.ClipText = true; label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide); label.OffsetTop = top; label.OffsetBottom = top + 16; label.OffsetLeft = 1; label.OffsetRight = -1;
            return label;
        }
        Line(enemy.Spec.Chassis, -33, Ui.Text); _contactRanges.Add(Line("", -18, Ui.Text));
        var mark = Ui.Label(card, "◎", 15, Ui.Gold); mark.Visible = false; mark.TooltipText = "Priority target";
        mark.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight); mark.OffsetLeft = -20; mark.OffsetRight = -4; mark.OffsetTop = 0; mark.OffsetBottom = 20; _contactMarks.Add(mark);
        var icon = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        card.AddChild(icon); icon.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        icon.OffsetLeft = 3; icon.OffsetTop = 3; icon.OffsetRight = 3 + 16; icon.OffsetBottom = 3 + 16;
        var id = enemy.Id; card.Pressed += () => PressContactCard(id);
        ContactButtons.Add(card); _contactIds.Add(id); _contactDolls.Add(doll); _contactIcons.Add(icon);
    }
    /// <summary>Adds a card for each new contact and shows each card's state: dimmed while lost, with its status once defeated.</summary>
    private bool RefreshContacts()
    {
        var contacts = Simulation!.Contacts(CombatSide.Friendly);
        var added = false;
        foreach (var id in contacts.Keys.Where(id => !_contactIds.Contains(id))) { AddContactCard(Simulation.Unit(id)); added = true; }
        for (var i = 0; i < _contactIds.Count; i++)
        {
            var enemy = Simulation.Unit(_contactIds[i]);
            var detected = contacts.TryGetValue(enemy.Id, out var contact) && contact.Detected;
            var detailed = Simulation.DetailsVisible(CombatSide.Friendly, enemy.Id);
            _contactDolls[i].DisplaySilhouette(enemy, detailed);
            var status = enemy.Defeated ? CombatPaperdoll.StatusIcon(enemy) : null;
            _contactIcons[i].Visible = status is not null;
            if (status is { } shown) { _contactIcons[i].Texture = shown.Icon; _contactIcons[i].SelfModulate = shown.Tint; }
            var card = ContactButtons[i];
            card.Modulate = new Color(1, 1, 1, detected ? 1 : .5f);
            RefreshContactReadouts(i, enemy, contact);
            var inspected = Battlefield.InspectedEnemy == enemy.Id;
            card.AddThemeStyleboxOverride("normal", AlertOn(enemy.Id) ? HudAlertBox : inspected ? HudSelectedBox : HudBox);
            card.TooltipText = (detailed ? enemy.Spec.DisplayName : enemy.Spec.Chassis) + (enemy.Defeated ? $" · {enemy.Status}" : "")
                + (detected ? "" : " · Contact lost: last known position");
        }
        return added;
    }
    private string ObjectiveText() => Simulation!.OnlyFleeingLeft ? "The remaining enemies are fleeing." : Simulation.PatrolObjectiveText() ?? Simulation.TakeAndHoldObjectiveText()
        ?? _mission?.Objective ?? "Defeat the opposing force.";
    /// <summary>One bar per control zone of the battle, or none.</summary>
    private void ShowZones(CombatSimulation? simulation)
    {
        foreach (var bar in _zoneBars) { ZonePanel.RemoveChild(bar); bar.QueueFree(); }
        _zoneBars.Clear();
        foreach (var zone in simulation?.ControlZones ?? [])
        {
            var bar = new ControlZoneBar { Zone = zone }; ZonePanel.AddChild(bar); _zoneBars.Add(bar);
            ZonePanel.MoveChild(bar, _zoneBars.Count - 1);
        }
        ZonePanel.Visible = _zoneBars.Count > 0; ReinforcementLabel.Text = ""; ReinforcementLabel.Visible = false;
    }
    public void SelectUnits(IReadOnlyList<string> ids, bool additive)
    {
        // A mech that left the battlefield is never selected; choosing only such mechs changes nothing.
        if (Simulation is not null && ids.Count > 0 && ids.All(id => Simulation.Unit(id).OffField)) return;
        if (!additive) _selected.Clear();
        foreach (var id in ids.Where(id => Simulation?.Unit(id).OffField == false))
        {
            // Every player sees the whole company, but selects and orders only their own lance.
            if (!Simulation!.Commands(Slot, Simulation.Unit(id))) continue;
            if (additive && _selected.Contains(id)) _selected.Remove(id); else if (!_selected.Contains(id)) _selected.Add(id);
        }
        Battlefield.Selection = _selected; SettingJump = false; RefreshDetails();
    }
    /// <summary>Deselects mechs that left the battlefield.</summary>
    private void DropDeparted()
    {
        if (_selected.RemoveAll(id => Simulation!.Unit(id).OffField) == 0) return;
        Battlefield.Selection = _selected; _ejectArmed = 0; if (_selected.Count == 0) SettingJump = false;
    }
    /// <param name="queue">Queues a Move or Follow behind the selection's other orders.</param>
    public void IssueCommand(Vector2 ground, string? target, MovementMode? mode = null, bool queue = false)
    {
        if (Simulation is null || Modal != CombatModal.None || Simulation.Outcome != CombatOutcome.Ongoing || Simulation.Drop is not null) return;
        if (SettingJump)
        {
            // Mechs are not landing points: a click on one keeps jump targeting armed.
            if (target is null)
            {
                var jumper = Answering(unit => unit.JumpUnavailableReason is null);
                Order(new JumpCommand([.. _selected], ground)); SettingJump = false; Answer(jumper, PilotVoices.MovementAck);
            }
            RefreshDetails(); return;
        }
        // Alt/Ctrl+right-click keeps the chosen mode, exactly as the Walk/Run buttons do.
        if (mode is { } movement) Order(new MovementCommand([.. _selected], movement));
        // An enemy becomes the priority target; players direct movement only with Move and Follow.
        if (target is not null && Simulation.Unit(target) is { Side: CombatSide.Enemy } enemy)
        {
            if (!enemy.Defeated) { Order(new PriorityCommand([.. _selected], target)); Answer(Answering(_ => true), PilotVoices.TargetAck); }
        }
        else
        {
            if (queue) NoticeFullQueues();
            var mover = Answering(unit => !queue || !unit.OrderQueueFull);
            Order(target is null ? new MoveCommand([.. _selected], ground, queue) : new FollowCommand([.. _selected], target, queue));
            Answer(mover, PilotVoices.MovementAck);
        }
        RefreshDetails();
    }
    /// <summary>The MechWarrior who answers an order for the selection: the first selected mech still in the fight that takes it.</summary>
    private CombatUnit? Answering(Func<CombatUnit, bool> takes) =>
        _selected.Select(Simulation!.Unit).FirstOrDefault(unit => !unit.Defeated && takes(unit));
    /// <summary>Plays the answer over the radio, if it is quiet; see SoundPlayer.TryVoice.</summary>
    private void Answer(CombatUnit? unit, string line)
    {
        if (unit is not null && PilotVoices.Clip(unit, line) is { } clip) SoundPlayer.For(this)?.TryVoice(clip);
    }
    private void NoticeFullQueues()
    {
        var full = _selected.Select(Simulation!.Unit).Where(unit => !unit.Defeated && unit.OrderQueueFull).Select(unit => unit.Warrior.Callsign).ToArray();
        if (full.Length == 0) return;
        Notify($"Order queue full ({CombatRules.OrderQueueLimit}): {string.Join(", ", full)}");
        SoundPlayer.For(this)?.Play(Cue.UiError);
    }
    /// <summary>Sends a command as the local player, then shows its effect.</summary>
    private void Send(CombatCommand command)
    {
        if (Simulation is null) return;
        Order(command);
        RefreshDetails();
    }
    /// <summary>Carries out a command as the local player, or sends it to the leader's battle.</summary>
    private void Order(CombatCommand command)
    {
        if (Orders is { } send) send(command); else Simulation!.Execute(command, Slot);
    }
    /// <summary>A card's single line: the pilot's callsign and the mech's chassis, without its model.</summary>
    private static string CardText(CombatUnit unit) => $"{unit.Warrior.Callsign} · {unit.Spec.Chassis}";
    /// <summary>One text line at the card font, with the margins above and below it; the glyphs beside it are no taller.</summary>
    private float UnitCardTextHeight => UnitButtons.Count == 0 ? 0
        : Math.Max(StressFaceSize, UnitButtons[0].GetThemeFont("font").GetHeight(UnitButtons[0].GetThemeFontSize("font_size"))) + 10;
    private float UnitCardGap => Mathf.Round(Size.X * UnitCardGapShare);
    /// <summary>The bar starts one gap in from the left and ends one gap short of the details panel's column, shown or not.</summary>
    private float UnitBarWidth => Math.Max(0, Size.X - SidebarWidth - 2 * UnitCardGap);
    private float SidebarWidth => Size.X < 1100 ? 280 : 330;
    /// <summary>The compact paperdoll's height: whatever the card leaves beneath its names.</summary>
    private float UnitDollHeight => Math.Max(16, _unitBarHeight - UnitCardTextHeight - 4);
    private void LayoutUnitCards()
    {
        // Cards share the bar up to their maximum width, a fixed gap apart, from its left end.
        var bar = UnitBarWidth; var count = UnitButtons.Count; var gap = UnitCardGap;
        _unitBar.AddThemeConstantOverride("separation", (int)gap);
        if (count > 0)
        {
            var width = Mathf.Floor(Math.Min(MaxUnitCardWidth, (bar - gap * (count - 1)) / count));
            foreach (var button in UnitButtons) button.CustomMinimumSize = new Vector2(width, 0);
        }
        foreach (var doll in UnitDolls) { doll.OffsetTop = -UnitDollHeight - 4; doll.OffsetBottom = -4; doll.OffsetLeft = 6; }
        if (count > 0) LayoutCardReadouts(UnitButtons[0].CustomMinimumSize.X);
        // One set of boxes for every card, made again only when the cards change size.
        (_cardBox, _cardSelectedBox, _cardAlertBox) = (CardBox(HudBox), CardBox(HudSelectedBox), CardBox(HudAlertBox));
        var hover = CardBox(HudHoverBox);
        foreach (var button in UnitButtons)
        {
            foreach (var state in new[] { "normal", "disabled" }) button.AddThemeStyleboxOverride(state, _cardBox);
            foreach (var state in new[] { "pressed", "hover_pressed" }) button.AddThemeStyleboxOverride(state, _cardSelectedBox);
            button.AddThemeStyleboxOverride("hover", hover);
        }
    }
    private StyleBox _cardBox = null!, _cardSelectedBox = null!, _cardAlertBox = null!;
    /// <summary>The bright half of an alerted card's flash.</summary>
    private bool AlertOn(string id) => CardFlashing(id) && _flashClock % (2 * FlashHalfSeconds) < FlashHalfSeconds;
    /// <summary>A unit card style with its names clear of the compact paperdoll beneath them.</summary>
    private StyleBox CardBox(StyleBox style)
    {
        var box = (StyleBox)style.Duplicate();
        box.ContentMarginTop = 6; box.ContentMarginBottom = UnitDollHeight + 4;
        box.ContentMarginLeft = StressFaceSize + 22; box.ContentMarginRight = StressFaceSize + 10;
        return box;
    }
    /// <summary>Why no selected unit can jump now, or null when at least one can.</summary>
    public string? JumpBlockedReason => Simulation is null ? "No battle" : JumpUnavailable();
    private string? JumpUnavailable()
    {
        var units = _selected.Select(Simulation!.Unit).ToArray();
        return units.Length == 0 ? "No selection" : units.Any(unit => unit.JumpUnavailableReason is null) ? null
            : string.Join(" · ", units.Select(unit => $"{unit.Warrior.Callsign}: {unit.JumpUnavailableReason}").Distinct());
    }
    /// <summary>Sensor range → Weapon range → Firing arcs → Sensor range, for the whole battlefield.</summary>
    public void CycleRangeOverlay()
    {
        Battlefield.Overlay = (RangeOverlay)(((int)Battlefield.Overlay + 1) % Enum.GetValues<RangeOverlay>().Length);
        Battlefield.QueueRedraw(); RefreshDetails();
    }
    public static string RangeOverlayLabel(RangeOverlay overlay) => overlay switch
    {
        RangeOverlay.WeaponRanges => "Weapon range", RangeOverlay.FiringArcs => "Firing arcs", _ => "Sensor range"
    } + " [R]";
    public void ToggleJump()
    {
        if (Simulation is null || Simulation.Drop is not null) return;
        var blocked = SettingJump ? null : JumpUnavailable();
        SettingJump = !SettingJump && blocked is null;
        if (blocked is not null) RefuseJump(blocked);
        RefreshDetails();
    }
    private void SetHoldFire(bool hold) => Send(new FiringCommand([.. _selected], hold ? FiringMode.HoldFire : FiringMode.FireAtWill));
    /// <summary>F: holds fire unless every selected mech still in the fight already does.</summary>
    private void ToggleHoldFire()
    {
        var active = _selected.Select(Simulation!.Unit).Where(unit => !unit.Defeated).ToArray();
        if (active.Length > 0) SetHoldFire(active.Any(unit => unit.Firing != FiringMode.HoldFire));
    }
    /// <summary>Why the last jump was refused or lapsed, shown as a notice for a moment; null otherwise.</summary>
    public string? JumpNotice => Notice is { } notice && notice.StartsWith("Cannot jump", StringComparison.Ordinal) ? notice : null;
    private void RefuseJump(string reason)
    {
        Notify($"Cannot jump: {reason}");
        SoundPlayer.For(this)?.Play(Cue.UiError);
    }
    private void StopUnits() => Send(new HoldCommand([.. _selected]));
    public void TogglePause()
    {
        if (Simulation is null || Modal != CombatModal.None || Simulation.Outcome != CombatOutcome.Ongoing || Simulation.Drop is not null) return;
        Send(new PauseCommand(!Simulation.PauseHolds.Contains(Slot)));
    }
    /// <summary>Play and Fast-forward: this player picks <paramref name="scale"/> and releases their pause. In co-op the battle
    /// runs at the slowest pick.</summary>
    public void SetSpeed(double scale)
    {
        if (Simulation is null || Modal != CombatModal.None || Simulation.Outcome != CombatOutcome.Ongoing || Simulation.Drop is not null) return;
        Order(new TimeScaleCommand(scale));
        if (Simulation.PauseHolds.Contains(Slot)) Order(new PauseCommand(false));
        RefreshDetails();
    }
    private Button TimeButton(Node parent, TimeControlIcon.Glyph glyph, string tooltip)
    {
        var button = Ui.Button(parent, ""); button.CustomMinimumSize = new Vector2(40, 28); button.TooltipText = tooltip; HudButton(button);
        var icon = new TimeControlIcon(glyph); button.AddChild(icon); _timeIcons[button] = icon;
        return button;
    }
    private void RefreshTimePanel()
    {
        var elapsed = TimeSpan.FromSeconds(Simulation!.Elapsed);
        TimeLabel.Text = elapsed.TotalHours >= 1 ? elapsed.ToString(@"h\:mm\:ss") : elapsed.ToString(@"mm\:ss");
        TimeMode = Pick(Slot);
        var flashOn = _flashClock % (2 * FlashHalfSeconds) < FlashHalfSeconds;
        PaintTimeButton(PauseButton, "Pause", "Pause  [Space]", PauseFlashing && flashOn);
        PaintTimeButton(PlayButton, "1x", "1x  [,]", false);
        PaintTimeButton(FastForwardButton, "4x", "4x  [.]", FastForwardFlashing && flashOn);
    }
    /// <summary>A player slot's pick: "Pause" while their toggle is on, otherwise the speed underneath.</summary>
    private string Pick(int slot) => Simulation!.PauseHolds.Contains(slot) ? "Pause" : Simulation.SpeedPick(slot) == CombatSimulation.FastTimeScale ? "4x" : "1x";
    private void PaintTimeButton(Button button, string mode, string tooltip, bool yellow)
    {
        _timeIcons[button].Color = yellow ? Ui.Background : TimeMode == mode ? Ui.Gold : Ui.Muted;
        foreach (var state in FlashStates)
            if (yellow) button.AddThemeStyleboxOverride(state, _flashBox);
            else if (HudStates.TryGetValue(state, out var hud)) button.AddThemeStyleboxOverride(state, hud); else button.RemoveThemeStyleboxOverride(state);
        var others = Coop ? Simulation!.Players.Where(slot => slot != Slot && Pick(slot) == mode).Select(PlayerName).ToArray() : [];
        button.TooltipText = tooltip + (others.Length > 0 ? $"\nSelected by {string.Join(", ", others)}" : "");
    }
    /// <summary>Whether the pause button is flashing: the battle stands paused, outside the drop phase, the outcome and modals.</summary>
    public bool PauseFlashing => FlashesTime && Simulation!.Paused;
    /// <summary>Whether the fast-forward button is flashing: the battle runs at 1x while at least one player has picked 4x.</summary>
    public bool FastForwardFlashing => FlashesTime && !Simulation!.Paused && Simulation.TimeScale == 1 && Simulation.FastPicks.Count > 0;
    private bool FlashesTime => Simulation is { Outcome: CombatOutcome.Ongoing, Drop: null } && Modal == CombatModal.None;
    /// <summary>Seconds each half of a time button's flash lasts.</summary>
    public const double FlashHalfSeconds = .4;
    public static readonly Color FlashYellow = new("ffe000");
    private static readonly string[] FlashStates = ["normal", "hover", "pressed", "focus"];
    private readonly StyleBoxFlat _flashBox = Ui.Box(FlashYellow, FlashYellow);
    private double _flashClock;
    public void OpenMenu()
    {
        if (Simulation is null || Modal != CombatModal.None || Simulation.Outcome != CombatOutcome.Ongoing) return;
        _resumeRunning = !Simulation.PauseHolds.Contains(Slot); Order(new PauseCommand(true));
        ShowMenu();
    }
    /// <summary>The Combat menu itself; returning from Mission Details reopens it without touching the pause.</summary>
    private void ShowMenu()
    {
        BeginModal(CombatModal.Menu, "Combat paused");
        // With only fleeing enemies left, ending the battle wins it.
        var won = Simulation!.OnlyFleeingLeft;
        RosterUi.Text(_modalContent, won ? "Only fleeing enemies remain. Resume to hunt them down, or end the battle now: a victory, and they all escape."
            : _mission is null ? "Resume the simulation or end it and review damage. This practice battle has no campaign consequences."
            : "Resume the battle, or withdraw and fail the mission. Damage and losses so far are kept.", 16);
        AddAutoPause();
        var actions = ModalActions(); ResumeButton = Ui.Button(actions, "Resume"); ResumeButton.Pressed += Resume;
        MissionDetailsButton = Ui.Button(actions, "Mission Details"); MissionDetailsButton.Pressed += OpenMissionDetails;
        AudioButton = Ui.Button(actions, "Audio"); AudioButton.Pressed += () => AudioRequested?.Invoke();
        EndButton = Ui.Button(actions, _mission is null ? "End Simulation" : won ? "End Battle" : "Withdraw"); EndButton.Pressed += EndSimulation;
        EndButton.Disabled = !Leading; EndButton.TooltipText = Leading ? "" : "Only the leader ends or withdraws from the battle.";
        ResumeButton.CallDeferred(Control.MethodName.GrabFocus); RosterUi.TrapFocus(_shade); PlaceModal();
    }
    /// <summary>The mission's briefing and terms, or the practice battle's opponent, and the battlefield, over the paused battle.</summary>
    public void OpenMissionDetails()
    {
        if (Simulation is null || Modal != CombatModal.Menu) return;
        BeginModal(CombatModal.MissionDetails, _mission?.Name ?? $"Practice battle · {OpponentName(Opponent)}");
        var body = RosterUi.Scroll(_modalContent);
        RosterUi.Text(body, "MISSION", 13, Ui.Gold);
        RosterUi.Text(body, MissionText(), 14);
        RosterUi.Text(body, "BATTLEFIELD", 13, Ui.Gold);
        RosterUi.Text(body, BattlefieldText(Simulation), 14);
        var seedRow = new HBoxContainer(); seedRow.AddThemeConstantOverride("separation", 8); body.AddChild(seedRow);
        var seedLabel = Ui.Label(seedRow, "Terrain seed", 14, Ui.Gold); seedLabel.VerticalAlignment = VerticalAlignment.Center;
        // Read-only, so the seed can be copied to recreate this battlefield.
        var seedCopy = new LineEdit { Text = Simulation.Terrain.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture), Editable = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill };
        seedRow.AddChild(seedCopy);
        var actions = ModalActions();
        MissionDetailsBackButton = Ui.Sound(Ui.Button(actions, "Back"), Cue.UiCancel); MissionDetailsBackButton.Pressed += CloseMissionDetails;
        MissionDetailsBackButton.CallDeferred(Control.MethodName.GrabFocus); RosterUi.TrapFocus(_shade);
    }
    public void CloseMissionDetails()
    {
        if (Modal != CombatModal.MissionDetails) return;
        ShowMenu();
    }
    private static string OpponentName(SimulationOpponent opponent) => opponent switch
    {
        SimulationOpponent.Mirror => "Mirror match", SimulationOpponent.Randomized => "Randomized enemy",
        SimulationOpponent.TakeAndHold => "Take and Hold", _ => "Patrol",
    };
    private string MissionText()
    {
        if (_mission is { } offer)
            return $"{offer.Briefing}\n\nOBJECTIVE\n{offer.Objective}\n\n{MissionsPanel.ContractTerms(offer)}"
                + $"\nEXPECTED OPPOSITION\n{MissionsPanel.OppositionLines(offer, _launchTonnage)}";
        return Opponent switch
        {
            SimulationOpponent.Mirror => "A simulated battle against a mirror of your force and pilot skills.",
            SimulationOpponent.Randomized => "A simulated battle against a fresh enemy draft matching your count and weight categories.",
            SimulationOpponent.TakeAndHold => "A simulated Take and Hold, rolled from your reputation.",
            _ => "A simulated patrol, rolled from your reputation.",
        } + " It has no campaign consequences.";
    }
    internal static string BattlefieldText(CombatSimulation simulation)
    {
        var terrain = simulation.Terrain;
        var lines = new List<string>();
        if (terrain.Biome is { } biome)
        {
            var spec = Biomes.Spec(biome);
            lines.Add($"BIOME  {spec.Name} · {spec.Description}");
            lines.Add($"CLIMATE  {spec.ClimateText}");
        }
        else lines.Add("BIOME  Test terrain");
        string Count(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";
        var features = new List<string> { Count(terrain.Hills.Count, "hill", "hills") };
        if (terrain.Trees.Count > 0) features.Add(Count(terrain.Trees.Count, "tree", "trees"));
        foreach (var (kind, one, many) in new[] { (TerrainKind.Rock, "rock outcrop", "rock outcrops"),
            (TerrainKind.Water, "pool of water", "pools of water"), (TerrainKind.DeepWater, "deep lake", "deep lakes"), (TerrainKind.Ice, "ice sheet", "ice sheets"),
            (TerrainKind.Lava, "lava field", "lava fields") })
            if (terrain.Patches.Count(patch => patch.Kind == kind) is > 0 and var count) features.Add(Count(count, one, many));
        if (terrain.Liquids.Count(body => body.Shape == LiquidShape.Lake) is > 0 and var lakes) features.Add(Count(lakes, "lake", "lakes"));
        if (terrain.Liquids.Count(body => body.Shape == LiquidShape.River) is > 0 and var rivers) features.Add(Count(rivers, "river", "rivers"));
        if (terrain.Liquids.Any(body => body.Shape == LiquidShape.Sea)) features.Add("sea");
        if (terrain.Roads.Count > 0) features.Add(FormattableString.Invariant($"{terrain.Roads.Sum(road => road.Length) / 1000:0.0} km of road"));
        if (terrain.Bridges.Count > 0) features.Add(Count(terrain.Bridges.Count, "bridge", "bridges"));
        if (terrain.Buildings.Count > 0) features.Add(Count(terrain.Buildings.Count, "building", "buildings"));
        lines.Add($"TERRAIN  {string.Join(" · ", features)}");
        if (simulation.Patrol is { } patrol) lines.Add($"PATROL  {patrol.Visited} of {patrol.Layout.PatrolPoints} points visited");
        if (simulation.TakeAndHold is { } hold)
            lines.Add($"OBJECTIVE  {Math.Floor(simulation.Objective!.Control * 100):0}% held · {hold.Arrived} of {hold.Waves} reinforcement {(hold.Waves == 1 ? "wave" : "waves")} arrived");
        lines.Add($"COMBAT TIME  {TimeSpan.FromSeconds(simulation.Elapsed):mm\\:ss}");
        return string.Join("\n", lines);
    }
    public void Resume()
    {
        if (Simulation is null || Modal != CombatModal.Menu) return;
        Order(new PauseCommand(!_resumeRunning)); Modal = CombatModal.None; _shade.Hide(); Battlefield.CommandsEnabled = true;
        Battlefield.MouseFilter = MouseFilterEnum.Stop;
        Battlefield.GrabFocus(); RefreshDetails();
    }
    public void EndSimulation()
    {
        if (!Leading || Simulation is null || Simulation.Replica) return;
        Simulation.End(); ShowResults();
    }
    /// <summary>The leader's settlement of a co-op mission, shown on the results.</summary>
    public void ShowSettlement(string settlement)
    {
        _settlement = settlement;
        if (Modal == CombatModal.Results) ShowResults();
    }
    private void ShowResults()
    {
        if (Simulation is null) return;
        if (_mission is not null && _settlement is null)
        {
            // A victory with something to salvage waits for the leader's choice; anything else settles at once.
            // The other co-op players see the same pool, read-only, until the settlement arrives.
            var report = Simulation.MissionReport();
            SalvagePool = report.Outcome == MissionOutcome.Success ? Salvage.Pool(report, _roster.Has(Specialty.Wrecks)) : [];
            if (SalvagePool.Count == 0 && _settle is not null) _settlement = _settle(Simulation, []);
        }
        else SalvagePool = [];
        var choosing = Leading && _settle is not null && SalvagePool.Count > 0;
        var viewing = !choosing && SalvagePool.Count > 0;
        var extractedEarly = Simulation.Patrol is not null && Simulation.Units.Any(unit => unit.Extracted);
        var title = Simulation.Outcome == CombatOutcome.Ended ? (extractedEarly ? "Extracted before the patrol was complete" + (_mission is null ? "" : " · Mission failed")
                : _mission is null ? "Simulation ended" : "Withdrew · Mission failed")
            : _mission is null ? Simulation.Outcome.ToString() : $"{Simulation.Outcome} · Mission {(Simulation.Outcome == CombatOutcome.Victory ? "succeeded" : "failed")}";
        // A finished battle has nothing left to wait for.
        StopWaitingButton.Hide();
        BeginModal(CombatModal.Results, title);
        ResultsTabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; _modalContent.AddChild(ResultsTabs);
        var outcome = new VBoxContainer { Name = "Outcome" }; outcome.AddThemeConstantOverride("separation", 12); ResultsTabs.AddChild(outcome);
        RosterUi.Text(outcome, $"Combat time {TimeSpan.FromSeconds(Simulation.Elapsed):mm\\:ss}{(_mission is null ? " · Campaign preserved" : "")}", 15, Ui.Gold);
        if (Simulation.TakeAndHoldResultText() is { } held) RosterUi.Text(outcome, held, 14);
        if (_mission is not null && Simulation.Outcome == CombatOutcome.Victory && Simulation.EnemyHoldsField)
            RosterUi.Text(outcome, "No salvage: the opposition still holds the field.", 14, Ui.Muted);
        if (_settlement is not null) RosterUi.Text(outcome, _settlement, 14);
        else if (choosing) RosterUi.Text(outcome, $"Choose salvage from the field: the contract allows {Picks(_mission!.SalvagePicks)}. "
            + $"Up to {Picks(SalvageTuning.ExtraPicks)} more can be taken, at a cost to your reputation.", 14);
        else if (viewing) RosterUi.Text(outcome, $"The leader is choosing salvage: the contract allows {Picks(_mission!.SalvagePicks)}, "
            + $"and up to {Picks(SalvageTuning.ExtraPicks)} more at a cost to reputation.", 14, Ui.Muted);
        else if (_mission is not null) RosterUi.Text(outcome, Simulation.Outcome == CombatOutcome.Victory
            ? "Waiting for the leader to choose salvage and settle the mission…" : "Waiting for the leader to settle the mission…", 14, Ui.Muted);
        RosterUi.Text(outcome, $"Terrain seed: {Simulation.Terrain.Seed} · {BiomeText(Simulation)}", 14, Ui.Muted);
        if (choosing) SalvageCount = RosterUi.Text(outcome, "", 14, Ui.Gold);
        var body = RosterUi.Scroll(outcome);
        if (choosing || viewing) ShowSalvage(body, readOnly: viewing);
        ShowCompanyStatus(body);
        ShowResultTables();
        ShowHighlights();
        ResultsTabs.CurrentTab = Math.Clamp(_resultsTab, 0, ResultsTabs.GetTabCount() - 1);
        ResultsTabs.TabChanged += tab => _resultsTab = (int)tab;
        var actions = ModalActions();
        if (choosing)
        {
            TakeNothingButton = Ui.Button(actions, "Take Nothing"); TakeNothingButton.Pressed += () => SettleSalvage([]);
            ClaimSalvageButton = Ui.Sound(Ui.Button(actions, "Claim Salvage"), Cue.UiConfirm);
            ClaimSalvageButton.Pressed += () => SettleSalvage(ChosenSalvage());
            RefreshSalvage(); TakeNothingButton.CallDeferred(Control.MethodName.GrabFocus); RosterUi.TrapFocus(_shade);
            return;
        }
        // A co-op player other than the leader may leave once the settlement arrives, whether or not the leader has.
        ReturnButton = Ui.Button(actions, CanLeave ? "Return to hangar" : "Waiting for leader"); ReturnButton.Pressed += Exit;
        ReturnButton.Disabled = !CanLeave;
        ReturnButton.CallDeferred(Control.MethodName.GrabFocus); RosterUi.TrapFocus(_shade);
    }
    private static string Picks(int count) => $"{count} {(count == 1 ? "pick" : "picks")}";
    /// <summary>One block per enemy mech: the whole mech, when it can be taken, then each item left working.
    /// Read-only for a co-op player other than the leader: labels to look over, not toggles.</summary>
    private void ShowSalvage(VBoxContainer body, bool readOnly = false)
    {
        SalvageChoices.Clear();
        RosterUi.Text(body, "SALVAGE", 16, Ui.Gold);
        if (_roster.Has(Specialty.Bundling)) RosterUi.Text(body, "Salvage Bundling · Up to 3 matching heat sinks or jump jets per pick.", 13, Ui.Gold);
        foreach (var unit in SalvagePool.GroupBy(option => option.UnitId))
        {
            var enemy = Simulation!.Unit(unit.Key);
            RosterUi.Text(body, $"{enemy.Spec.DisplayName} · {enemy.Status}", 14);
            var row = new HFlowContainer(); row.AddThemeConstantOverride("h_separation", 14); body.AddChild(row);
            foreach (var option in unit)
            {
                var tooltip = SalvageTooltip(option, enemy, readOnly, _roster.Has(Specialty.Appraisal));
                if (readOnly)
                {
                    // Not word-wrapped: a wrapping label in a flow row shrinks to nothing and breaks after every letter.
                    var item = Ui.Label(row, option.WholeMech ? $"Whole mech · {Picks(option.Picks)}" : $"{option.Name} · {Picks(option.Picks)}", 13);
                    item.MouseFilter = MouseFilterEnum.Pass;
                    item.TooltipText = tooltip;
                    continue;
                }
                var choice = new CheckBox { Text = option.WholeMech ? $"Claim whole · {Picks(option.Picks)}" : $"{option.Name} · {Picks(option.Picks)}",
                    FocusMode = FocusModeEnum.All, TooltipText = tooltip };
                row.AddChild(choice); SalvageChoices[option.Claim] = choice;
                choice.Toggled += _ => RefreshSalvage();
            }
        }
    }
    internal static string SalvageTooltip(SalvageOption option, CombatUnit enemy, bool readOnly, bool appraisal)
    {
        var lines = new List<string>();
        if (DefinitionText.WeaponDetails(option.StorageId) is { } details)
        {
            lines.Add(option.Name);
            lines.Add(details);
        }
        if (appraisal)
        {
            var value = option.WholeMech ? MechValue.Value(enemy.Spec) : EquipmentMarket.Price(option.StorageId!);
            lines.Add($"Market value{(option.WholeMech ? " (new)" : "")} · {HangarScreen.Money(value)}");
        }
        if (option.WholeMech && enemy.Status == CombatStatus.Destroyed)
            lines.Add($"Wreck Reclamation · First full repair costs an extra {HangarScreen.Money(RepairTuning.ReclamationFee(enemy.Spec))}");
        lines.Add(option.WholeMech ? $"Joins {(readOnly ? "the" : "your")} hangar's reserves as it stands, with no pilot" : "Goes into hangar storage");
        return string.Join("\n", lines);
    }
    private SalvageClaim[] ChosenSalvage() => SalvagePool.Select(option => option.Claim)
        .Where(claim => SalvageChoices.TryGetValue(claim, out var choice) && choice.ButtonPressed && !choice.Disabled).ToArray();
    /// <summary>A mech claimed whole cannot also be stripped; the count shows what extra picks will cost.</summary>
    private void RefreshSalvage()
    {
        if (_mission is null) return;
        var whole = SalvagePool.Where(option => option.WholeMech && SalvageChoices[option.Claim].ButtonPressed).Select(option => option.UnitId).ToHashSet();
        foreach (var option in SalvagePool.Where(option => !option.WholeMech))
            SalvageChoices[option.Claim].Disabled = whole.Contains(option.UnitId);
        var selected = ChosenSalvage().ToHashSet();
        var picks = Salvage.Cost(SalvagePool.Where(option => selected.Contains(option.Claim)), _roster.Has(Specialty.Bundling));
        var over = Math.Max(0, picks - _mission.SalvagePicks); var limit = _mission.SalvagePicks + SalvageTuning.ExtraPicks;
        var cost = new List<string>();
        if (_mission.Employer.Faction is { } employer) cost.Add($"{Factions.Spec(employer).ShortName} −{over * -ReputationTuning.EmployerSalvagePerPick / ReputationTuning.Scale}");
        cost.Add($"ComStar −{(over * -ReputationTuning.ComStarSalvagePerPick / (double)ReputationTuning.Scale).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}");
        SalvageCount.Text = $"Picks {picks} of {_mission.SalvagePicks}" + (over > 0 ? $" · {over} over the allotment: {string.Join(", ", cost)} reputation" : "")
            + (picks > limit ? $" · at most {limit} can be taken" : "");
        SalvageCount.AddThemeColorOverride("font_color", picks > limit ? new Color("e7a185") : Ui.Gold);
        ClaimSalvageButton.Disabled = picks == 0 || picks > limit;
    }
    private void SettleSalvage(SalvageClaim[] claims)
    {
        if (Simulation is null || _settle is null || _settlement is not null) return;
        _settlement = _settle(Simulation, claims); SalvagePool = []; ShowResults();
    }
    private void Exit()
    {
        // Salvage must be claimed or declined before the results close.
        if (!CanLeave || Modal == CombatModal.Results && SalvagePool.Count > 0) return;
        Close();
    }
    /// <summary>The leader may always leave; another co-op player leaves the results once the leader's settlement arrives.</summary>
    private bool CanLeave => Leading || Modal == CombatModal.Results && _settlement is not null;
    /// <summary>Leaves the screen; a co-op player other than the leader leaves force selection when the leader does.</summary>
    public void Close() { Battlefield.CancelDrag(); Hide(); Closed?.Invoke(); }
    /// <summary>Shows a player's ping on the battlefield.</summary>
    public void ShowPing(int slot, Vector2 point) => Battlefield.Ping(point, PlayerName(slot), slot == Slot ? Ui.Gold : new Color("7fd4ff"));
    private void ToggleBattleLog()
    {
        if (Simulation is null || Modal != CombatModal.None) return;
        Battlefield.CancelDrag(); BattleLog.Visible = !BattleLog.Visible; Layout();
    }
    private void ToggleControls()
    {
        if (ControlsPanel.Visible) { ControlsPanel.Hide(); return; }
        if (Simulation is null || Modal != CombatModal.None) return;
        ControlsPanel.Display(Coop); ControlsPanel.Show();
    }
    public bool HandleKey(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return false;
        if (key.Keycode == Key.Escape)
        {
            if (Modal is CombatModal.OpponentSelection or CombatModal.ForceSelection or CombatModal.Results) Exit();
            else if (Modal == CombatModal.Menu) Resume();
            else if (Modal == CombatModal.MissionDetails) CloseMissionDetails();
            else if (SettingJump) { SettingJump = false; RefreshDetails(); }
            else if (ControlsPanel.Visible) ControlsPanel.Hide();
            else OpenMenu();
            return true;
        }
        // The tactical view has one global focus: only a modal holds these keys back.
        if (key.Keycode == Key.Space && Modal == CombatModal.None) { TogglePause(); return true; }
        var speedKey = key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;
        if (speedKey is Key.Comma or Key.Period && Modal == CombatModal.None)
        { SetSpeed(speedKey == Key.Comma ? 1 : CombatSimulation.FastTimeScale); return true; }
        if (Simulation is null || Modal != CombatModal.None || key.CtrlPressed || key.AltPressed || key.MetaPressed) return false;
        var code = key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;
        // ? is Shift+/ on most layouts; the typed character covers the others.
        if (key.Unicode == '?' || code == Key.Slash && key.ShiftPressed) { ToggleControls(); return true; }
        if (code is >= Key.Key1 and <= Key.Key4)
        {
            var slot = (int)code - (int)Key.Key1;
            var unit = OwnUnits.ElementAtOrDefault(slot);
            if (unit is { OffField: false })
            {
                Battlefield.CancelDrag(); Battlefield.InspectedEnemy = null;
                SelectUnits([unit.Id], key.ShiftPressed);
            }
            return true;
        }
        if (code == Key.Key5) { SelectAll(); return true; }
        Action? order = code switch
        {
            Key.M => ToggleMinimap,
            Key.Z => StopUnits,
            Key.X => () => Send(new MovementCommand([.. _selected], MovementMode.Walk)),
            Key.C => () => Send(new MovementCommand([.. _selected], MovementMode.Run)),
            Key.F => ToggleHoldFire,
            Key.J => ToggleJump,
            Key.R => CycleRangeOverlay,
            Key.T => Battlefield.CycleShoulderView,
            Key.V => () => { if (Battlefield.GroundUnder(Battlefield.GetLocalMousePosition()) is { } point) PingRequested?.Invoke(point); },
            _ => null
        };
        if (order is not null) { order(); return true; }
        if (code == Key.Quoteleft || key.Keycode == Key.Asciitilde)
        {
            if (key.ShiftPressed || key.Keycode == Key.Asciitilde) ToggleBattleLog();
            else Battlefield.ResetToSelection();
            return true;
        }
        if (key.Keycode == Key.Home) { Battlefield.ResetToArena(); return true; }
        return false;
    }
    public override void _Process(double delta)
    {
        if (!Visible || Simulation is null || Modal is CombatModal.ForceSelection or CombatModal.Results) return;
        if (Modal == CombatModal.None) Simulation.Advance(delta);
        if (Simulation.Outcome != CombatOutcome.Ongoing) { ShowResults(); return; }
        if (_selected.Any(id => Simulation.Unit(id).OffField)) RefreshDetails();
        SelectFirstLanded();
        SoundHeatAlarm(delta);
        _uiElapsed += delta; _flashClock += delta; AdvanceAlerts(delta);
        if (_ejectArmed > 0 && (_ejectArmed -= delta) <= 0) { _ejectArmed = 0; RefreshDetails(); }
        FadeNotice(delta);
        if (_dropNoticeSeconds > 0) _dropNoticeSeconds = Math.Max(0, _dropNoticeSeconds - delta);
        if (_uiElapsed >= .1) { _uiElapsed = 0; RefreshAlerts(); RefreshDetails(); }
    }
    /// <summary>While one of the player's own mechs runs hot enough for heat penalties, an alarm sounds every couple of seconds; the alert feed
    /// names the mech as it overheats and its card flashes with each alarm.</summary>
    private void SoundHeatAlarm(double delta)
    {
        _heatAlarm = Math.Max(0, _heatAlarm - delta);
        if (Simulation!.Paused || _heatAlarm > 0) return;
        var hot = OwnUnits.Where(unit => unit.Active && unit.Heat >= CombatRules.HotHeat).ToArray();
        if (hot.Length == 0) return;
        foreach (var unit in hot) _cardFlash[unit.Id] = Math.Max(_cardFlash.GetValueOrDefault(unit.Id), 2 * FlashHalfSeconds);
        SoundPlayer.For(this)?.Play(Cue.HeatWarning);
        _heatAlarm = HeatAlarmSeconds;
    }
    private const double HeatAlarmSeconds = 2;
    private double _heatAlarm;
    private void RefreshDetails()
    {
        if (Simulation is null) return;
        DropDeparted();
        RefreshSurrender(); RefreshDrop();
        // Overlays that change size or appear move what lies below them.
        var relayout = RefreshContacts();
        var objective = ObjectiveText();
        if (ObjectiveLabel.Text != objective || ObjectiveLabel.Visible != (objective != ""))
        { ObjectiveLabel.Text = objective; ObjectiveLabel.Visible = objective != ""; relayout = true; }
        foreach (var bar in _zoneBars) bar.QueueRedraw();
        var reinforcements = Simulation.ReinforcementText() ?? "";
        if (ReinforcementLabel.Text != reinforcements)
        {
            relayout |= ReinforcementLabel.Visible != (reinforcements != "") || ReinforcementLabel.Text.Length != reinforcements.Length;
            ReinforcementLabel.Text = reinforcements; ReinforcementLabel.Visible = reinforcements != "";
        }
        // The time panel shows the local player's own pick and flashes for the battle's state and other players' picks.
        RefreshTimePanel();
        // Jump targeting lapses once no selected unit can still jump.
        if (SettingJump && JumpUnavailable() is { } lapsed) { SettingJump = false; RefuseJump(lapsed); }
        Battlefield.JumpArmed = SettingJump;
        var friends = OwnUnits.ToArray();
        for (var i = 0; i < UnitButtons.Count; i++)
        {
            var friend = friends[i]; var button = UnitButtons[i];
            button.Text = CardText(friend);
            // The tooltip keeps the full model and state the glyphs stand for.
            button.TooltipText = $"{friend.Spec.DisplayName} · {friend.Status}{friend.StanceText()}{friend.ConductText()}{StressReadout(friend)}\n{HeatReadout(friend)}";
            var status = CombatPaperdoll.StatusIcon(friend);
            UnitStatusIcons[i].Visible = status is not null;
            if (status is { } shown) { UnitStatusIcons[i].Texture = shown.Icon; UnitStatusIcons[i].SelfModulate = shown.Tint; }
            button.AddThemeStyleboxOverride("normal", AlertOn(friend.Id) ? _cardAlertBox : _selected.Contains(friend.Id) ? _cardSelectedBox : _cardBox);
            RefreshCardReadouts(i, friend);
            // A friendly card shows its MechWarrior's stress as a tinted face beside the callsign.
            UnitFaces[i].Visible = !friend.Defeated; UnitFaces[i].Texture = CombatPaperdoll.StressIcon(friend.Stress);
            UnitFaces[i].SelfModulate = CombatPaperdoll.StressColor(friend.Stress);
            UnitDolls[i].Display(friend);
        }
        var primary = _selected.FirstOrDefault(); var unit = primary is null ? null : Simulation.Unit(primary);
        var active = _selected.Select(Simulation.Unit).Where(item => !item.Defeated).ToArray();
        var inspected = Battlefield.InspectedEnemy;
        if (inspected is not null && !Simulation.Detected(CombatSide.Friendly, inspected))
            Battlefield.InspectedEnemy = inspected = null;
        // With nothing selected or inspected, the details panel is hidden.
        var details = unit is not null || inspected is not null;
        if (_sidebar.Visible != details) { _sidebar.Visible = details; relayout = true; }
        if (relayout) Layout();
        // Until the drop is made there is nothing to order yet.
        var dropping = Simulation.Drop is not null;
        _settings.Visible = active.Length > 0 && inspected is null && !dropping;
        _weapons.Visible = inspected is null;
        _weaponsTitle.Visible = unit is not null && inspected is null;
        _enemyInfo.Visible = inspected is not null;
        RefreshStrip(active);
        if (inspected is null) RefreshOrders(active); else { _orderInfo.Hide(); _priorityRow.Hide(); }
        // A group's ammo gauge belongs to its first mech with ammo weapons and sets every such mech.
        Paperdoll.Display(unit, unit is { HasAmmoWeapons: true } ? unit : active.FirstOrDefault(item => item.HasAmmoWeapons));
        PilotRow.Visible = unit is not null && inspected is null;
        _signatureRow.Visible = unit is not null && inspected is null && OnField(unit);
        if (_signatureRow.Visible) SignatureScope.Signature = Simulation.Signature(unit!).Total;
        if (unit is not null && inspected is null)
        {
            PilotInfo.Text = PilotBlock(unit);
            if (PilotRow.TooltipText != PilotTooltip(unit.Warrior)) { PilotPortrait.Texture = Ui.LoadTexture(unit.Warrior.Artwork); PilotRow.TooltipText = PilotTooltip(unit.Warrior); }
        }
        if (_primary != primary)
        {
            _primary = primary; RosterUi.Clear(_weapons); _weaponControls.Clear();
            if (unit is not null)
                foreach (var weapon in unit.Weapons)
                {
                    var index = _weaponControls.Count; var battle = Simulation;
                    var toggle = new WeaponToggle(weapon, index, () => battle.ReadToHit(unit, weapon));
                    _weapons.AddChild(toggle); _weaponControls.Add((weapon, toggle));
                    toggle.Toggled += value => Send(new WeaponCommand(primary!, index, value));
                }
        }
        if (inspected is not null)
        {
            var enemy = Simulation.Unit(inspected);
            var detailed = Simulation.DetailsVisible(CombatSide.Friendly, inspected);
            _selectionTitle.Text = detailed ? enemy.Spec.DisplayName : enemy.Spec.Chassis;
            _unitInfo.Text = (detailed ? $"OPPOSITION · {enemy.Spec.Tonnage}t · {enemy.Status}{enemy.StanceText()}{enemy.ConductText()}"
                : $"OPPOSITION · {enemy.Spec.Tonnage}t · Model identified\nClose to half detection range for its condition.") + VegetationText(enemy);
            Paperdoll.Display(detailed ? enemy : null);
            _targetInfo.Text = RangeTo(enemy.Position) is { } range ? $"{range:0} m away · {CombatPaperdoll.Kmh(Math.Abs(enemy.CurrentSpeed))} km/h" : "";
            _targetInfo.Visible = _targetInfo.Text != "";
            _enemyInfo.Text = EnemyText(enemy, detailed);
            return;
        }
        if (unit is null) return;
        _selectionTitle.Text = _selected.Count > 1 ? $"{_selected.Count} selected · {unit.Warrior.Callsign}" : $"{unit.Warrior.Callsign} · {unit.Spec.Chassis}";
        // Heat, cooling and jump state are left to the dolls, cards, controls and battlefield.
        _unitInfo.Text = $"{unit.Spec.DisplayName} · {unit.Spec.Tonnage}t · {unit.Status}{unit.StanceText()}{VegetationText(unit)}";
        _weaponsTitle.Text = _selected.Count > 1 ? $"WEAPONS · {unit.Warrior.Callsign}" : "WEAPONS";
        EjectButton.Text = _ejectArmed > 0 ? "Confirm Eject" : "Eject";
        EjectButton.Modulate = _ejectArmed > 0 ? new Color("ff9a7a") : Colors.White;
        EjectButton.Disabled = dropping || active.All(item => item.Ejected); EjectButton.Visible = active.Length > 0;
        if (active.Length > 0)
        {
            _groupInfo.Visible = active.Length > 1;
            _groupInfo.Text = $"{active.Length} units · Speed: {(active.Select(item => CombatPaperdoll.Kmh(item.DesiredSpeed)).Distinct().Count() > 1 ? "Mixed" : $"{CombatPaperdoll.Kmh(active[0].DesiredSpeed)} km/h")} · Hold fire: {(active.Select(item => item.Firing).Distinct().Count() > 1 ? "Mixed" : active[0].Firing == FiringMode.HoldFire ? "On" : "Off")}\n"
                + $"Heat limit: {(active.Select(item => item.HeatLimit).Distinct().Count() > 1 ? "Mixed" : active[0].HeatLimit.ToString())}"
                + (active.Where(item => item.HasAmmoWeapons).Select(item => item.AmmoEconomy).Distinct().ToArray() is { Length: > 0 } economies
                    ? $" · Ammo economy: {(economies.Length > 1 ? "Mixed" : economies[0].ToString())}" : "");
            _refreshing = true;
            HoldFireToggle.SetPressedNoSignal(active.All(item => item.Firing == FiringMode.HoldFire));
            HoldFireToggle.TooltipText = "While ticked, the selected mechs fire at nothing, their priority target included. Unticked, they fire at whatever they can hit.";
            var maintaining = active.All(item => item.MaintainRange);
            MaintainRangeToggle.SetPressedNoSignal(maintaining);
            // Leave a drag in progress alone; the reading follows the handle until it is let go.
            if (!_draggingDistance)
            {
                DistanceSlider.SetValueNoSignal(active[0].PreferredDistance);
                DistanceValue.Text = active.Select(item => item.PreferredDistance).Distinct().Count() > 1 ? "Mixed" : $"{active[0].PreferredDistance:0} m";
            }
            DistanceSlider.Modulate = maintaining ? Colors.White : new Color(1, 1, 1, .45f);
            const string tip = "Without a Move or Follow order, keep this range from the priority target. Applies to all selected units that are not defeated.";
            MaintainRangeToggle.TooltipText = DistanceSlider.TooltipText = tip;
            _refreshing = false;
        }
        var firingTarget = Simulation.SelectAimTarget(unit);
        var target = firingTarget ?? Simulation.AimPreview(unit);
        // A mech out of the fight, or still to drop, has no contact to look for.
        _targetInfo.Visible = !unit.Defeated && !dropping;
        _targetInfo.Text = (target is null ? (Simulation.Patrol is not null ? "No contact · continue the patrol"
            : Simulation.TakeAndHold is not null ? $"No contact · {Simulation.TakeAndHoldObjectiveText()!.ToLowerInvariant()}" : "No contact · move toward arena center") : $"{(firingTarget is null ? "Aim preview" : "Target")}: {target.Spec.Chassis} · {unit.Position.DistanceTo(target.Position):0} m");
        if (target is not null)
        {
            var clear = Simulation.Sight(unit, target);
            var cover = Simulation.VegetationModifier(unit.Position, target.Position);
            var spotter = firingTarget is null ? null : unit.Weapons.Where(weapon => weapon.Enabled && unit.WeaponUsable(weapon))
                .Select(weapon => Simulation.IndirectSpotter(unit, firingTarget, weapon)).FirstOrDefault(item => item is not null);
            _targetInfo.Text += spotter is not null ? $"\nIndirect fire · spotted by {Simulation.SlotLabel(spotter)} · +{(unit.Has(Specialty.Lrm) ? 0 : CombatRules.IndirectFireModifier)}"
                : !clear ? "\nLine of fire blocked by terrain" : CombatRules.ModifierText(cover) != "+0" ? $"\nVegetation: {CombatRules.ModifierText(cover)} hit difficulty" : "\nClear line of fire";
        }
        var rearTarget = Simulation.SelectRearTarget(unit);
        var weaponStatuses = Simulation.WeaponStatuses(unit, firingTarget, rearTarget, target);
        for (var i = 0; i < _weaponControls.Count; i++)
        {
            var (weapon, control) = _weaponControls[i];
            control.Disabled = unit.Defeated || !unit.WeaponUsable(weapon);
            var weaponTarget = weapon.Spec.Rear ? rearTarget : firingTarget;
            var status = weaponStatuses[i];
            control.Display(status, weaponTarget is null || unit.Defeated ? null : CombatRules.ChanceText(Simulation.TerrainHitChance(unit, weaponTarget, weapon)),
                weapon.Spec.AmmoKind is { } ammo ? unit.AmmoRemaining(ammo) : null);
        }
    }
    /// <summary>A sidebar checkbox without boxes around it, so it takes the same space in every state.</summary>
    private static CheckBox Plain(CheckBox box)
    {
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" }) box.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        return Ui.Outlined(box);
    }
    /// <summary>" · Stress: Excited (skills −1)" for a friendly MechWarrior still in the fight. Enemy stress is never shown.</summary>
    internal static string StressReadout(CombatUnit unit) => unit.Side != CombatSide.Friendly || unit.Defeated ? ""
        : $" · Stress: {unit.Stress}" + (unit.StressPenalty > 0 ? $" (skills −{unit.StressPenalty})" : "");
    /// <summary>The details panel's pilot: name, and stress while still in the fight.</summary>
    internal static string PilotBlock(CombatUnit unit) => unit.Warrior.Name + StressReadout(unit).Replace(" · ", "\n");
    internal static string PilotTooltip(WarriorSpec warrior) => $"{RosterUi.SkillLines(warrior)}\n{warrior.Experience}";
    internal static string BiomeText(CombatSimulation simulation) => simulation.Terrain.Biome is { } biome ? Biomes.Spec(biome).Name : "Test terrain";
    internal static string HeatReadout(CombatUnit unit) =>
        $"Heat {unit.Heat:0.0} · {unit.HeatBand}{(unit.Side == CombatSide.Friendly ? $" · Heat limit {unit.HeatLimit}" : "")}\n"
        + (unit.HeatSpeedMultiplier < .995f ? $"Speed −{(1 - unit.HeatSpeedMultiplier) * 100:0}% · To hit {CombatRules.ModifierText(unit.HeatAimModifier)}\n" : "")
        + $"Cooling {unit.CoolingRate:0.00} heat/s · {unit.EffectiveHeatSinks}/{unit.Spec.HeatSinks} {DefinitionText.HeatSinks(unit.Spec.HeatSinkType)} sinks"
        + (unit.Systems.Thermodynamics ? $" · Thermodynamics +{(unit.SinkMultiplier - 1) * 100:0}%" : "")
        + (unit.Climate is { } climate ? $" × {climate.EfficiencyText}"
            + $"\nAmbient {climate.Ambient:0} · {(unit.AmbientHeatRate >= 0 ? "+" : "−")}{Math.Abs(unit.AmbientHeatRate):0.00} heat/s" : "")
        + (unit.Shutdown && !unit.Defeated ? $"\nAutomatic restart below {unit.RestartHeat:0} heat" : "");

}
