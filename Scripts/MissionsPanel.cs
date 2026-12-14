using Godot;
using System.Globalization;

namespace Mech;

/// <summary>How the available offers in the dispatch list are ordered; the underlying board stays oldest first.</summary>
public enum MissionSort { Posted, Payment, Value, Travel, Threat }

/// <summary>The office phone's contract dispatch terminal: diplomatic standing across the Inner Sphere, a filterable and sortable
/// feed of mission offers, a structured contract dossier with compensation breakdown, relative-strength threat gauges and planetary
/// telemetry, and an interactive sector transit radar.</summary>
public partial class MissionsPanel : Control
{
    public event Action? Closed;
    /// <summary>Opens the negotiation over an offer, where it is accepted.</summary>
    public event Action<string>? NegotiateRequested;
    public event Action? AbandonRequested;
    /// <summary>The available offer being viewed left the board while the panel was open; the panel now shows the list's first offer.</summary>
    public event Action<MissionOffer>? OfferWithdrawn;
    /// <summary>Only the leader negotiates, accepts and abandons missions; the other players browse the offers and follow negotiations.</summary>
    public bool LeaderControls { get; set; } = true;
    public Button CloseButton { get; private set; } = null!;
    public Button NegotiateButton { get; private set; } = null!;
    public Button AbandonButton { get; private set; } = null!;
    public OptionButton SortPicker { get; private set; } = null!;
    public Button FilterButton(MissionKind? kind) => kind is { } k ? _kindButtons[k] : _allFilterButton;
    public SectorRadar Radar { get; private set; } = null!;
    public string HintText => _acceptHint.Text;
    /// <summary>The viewed offer's status line, such as "AVAILABLE OFFER · NEGOTIATIONS BROKEN OFF".</summary>
    public string StatusText => _status.Text;
    public Label MissionName { get; private set; } = null!;
    /// <summary>The list button of the offer shown in the details.</summary>
    public Button? ViewedButton => _missionButtons.FirstOrDefault(button => button.ButtonPressed);
    public IReadOnlyList<Button> MissionButtons => _missionButtons;
    /// <summary>Canonical contract terms summary for the viewed offer (standing terms, and initial terms once changed).</summary>
    public string TermsText { get; private set; } = "";
    public IReadOnlyList<Label> ReputationLabels => _reputationLabels;
    public MissionKind? ActiveKindFilter => _kindFilter;
    public MissionSort ActiveSort => _sort;

    private readonly List<MissionOfferCard> _missionButtons = [];
    private readonly List<Label> _reputationLabels = [];
    private readonly Dictionary<Faction, StandingChip> _standingChips = [];
    private readonly Dictionary<MissionKind, Button> _kindButtons = [];
    private Button _allFilterButton = null!;

    private Campaign _campaign = null!;
    private MissionBoard _board = null!;
    private string? _viewedId;
    /// <summary>The available offer last shown in the details, or null when the current mission or nothing was shown.</summary>
    private MissionOffer? _viewedOffer;
    private MissionKind? _kindFilter;
    private MissionSort _sort = MissionSort.Posted;

    // Layout shell
    private PanelContainer _panel = null!;
    private Label _headerContext = null!;
    private Label _offerCountBadge = null!;
    private GridContainer _reputationGrid = null!;
    private VBoxContainer _leftPane = null!;
    private VBoxContainer _index = null!;
    private ScrollContainer _dossierScroll = null!;
    private VBoxContainer _dossierBody = null!;
    private Control _dossierCards = null!;
    private PanelContainer _emptyCard = null!;
    private Label _emptyTitle = null!;
    private Label _emptyBody = null!;

    // Dossier header
    private PanelContainer _headerCard = null!;
    private ColorRect _headerAccent = null!;
    private Label _status = null!;
    private Label _kindBadge = null!;
    private Label _postedLabel = null!;
    private FactionEmblem _employerEmblem = null!;
    private Label _employerName = null!;
    private Label _employerStanding = null!;
    private FactionEmblem _opponentEmblem = null!;
    private Label _opponentName = null!;
    private Label _opponentStanding = null!;
    private HFlowContainer _stakesRow = null!;

    // Briefing & objective
    private Label _briefing = null!;
    private Label _objective = null!;
    private Label _objectiveMeta = null!;

    // Core two-column intel
    private BoxContainer _intelGrid = null!;
    private Label _totalValueLabel = null!;
    private Label _paymentValue = null!;
    private Label _paymentSub = null!;
    private Label _salvageValue = null!;
    private Label _salvageSub = null!;
    private Label _insuranceValue = null!;
    private Label _insuranceSub = null!;
    private ValueSplitBar _valueBar = null!;
    private Label _valueLegend = null!;
    private Label _initialTermsLabel = null!;
    private Label _dispositionLabel = null!;

    private Label _lanceBenchmark = null!;
    private VBoxContainer _oppositionList = null!;
    private Label _biomeBadge = null!;
    private Label _climateHeat = null!;
    private Label _climateCooling = null!;
    private Label _worldOwner = null!;
    private Label _biomeDescription = null!;

    // Sector transit card
    private BoxContainer _transitSplit = null!;
    private Label _locationValue = null!;
    private Label _routeValue = null!;
    private Label _travelValue = null!;
    private Label _deadlineValue = null!;

    // Footer
    private Label _acceptHint = null!;

    // Colors (pure value structs so Tests.Unit can call static helpers without Godot engine initialization).
    private static readonly Color FrameFill = new("1b2019");
    private static readonly Color CardFill = new("151b16");
    private static readonly Color InsetFill = new("101511");
    private static readonly Color PaymentColor = new("d9b86c");
    private static readonly Color SalvageColor = new("6eb896");
    private static readonly Color InsuranceColor = new("6c9cc4");
    private static readonly Color DangerColor = new("e07a5a");
    private static readonly Color PositiveColor = new("8fc77e");

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0, 0, 0, .72f), MouseFilter = MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);

        _panel = new PanelContainer();
        _panel.AddThemeStyleboxOverride("panel", MakeBox(FrameFill, Ui.Gold, 2, 16, 12));
        AddChild(_panel);

        var body = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 8);
        _panel.AddChild(body);

        BuildHeader(body);
        BuildReputationBar(body);

        var content = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("separation", 14);
        body.AddChild(content);

        BuildLeftDispatchPane(content);
        BuildRightDossierPane(content);

        _panel.MinimumSizeChanged += () => Callable.From(Layout).CallDeferred();
        Resized += Layout;
        Layout();
        Hide();
    }

    private void BuildHeader(Container parent)
    {
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 12);
        parent.AddChild(top);

        var left = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        left.AddThemeConstantOverride("separation", 1);
        top.AddChild(left);

        _headerContext = Ui.Label(left, "HPG CONTRACT DISPATCH", 11, Ui.Muted);
        _headerContext.ClipText = true;

        var titleRow = new HBoxContainer();
        titleRow.AddThemeConstantOverride("separation", 10);
        left.AddChild(titleRow);

        Ui.Label(titleRow, "MISSION OFFERS", 22, Ui.Gold);
        _offerCountBadge = Pill(titleRow, "", 11, Ui.Text, InsetFill, Ui.Line);

        CloseButton = Ui.Sound(Ui.Button(top, "Back to office"), Cue.UiCancel);
        CloseButton.CustomMinimumSize = new Vector2(138, 36);
        CloseButton.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        CloseButton.Pressed += () => Closed?.Invoke();
    }

    private void BuildReputationBar(Container parent)
    {
        _reputationGrid = new GridContainer { Columns = 6, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _reputationGrid.AddThemeConstantOverride("h_separation", 5);
        _reputationGrid.AddThemeConstantOverride("v_separation", 5);
        parent.AddChild(_reputationGrid);

        foreach (var spec in Factions.All)
        {
            var chip = new StandingChip(spec);
            _reputationGrid.AddChild(chip);
            _standingChips[spec.Faction] = chip;
            _reputationLabels.Add(chip.StandingLabel);
        }
    }

    private void BuildLeftDispatchPane(Container parent)
    {
        _leftPane = new VBoxContainer { CustomMinimumSize = new Vector2(360, 0), SizeFlagsVertical = SizeFlags.ExpandFill };
        _leftPane.AddThemeConstantOverride("separation", 6);
        parent.AddChild(_leftPane);

        // Kind filter pills
        var filterRow = new HBoxContainer();
        filterRow.AddThemeConstantOverride("separation", 4);
        _leftPane.AddChild(filterRow);
        AddFilterButton(filterRow, null, "All");
        AddFilterButton(filterRow, MissionKind.Raid, "Raid");
        AddFilterButton(filterRow, MissionKind.Defense, "Defense");
        AddFilterButton(filterRow, MissionKind.Patrol, "Patrol");
        AddFilterButton(filterRow, MissionKind.TakeAndHold, "Hold");

        // Sort row
        var sortRow = new HBoxContainer();
        sortRow.AddThemeConstantOverride("separation", 8);
        _leftPane.AddChild(sortRow);
        Ui.Label(sortRow, "ORDER", 11, Ui.Muted);
        SortPicker = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(0, 26) };
        SortPicker.AddThemeFontSizeOverride("font_size", 12);
        SortPicker.AddItem("Posted (oldest first)", (int)MissionSort.Posted);
        SortPicker.AddItem("Highest payment", (int)MissionSort.Payment);
        SortPicker.AddItem("Highest total value", (int)MissionSort.Value);
        SortPicker.AddItem("Shortest travel", (int)MissionSort.Travel);
        SortPicker.AddItem("Lowest threat", (int)MissionSort.Threat);
        SortPicker.ItemSelected += index => { _sort = (MissionSort)SortPicker.GetItemId((int)index); RebuildList(); ShowDetails(); };
        sortRow.AddChild(SortPicker);

        var listWell = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        listWell.AddThemeStyleboxOverride("panel", MakeBox(InsetFill, Ui.Line, 1, 6, 6));
        _leftPane.AddChild(listWell);

        _index = RosterUi.Scroll(listWell);
        _index.AddThemeConstantOverride("separation", 6);
    }

    private void AddFilterButton(Container parent, MissionKind? kind, string text)
    {
        var button = Ui.Button(parent, text);
        button.ToggleMode = true;
        button.ButtonPressed = kind is null;
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.CustomMinimumSize = new Vector2(0, 26);
        button.AddThemeFontSizeOverride("font_size", 11);
        button.AddThemeStyleboxOverride("normal", MakeBox(CardFill, Ui.Line, 1, 5, 3));
        button.AddThemeStyleboxOverride("hover", MakeBox(new Color("262f23"), Ui.Gold, 1, 5, 3));
        button.AddThemeStyleboxOverride("pressed", MakeBox(new Color("323b29"), Ui.Gold, 1, 5, 3));
        button.Pressed += () => SelectFilter(kind);
        if (kind is { } k) _kindButtons[k] = button; else _allFilterButton = button;
    }

    private void BuildRightDossierPane(Container parent)
    {
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", 8);
        parent.AddChild(right);

        _dossierScroll = new ScrollContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        right.AddChild(_dossierScroll);

        _dossierBody = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _dossierBody.AddThemeConstantOverride("separation", 8);
        _dossierScroll.AddChild(_dossierBody);

        // Empty-board fallback card
        _emptyCard = Card(_dossierBody, 14, 14);
        var emptyInner = new VBoxContainer();
        emptyInner.AddThemeConstantOverride("separation", 6);
        _emptyCard.AddChild(emptyInner);
        _emptyTitle = Ui.Label(emptyInner, "No missions available", 22, Ui.Gold);
        _emptyBody = RosterUi.Text(emptyInner, "Check the phone again when new offers arrive.", 14, Ui.Muted);
        _emptyCard.Hide();

        var cards = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        cards.AddThemeConstantOverride("separation", 8);
        _dossierBody.AddChild(cards);
        _dossierCards = cards;

        BuildDossierHeaderCard(cards);
        BuildBriefingCard(cards);
        BuildIntelGrid(cards);
        BuildTransitCard(cards);

        // Pinned footer outside scroll so primary actions always stay inside the window.
        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", 12);
        right.AddChild(footer);

        _acceptHint = RosterUi.Text(footer, "", 12, Ui.Muted);
        _acceptHint.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _acceptHint.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        NegotiateButton = Ui.Button(footer, "Negotiate Terms");
        NegotiateButton.CustomMinimumSize = new Vector2(170, 40);
        NegotiateButton.AddThemeStyleboxOverride("normal", MakeBox(new Color("242e21"), Ui.Gold, 1, 14, 6));
        NegotiateButton.AddThemeStyleboxOverride("hover", MakeBox(new Color("323f2c"), Ui.Gold, 2, 14, 6));
        NegotiateButton.Pressed += () => { if (_viewedId is not null) NegotiateRequested?.Invoke(_viewedId); };

        AbandonButton = Ui.Button(footer, "Abandon Mission");
        AbandonButton.CustomMinimumSize = new Vector2(170, 40);
        AbandonButton.AddThemeStyleboxOverride("normal", MakeBox(new Color("2d1e1c"), DangerColor, 1, 14, 6));
        AbandonButton.AddThemeStyleboxOverride("hover", MakeBox(new Color("3f2723"), DangerColor, 2, 14, 6));
        AbandonButton.Pressed += () => AbandonRequested?.Invoke();
    }

    private void BuildDossierHeaderCard(Container parent)
    {
        _headerCard = Card(parent, 0, 0);
        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", 0);
        _headerCard.AddChild(split);

        _headerAccent = new ColorRect { CustomMinimumSize = new Vector2(5, 0), MouseFilter = MouseFilterEnum.Ignore };
        split.AddChild(_headerAccent);

        var pad = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pad.AddThemeConstantOverride("margin_left", 14);
        pad.AddThemeConstantOverride("margin_right", 14);
        pad.AddThemeConstantOverride("margin_top", 8);
        pad.AddThemeConstantOverride("margin_bottom", 8);
        split.AddChild(pad);

        var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 4);
        pad.AddChild(col);

        var metaRow = new HBoxContainer();
        metaRow.AddThemeConstantOverride("separation", 8);
        col.AddChild(metaRow);

        _status = Ui.Label(metaRow, "", 11, Ui.Muted);
        _status.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _status.ClipText = true;
        _kindBadge = Pill(metaRow, "", 11, Ui.Text, InsetFill, Ui.Line);
        _postedLabel = Ui.Label(metaRow, "", 11, Ui.Muted);

        MissionName = Ui.Label(col, "", 23, Ui.Gold);
        MissionName.ClipText = true;
        MissionName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

        var versusRow = new HFlowContainer();
        versusRow.AddThemeConstantOverride("h_separation", 8);
        versusRow.AddThemeConstantOverride("v_separation", 4);
        col.AddChild(versusRow);

        var empGroup = new HBoxContainer(); empGroup.AddThemeConstantOverride("separation", 8); versusRow.AddChild(empGroup);
        _employerEmblem = new FactionEmblem(34);
        empGroup.AddChild(_employerEmblem);
        _employerName = Ui.Label(empGroup, "", 14, Ui.Text);
        _employerStanding = Ui.Label(empGroup, "", 12, Ui.Muted);

        Ui.Label(versusRow, "vs.", 12, Ui.Muted);

        var oppGroup = new HBoxContainer(); oppGroup.AddThemeConstantOverride("separation", 8); versusRow.AddChild(oppGroup);
        _opponentEmblem = new FactionEmblem(34);
        oppGroup.AddChild(_opponentEmblem);
        _opponentName = Ui.Label(oppGroup, "", 14, Ui.Text);
        _opponentStanding = Ui.Label(oppGroup, "", 12, Ui.Muted);

        _stakesRow = new HFlowContainer();
        _stakesRow.AddThemeConstantOverride("h_separation", 10);
        _stakesRow.AddThemeConstantOverride("v_separation", 2);
        col.AddChild(_stakesRow);
    }

    private void BuildBriefingCard(Container parent)
    {
        var card = Card(parent, 14, 8);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 6);
        card.AddChild(col);

        _briefing = RosterUi.Text(col, "", 14, Ui.Text);

        var objBox = new PanelContainer();
        objBox.AddThemeStyleboxOverride("panel", MakeBox(InsetFill, Ui.Line, 1, 10, 6));
        col.AddChild(objBox);

        var objRow = new HBoxContainer();
        objRow.AddThemeConstantOverride("separation", 10);
        objBox.AddChild(objRow);

        var objTag = Ui.Label(objRow, "OBJECTIVE", 11, Ui.Gold);
        objTag.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        var objTextCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        objTextCol.AddThemeConstantOverride("separation", 2);
        objRow.AddChild(objTextCol);

        _objective = RosterUi.Text(objTextCol, "", 13, Ui.Text);
        _objectiveMeta = RosterUi.Text(objTextCol, "", 12, Ui.Muted);
    }

    private void BuildIntelGrid(Container parent)
    {
        _intelGrid = new BoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _intelGrid.AddThemeConstantOverride("separation", 8);
        parent.AddChild(_intelGrid);

        // Left: Compensation & Negotiation
        var compCard = Card(_intelGrid, 12, 9);
        compCard.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var comp = new VBoxContainer();
        comp.AddThemeConstantOverride("separation", 7);
        compCard.AddChild(comp);

        var compHead = new HBoxContainer();
        comp.AddChild(compHead);
        var compTitle = Ui.Label(compHead, "COMPENSATION PACKAGE", 11, Ui.Muted);
        compTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _totalValueLabel = Ui.Label(compHead, "", 11, Ui.Gold);

        var tiles = new HBoxContainer();
        tiles.AddThemeConstantOverride("separation", 6);
        comp.AddChild(tiles);

        (_paymentValue, _paymentSub) = MetricTile(tiles, "PAYMENT", PaymentColor);
        (_salvageValue, _salvageSub) = MetricTile(tiles, "SALVAGE", SalvageColor);
        (_insuranceValue, _insuranceSub) = MetricTile(tiles, "INSURANCE", InsuranceColor);

        _valueBar = new ValueSplitBar { CustomMinimumSize = new Vector2(0, 10) };
        comp.AddChild(_valueBar);

        _valueLegend = Ui.Label(comp, "", 11, Ui.Muted);
        _valueLegend.ClipText = true;

        _initialTermsLabel = RosterUi.Text(comp, "", 11, Ui.Muted);
        _initialTermsLabel.Hide();

        _dispositionLabel = RosterUi.Text(comp, "", 11, Ui.Muted);

        // Right: Expected Opposition & Planetary Conditions
        var intelCard = Card(_intelGrid, 12, 9);
        intelCard.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var intel = new VBoxContainer();
        intel.AddThemeConstantOverride("separation", 6);
        intelCard.AddChild(intel);

        var oppHead = new HBoxContainer();
        intel.AddChild(oppHead);
        var oppTitle = Ui.Label(oppHead, "EXPECTED OPPOSITION", 11, Ui.Muted);
        oppTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lanceBenchmark = Ui.Label(oppHead, "", 11, Ui.Muted);

        _oppositionList = new VBoxContainer();
        _oppositionList.AddThemeConstantOverride("separation", 4);
        intel.AddChild(_oppositionList);

        intel.AddChild(new ColorRect { Color = Ui.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });

        var worldHead = new HBoxContainer();
        worldHead.AddThemeConstantOverride("separation", 8);
        intel.AddChild(worldHead);
        var worldTitle = Ui.Label(worldHead, "BATTLEFIELD WORLD", 11, Ui.Muted);
        worldTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _biomeBadge = Pill(worldHead, "", 11, Ui.Text, InsetFill, Ui.Line);

        var climateRow = new HFlowContainer();
        climateRow.AddThemeConstantOverride("h_separation", 10);
        climateRow.AddThemeConstantOverride("v_separation", 2);
        intel.AddChild(climateRow);
        _climateHeat = Ui.Label(climateRow, "", 12, Ui.Text);
        _climateCooling = Ui.Label(climateRow, "", 12, Ui.Text);
        _worldOwner = Ui.Label(climateRow, "", 12, Ui.Muted);

        _biomeDescription = RosterUi.Text(intel, "", 12, Ui.Muted);
    }

    private void BuildTransitCard(Container parent)
    {
        var card = Card(parent, 12, 9);
        _transitSplit = new BoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _transitSplit.AddThemeConstantOverride("separation", 12);
        card.AddChild(_transitSplit);

        var radarFrame = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 1.25f,
            CustomMinimumSize = new Vector2(210, 134),
        };
        radarFrame.AddThemeStyleboxOverride("panel", MakeBox(new Color("0c130f"), new Color("2b4032"), 1, 2, 2));
        _transitSplit.AddChild(radarFrame);

        Radar = new SectorRadar { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        Radar.OfferPicked += SelectOfferById;
        radarFrame.AddChild(Radar);

        var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1f };
        info.AddThemeConstantOverride("separation", 5);
        _transitSplit.AddChild(info);

        Ui.Label(info, "SECTOR TRANSIT & SCHEDULE", 11, Ui.Muted);
        _locationValue = InfoRow(info, "LOCATION");
        _routeValue = InfoRow(info, "JUMP ROUTE");
        _travelValue = InfoRow(info, "TRAVEL");
        _deadlineValue = InfoRow(info, "DEADLINE");
        var legend = RosterUi.Text(info, "◆ DropShip  ·  ◎ Target  ·  ◇ Other offers (click to inspect)", 11, Ui.Muted);
        legend.SizeFlagsVertical = SizeFlags.ExpandFill;
        legend.VerticalAlignment = VerticalAlignment.Bottom;
    }

    private static (Label Value, Label Sub) MetricTile(Container parent, string heading, Color accent)
    {
        var box = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeStyleboxOverride("panel", MakeBox(InsetFill, Ui.Line, 1, 8, 6));
        parent.AddChild(box);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 1);
        box.AddChild(col);
        Ui.Label(col, heading, 10, Ui.Muted);
        var value = Ui.Label(col, "", 15, accent);
        value.ClipText = true;
        value.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var sub = Ui.Label(col, "", 10, Ui.Muted);
        sub.ClipText = true;
        sub.Hide();
        return (value, sub);
    }

    private static Label InfoRow(Container parent, string key)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        parent.AddChild(row);
        var keyLabel = Ui.Label(row, key, 11, Ui.Muted);
        keyLabel.CustomMinimumSize = new Vector2(82, 0);
        keyLabel.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        var value = RosterUi.Text(row, "", 13, Ui.Text);
        value.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return value;
    }

    private static PanelContainer Card(Container parent, int padH, int padV)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", MakeBox(CardFill, Ui.Line, 1, padH, padV));
        parent.AddChild(card);
        return card;
    }

    private static Label Pill(Container parent, string text, int fontSize, Color textColor, Color fill, Color border)
    {
        var label = Ui.Label(parent, text, fontSize, textColor);
        label.AddThemeStyleboxOverride("normal", MakeBox(fill, border, 1, 7, 2));
        return label;
    }

    internal static StyleBoxFlat MakeBox(Color fill, Color border, int width = 1, int padH = 10, int padV = 6)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(width);
        box.ContentMarginLeft = padH;
        box.ContentMarginRight = padH;
        box.ContentMarginTop = padV;
        box.ContentMarginBottom = padV;
        return box;
    }

    public void Open(Campaign campaign)
    {
        _campaign = campaign;
        var board = _board = campaign.Missions;
        _board.MarkOffersSeen();
        _kindFilter = null;
        _sort = MissionSort.Posted;
        SortPicker.Select(0);
        UpdateFilterButtonStates();
        _viewedId = board.SelectedMissionId ?? board.Available.FirstOrDefault()?.Id;
        _viewedOffer = null;
        Show();
        Refresh();
        (_missionButtons.FirstOrDefault(button => button.ButtonPressed) ?? CloseButton).CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Filters the available offers list by contract kind (null shows all kinds).</summary>
    public void SelectFilter(MissionKind? kind)
    {
        _kindFilter = kind;
        UpdateFilterButtonStates();
        if (_board is null) return;
        RebuildList();
        if (_viewedId is not null && _missionButtons.All(button => button.OfferId != _viewedId))
            _viewedId = _missionButtons.FirstOrDefault()?.OfferId ?? _board.Current?.Id ?? _board.Available.FirstOrDefault()?.Id;
        SyncSelectionButtons();
        ShowDetails();
    }

    /// <summary>Changes the display sort order of available offers.</summary>
    public void SelectSort(MissionSort sort)
    {
        _sort = sort;
        SortPicker.Select(SortPicker.GetItemIndex((int)sort));
        if (_board is null) return;
        RebuildList();
        ShowDetails();
    }

    private void UpdateFilterButtonStates()
    {
        _allFilterButton.SetPressedNoSignal(_kindFilter is null);
        foreach (var (kind, button) in _kindButtons)
            button.SetPressedNoSignal(_kindFilter == kind);
    }

    private void SelectOfferById(string offerId)
    {
        if (_board is null || _board.Find(offerId) is null) return;
        // If a filter hides the radar-picked offer, clear the filter so it appears in the list.
        if (_missionButtons.All(button => button.OfferId != offerId) && _kindFilter is not null)
        {
            _kindFilter = null;
            UpdateFilterButtonStates();
            RebuildList();
        }
        _viewedId = offerId;
        SyncSelectionButtons();
        ShowDetails();
    }

    /// <summary>Redraws the board; <paramref name="campaign"/> replaces the one shown, as a joined player's copy is replaced on each sync.</summary>
    public void Refresh(Campaign? campaign = null)
    {
        if (campaign is not null) { _campaign = campaign; _board = campaign.Missions; }
        var withdrawn = _viewedOffer is { } viewed && _board.Find(viewed.Id) is null ? viewed : null;

        // A withdrawn offer returns to the top of the list (clearing any filter that would hide it); an abandoned mission falls back to the oldest offer.
        if (withdrawn is not null)
        {
            if (_kindFilter is not null) { _kindFilter = null; UpdateFilterButtonStates(); }
            _viewedId = _board.Available.FirstOrDefault()?.Id ?? _board.Current?.Id;
        }
        else if (_viewedId is null || _board.Find(_viewedId) is null)
            _viewedId = _board.Current?.Id ?? _board.Available.FirstOrDefault()?.Id;

        var originName = StarChart.Instance[_campaign.MissionOrigin].Name;
        var locLine = _campaign.Travel.InOrbit ? $"IN ORBIT AT {originName.ToUpperInvariant()}" : $"IN TRANSIT TOWARD {originName.ToUpperInvariant()}";
        _headerContext.Text = $"HPG MERCENARY WIRE  ·  {DateText(_campaign.Date)}  ·  {locLine}";
        _offerCountBadge.Text = _board.Current is not null
            ? $"1 ACTIVE · {_board.Available.Count} AVAILABLE"
            : $"{_board.Available.Count} AVAILABLE";

        RebuildList();
        ShowDetails();
        Layout();
        if (withdrawn is not null) OfferWithdrawn?.Invoke(withdrawn);
    }

    private void RebuildList()
    {
        RosterUi.Clear(_index);
        _missionButtons.Clear();

        if (_board.Current is { } current)
        {
            Ui.Label(_index, "CURRENT MISSION", 11, Ui.Gold);
            AddOfferCard(current, isCurrent: true);
        }

        var filtered = OrderedAvailable().ToArray();
        var availHeading = _kindFilter is null
            ? $"AVAILABLE OFFERS ({_board.Available.Count})"
            : $"AVAILABLE OFFERS · {KindLabel(_kindFilter.Value).ToUpperInvariant()} ({filtered.Length} OF {_board.Available.Count})";
        Ui.Label(_index, availHeading, 11, Ui.Muted);

        foreach (var offer in filtered) AddOfferCard(offer, isCurrent: false);

        if (_board.Available.Count == 0)
            RosterUi.Text(_index, "No other offers available.", 13, Ui.Muted);
        else if (filtered.Length == 0)
        {
            RosterUi.Text(_index, "No offers match this filter.", 12, Ui.Muted);
            var clear = Ui.Button(_index, "Show all offers");
            clear.CustomMinimumSize = new Vector2(0, 30);
            clear.Pressed += () => SelectFilter(null);
        }
    }

    private IEnumerable<MissionOffer> OrderedAvailable()
    {
        var items = _kindFilter is { } kind ? _board.Available.Where(offer => offer.Kind == kind) : _board.Available;
        var companyTonnage = _campaign.Roster?.LanceTonnage ?? 0;
        return _sort switch
        {
            MissionSort.Payment => items.OrderByDescending(offer => EffectiveTerms(offer).Payment),
            MissionSort.Value => items.OrderByDescending(offer => EffectiveTerms(offer).Value),
            MissionSort.Travel => items.OrderBy(offer => _campaign.TravelDaysTo(offer.SystemId) ?? int.MaxValue),
            MissionSort.Threat => items.OrderBy(offer => PeakThreatLevel(offer, companyTonnage)),
            _ => items,
        };
    }

    private Mech.ContractTerms EffectiveTerms(MissionOffer offer) =>
        _board.Find(offer.Id) is { } found && found.Id == _board.SelectedMissionId
            ? Mech.ContractTerms.Of(found)
            : _board.NegotiationFor(offer.Id, _campaign.Reputation).Standing;

    private void AddOfferCard(MissionOffer offer, bool isCurrent)
    {
        var negotiation = isCurrent ? null : _board.NegotiationFor(offer.Id, _campaign.Reputation);
        var standing = negotiation?.Standing ?? Mech.ContractTerms.Of(offer);
        var travel = _campaign.TravelDaysTo(offer.SystemId);
        var companyTonnage = _campaign.Roster?.LanceTonnage ?? 0;
        var peakAdj = PeakThreatAdjective(offer, companyTonnage);
        var stateTag = isCurrent ? "ACTIVE" : negotiation?.Closed == true ? "CLOSED" : negotiation?.Open == true ? "NEGOTIATING" : null;

        var card = new MissionOfferCard(
            offer,
            standing,
            travel,
            peakAdj,
            stateTag,
            isCurrent,
            closed: negotiation?.Closed == true,
            selected: offer.Id == _viewedId);
        card.TooltipText = $"Posted {DateText(offer.Posted)}" + (isCurrent ? $" · Deadline {DateText(_board.Deadline!.Value)}"
            : offer.Expires is { } expires ? $" · Expires {DateText(expires)}" : "") + $"\n{offer.Employer.Name}{Standing(offer.Employer)} vs. {offer.Opponent.Name}{Standing(offer.Opponent)}"
            + $"\n{StarChart.Instance[offer.SystemId].Name} · {StarChart.Instance[offer.SystemId].BiomeText}"
            + $"\nTotal value {CBills(standing.Value)} · {TravelShort(travel)}";
        card.Pressed += () =>
        {
            _viewedId = offer.Id;
            SyncSelectionButtons();
            ShowDetails();
        };
        _index.AddChild(card);
        _missionButtons.Add(card);
    }

    private void SyncSelectionButtons()
    {
        foreach (var card in _missionButtons)
            card.SetSelectedState(card.OfferId == _viewedId);
    }

    private void ShowDetails()
    {
        var offer = _viewedId is null ? null : _board.Find(_viewedId);
        var isCurrent = offer is not null && offer.Id == _board.SelectedMissionId;
        _viewedOffer = isCurrent ? null : offer;
        var negotiation = offer is null || isCurrent ? null : _board.NegotiationFor(offer.Id, _campaign.Reputation);
        var closed = negotiation?.Closed == true;

        UpdateReputationStrip(offer);

        _status.Text = isCurrent ? "CURRENT MISSION · ACCEPTED" : closed ? "AVAILABLE OFFER · NEGOTIATIONS BROKEN OFF"
            : negotiation?.Open == true ? "AVAILABLE OFFER · NEGOTIATING" : "AVAILABLE OFFER";
        _status.AddThemeColorOverride("font_color", isCurrent ? Ui.Gold : closed ? DangerColor : negotiation?.Open == true ? PositiveColor : Ui.Muted);

        MissionName.Text = offer?.Name ?? "No missions available";
        _emptyCard.Visible = offer is null;
        _dossierCards.Visible = offer is not null;

        if (offer is null)
        {
            TermsText = "";
            Radar.Clear(_campaign);
        }
        else
        {
            var effective = negotiation?.Standing.ApplyTo(offer) ?? offer;
            var standing = Mech.ContractTerms.Of(effective);
            TermsText = Terms(effective, isCurrent)
                + (negotiation is { } shown && shown.Standing != shown.Initial ? $"\nINITIAL TERMS  {TermsLine(shown.Initial)}" : "");

            // Header banner
            _headerAccent.Color = isCurrent ? Ui.Gold : PartyColor(offer.Employer);
            var kindColor = KindColor(offer.Kind);
            _kindBadge.Text = offer.KindText.ToUpperInvariant();
            _kindBadge.AddThemeColorOverride("font_color", kindColor);
            _kindBadge.AddThemeStyleboxOverride("normal", MakeBox(new Color(kindColor, .14f), kindColor, 1, 7, 2));
            _postedLabel.Text = $"POSTED {DateText(offer.Posted)}";

            _employerEmblem.SetParty(offer.Employer);
            _employerName.Text = offer.Employer.Name;
            SetStandingLabel(_employerStanding, offer.Employer);

            _opponentEmblem.SetParty(offer.Opponent);
            _opponentName.Text = offer.Opponent.Name;
            SetStandingLabel(_opponentStanding, offer.Opponent);

            RebuildStakes(offer);

            // Briefing & objective
            _briefing.Text = offer.Briefing;
            _objective.Text = offer.Objective;
            var meta = offer.Kind switch
            {
                MissionKind.Patrol => $"Patrol profile: {PatrolText(offer)}",
                MissionKind.TakeAndHold => $"Operation profile: {TakeAndHoldText(offer)}",
                MissionKind.Raid => "Strike operation: engage and neutralize the defending force.",
                _ => "Defensive contract: hold the sector and defeat the attacking force.",
            };
            _objectiveMeta.Text = meta;

            // Compensation package
            _totalValueLabel.Text = $"Total value · {CBills(standing.Value)}";
            _paymentValue.Text = ShortCurrency(standing.Payment);
            _paymentSub.Text = negotiation is { Open: true } && standing.Payment != negotiation.Initial.Payment ? "Negotiated pay" : "Completion pay";
            _paymentSub.Show();
            _salvageValue.Text = $"{standing.SalvagePicks} {(standing.SalvagePicks == 1 ? "pick" : "picks")}";
            _salvageSub.Text = standing.SalvagePicks > 0 ? $"≈ {ShortCurrency(standing.SalvagePicks * NegotiationTuning.CBillsPerSalvagePick)}" : "No salvage rights";
            _salvageSub.Show();
            _insuranceValue.Text = ShortCurrency(standing.InsuranceLimit);
            _insuranceSub.Text = standing.InsuranceLimit > 0 ? "Max coverage" : "No coverage";
            _insuranceSub.Show();

            var salvageWorth = standing.SalvagePicks * NegotiationTuning.CBillsPerSalvagePick;
            _valueBar.SetValues(standing.Payment, salvageWorth, standing.InsuranceLimit);
            var (payPct, salPct, insPct) = RoundedShares(standing.Payment, salvageWorth, standing.InsuranceLimit);
            _valueLegend.Text = $"Pay {payPct}%  ·  Salvage {salPct}%  ·  Insurance {insPct}%";

            if (negotiation is { } neg && neg.Standing != neg.Initial)
            {
                var diff = neg.Standing.Value - neg.Initial.Value;
                var delta = diff == 0 ? "rebalanced" : diff > 0 ? $"+{CBills(diff)}" : $"−{CBills(-diff)}";
                _initialTermsLabel.Text = $"Initial: {TermsLine(neg.Initial)}  ({delta})";
                _initialTermsLabel.AddThemeColorOverride("font_color", diff >= 0 ? PositiveColor : DangerColor);
                _initialTermsLabel.Show();
            }
            else _initialTermsLabel.Hide();

            var disposition = negotiation is { Open: true } openNeg
                ? $"Employer patience: {openNeg.PatienceWord} ({openNeg.Rounds} {(openNeg.Rounds == 1 ? "proposal" : "proposals")})"
                : negotiation is { Closed: true } ? "Negotiations closed"
                : $"Opening disposition: {NegotiationTuning.PatienceWord(Negotiation.InitialPatienceFor(offer.Employer, _campaign.Reputation))}";
            _dispositionLabel.Text = $"{disposition}  ·  Abandonment penalty: None";

            // Opposition threat gauges
            var companyTonnage = _campaign.Roster?.LanceTonnage ?? 0;
            _lanceBenchmark.Text = companyTonnage > 0 ? $"vs. {companyTonnage} t in lances" : "No mechs in lances";
            _lanceBenchmark.AddThemeColorOverride("font_color", companyTonnage > 0 ? Ui.Muted : DangerColor);
            RosterUi.Clear(_oppositionList);
            foreach (var part in offer.OppositionParts)
            {
                var adj = RelativeStrength.Adjective(part.Tonnage, companyTonnage);
                var row = new ThreatRow(part.Name, adj);
                _oppositionList.AddChild(row);
                var details = OppositionDetails(offer, part.Name, _campaign.Roster);
                if (details.Length > 0) row.TooltipText = details;
            }

            if (_campaign.Roster?.Has(Specialty.Intel) == true)
                Ui.Label(_oppositionList, "Hover over a group for specialist intel", 11, Ui.Gold);

            // Planetary world & climate
            var system = StarChart.Instance[offer.SystemId];
            var biomeSpec = system.Biome is { } biome ? Biomes.Spec(biome) : null;
            var biomeColor = BiomeColor(system.Biome);
            _biomeBadge.Text = system.BiomeText.Length > 0 ? system.BiomeText.ToUpperInvariant() : "UNKNOWN BIOME";
            _biomeBadge.AddThemeColorOverride("font_color", biomeColor);
            _biomeBadge.AddThemeStyleboxOverride("normal", MakeBox(new Color(biomeColor, .14f), biomeColor, 1, 7, 2));
            if (biomeSpec is not null)
            {
                _climateHeat.Text = FormattableString.Invariant($"Ambient {(biomeSpec.Ambient > 0 ? "+" : "")}{biomeSpec.Ambient:0}");
                _climateHeat.AddThemeColorOverride("font_color", biomeSpec.Ambient >= 35 ? DangerColor : biomeSpec.Ambient <= -20 ? new Color("7dc4e0") : Ui.Text);
                _climateCooling.Text = $"Cooling {biomeSpec.EfficiencyText}";
                _climateCooling.AddThemeColorOverride("font_color", biomeSpec.CoolingEfficiency >= 1.1 ? PositiveColor : biomeSpec.CoolingEfficiency < .85 ? DangerColor : Ui.Text);
                _biomeDescription.Text = biomeSpec.Description;
            }
            else
            {
                _climateHeat.Text = "Climate data unavailable";
                _climateHeat.AddThemeColorOverride("font_color", Ui.Muted);
                _climateCooling.Text = "";
                _biomeDescription.Text = "";
            }
            _worldOwner.Text = system.OwnerText.Length > 0 ? $"Owner: {system.OwnerText}" : "Unclaimed system";

            // Transit & Schedule + Sector Radar
            var travel = _campaign.TravelDaysTo(offer.SystemId);
            var route = StarChart.Instance.Plot(_campaign.MissionOrigin, offer.SystemId);
            _locationValue.Text = system.OwnerText.Length > 0 ? $"{system.Name} ({system.OwnerText})" : system.Name;
            if (offer.SystemId == _campaign.MissionOrigin && _campaign.Travel.InOrbit)
                _routeValue.Text = "Current orbit · 0 jumps";
            else if (route is null && offer.SystemId != _campaign.MissionOrigin)
                _routeValue.Text = "No jump route available";
            else
            {
                var hops = route is null ? 0 : route.Length - 1;
                var chain = route is null ? system.Name : string.Join(" → ", route.Select(id => StarChart.Instance[id].Name));
                _routeValue.Text = hops <= 3 ? $"{chain} ({hops} {(hops == 1 ? "jump" : "jumps")})" : $"{StarChart.Instance[_campaign.MissionOrigin].Name} → … → {system.Name} ({hops} jumps)";
            }
            _travelValue.Text = travel switch
            {
                null => "Unreachable",
                0 => "In orbit · 0 C-bills transit",
                1 => $"1 day · est. {CBills(Campaign.TransitDailyCharge)} transit",
                int d => $"{d} days · est. {CBills(d * Campaign.TransitDailyCharge)} transit",
            };
            _travelValue.AddThemeColorOverride("font_color", travel is null ? DangerColor : travel == 0 ? PositiveColor : Ui.Text);

            var deadline = DeadlineText(offer, isCurrent);
            _deadlineValue.Text = deadline;
            _deadlineValue.AddThemeColorOverride("font_color", deadline == "Unreachable" ? DangerColor : Ui.Gold);

            Radar.Configure(_campaign, _board, offer, route);
        }

        // Actions & hints
        var held = _board.Current is not null;
        NegotiateButton.Visible = offer is not null && !isCurrent;
        NegotiateButton.Disabled = held || closed;
        NegotiateButton.TooltipText = held ? "Abandon the current mission before negotiating another offer." : closed ? "You walked away from this offer."
            : LeaderControls ? "Negotiate the payment, salvage and insurance, then accept the mission." : "Follow the leader's negotiation.";
        AbandonButton.Visible = isCurrent;
        AbandonButton.Disabled = !LeaderControls;
        AbandonButton.TooltipText = LeaderControls ? "" : "Only the leader abandons missions.";
        _acceptHint.Text = offer is null ? "New contracts arrive as days pass."
            : isCurrent ? "Mission accepted. You can continue browsing other offers."
            : held ? "Abandon your current mission before negotiating or accepting another offer."
            : closed ? "You walked away from this offer. It can no longer be accepted."
            : LeaderControls ? "Negotiate the terms to undertake this mission." : "Only the leader negotiates and accepts missions.";

        RosterUi.TrapFocus(this);
    }

    private void UpdateReputationStrip(MissionOffer? viewed)
    {
        foreach (var spec in Factions.All)
        {
            var chip = _standingChips[spec.Faction];
            var value = _campaign.Reputation.Value(spec.Faction);
            var tier = _campaign.Reputation.Tier(spec.Faction);
            var role = viewed is null ? StandingRole.None
                : viewed.Employer.Faction == spec.Faction ? StandingRole.Employer
                : viewed.Opponent.Faction == spec.Faction ? StandingRole.Opponent
                : StandingRole.None;
            chip.UpdateStanding($"{spec.Name} · {_campaign.Reputation.Text(spec.Faction)}", value, TierColor(tier), role);
        }
    }

    private void SetStandingLabel(Label label, Party party)
    {
        if (party.Faction is { } faction)
        {
            label.Text = $"({_campaign.Reputation.Text(faction)})";
            label.AddThemeColorOverride("font_color", TierColor(_campaign.Reputation.Tier(faction)));
            label.Show();
        }
        else label.Hide();
    }

    private void RebuildStakes(MissionOffer offer)
    {
        RosterUi.Clear(_stakesRow);
        var deltas = new Dictionary<Faction, int>();
        void Add(Faction? faction, int tenths) { if (faction is { } f && tenths != 0) deltas[f] = deltas.GetValueOrDefault(f) + tenths; }

        Add(offer.Employer.Faction, ReputationTuning.EmployerSuccess);
        Add(offer.Opponent.Faction, ReputationTuning.OpponentBase);
        Add(Faction.ComStar, ReputationTuning.ComStarSuccess);
        if (offer.Employer.Kind == PartyKind.Pirates)
        {
            Add(Faction.ComStar, ReputationTuning.ComStarPirateWork);
            Add(StarChart.Instance[offer.SystemId].Faction, ReputationTuning.OwnerPirateWork);
        }

        var prefix = offer.Employer.Kind == PartyKind.Pirates ? "PIRATE WORK STAKES" : "WIN STANDING";
        var head = Ui.Label(_stakesRow, prefix, 10, offer.Employer.Kind == PartyKind.Pirates ? DangerColor : Ui.Muted);
        head.TooltipText = "Base reputation change on a clean victory. Sparing enemy pilots improves opponent and ComStar standing; taking extra salvage lowers employer and ComStar standing.";
        head.MouseFilter = MouseFilterEnum.Pass;

        foreach (var (faction, tenths) in deltas)
        {
            if (tenths == 0) continue;
            var pts = tenths / (double)ReputationTuning.Scale;
            var sign = pts > 0 ? "+" : "−";
            var text = $"{sign}{Math.Abs(pts).ToString("0.#", CultureInfo.InvariantCulture)} {Factions.Spec(faction).ShortName}";
            var chip = Ui.Label(_stakesRow, text, 11, pts > 0 ? PositiveColor : DangerColor);
            chip.TooltipText = head.TooltipText;
            chip.MouseFilter = MouseFilterEnum.Pass;
        }
    }

    private static string TermsLine(ContractTerms terms) =>
        $"{CBills(terms.Payment)} · {terms.SalvagePicks} {(terms.SalvagePicks == 1 ? "pick" : "picks")} · insurance up to {CBills(terms.InsuranceLimit)}";

    private string Terms(MissionOffer offer, bool isCurrent)
    {
        var travel = _campaign.TravelDaysTo(offer.SystemId);
        var deadline = DeadlineText(offer, isCurrent);
        return ContractTerms(offer, Standing)
            + $"\nTRAVEL ESTIMATE  {travel switch { null => "Unreachable", 0 => "In orbit", 1 => "1 day", _ => $"{travel} days" }}"
            + $"\nDEADLINE  {deadline}\nEXPECTED OPPOSITION\n{OppositionLines(offer, _campaign.Roster?.LanceTonnage ?? 0)}\nABANDONMENT PENALTY  None";
    }

    /// <summary>The contract's fixed terms, shared by the mission board and the battle's Mission Details.
    /// <paramref name="standing"/> adds the company's reputation with each party, when a campaign is at hand.</summary>
    public static string ContractTerms(MissionOffer offer, Func<Party, string>? standing = null)
    {
        string Party(Party party) => party.Name + (standing?.Invoke(party) ?? "");
        return $"EMPLOYER  {Party(offer.Employer)}\nOPPONENT  {Party(offer.Opponent)}"
            + $"\nCONTRACT  {offer.KindText}" + (offer.Kind == MissionKind.Patrol ? $"\nPATROL  {PatrolText(offer)}" : "")
            + (offer.Kind == MissionKind.TakeAndHold ? $"\nTAKE AND HOLD  {TakeAndHoldText(offer)}" : "") + $"\nPOSTED  {DateText(offer.Posted)}\nPAYMENT  {CBills(offer.Payment)}\nSALVAGE  {offer.SalvagePicks} {(offer.SalvagePicks == 1 ? "pick" : "picks")}"
            + $"\nINSURANCE  Up to {CBills(offer.InsuranceLimit)}\nLOCATION  {StarChart.Instance[offer.SystemId].Name}"
            + $"\nBIOME  {StarChart.Instance[offer.SystemId].BiomeText}";
    }

    internal static string OppositionDetails(MissionOffer offer, string group, ForceRoster? roster) =>
        roster?.Has(Specialty.Intel) == true
            ? string.Join("\n", offer.OppositionGroups().Single(part => part.Key == group).Select(enemy => UnitCatalog.Spec(enemy.MechId).DisplayName))
            : "";

    /// <summary>Each part of the opposition and its relative strength against the company's tonnage in lances, one per line.
    /// The mechs, their pilots and their tonnage are not told.</summary>
    public static string OppositionLines(MissionOffer offer, int companyTonnage) =>
        string.Join("\n", OppositionStrengths(offer, companyTonnage).Select(text => $"  {text}"));

    /// <summary>"Garrison: easy", "Wave 1: trivial".</summary>
    public static IEnumerable<string> OppositionStrengths(MissionOffer offer, int companyTonnage) =>
        offer.OppositionParts.Select(part => $"{part.Name}: {RelativeStrength.Adjective(part.Tonnage, companyTonnage)}");

    /// <summary>"A garrison · 2 reinforcement waves".</summary>
    public static string TakeAndHoldText(MissionOffer offer) =>
        $"A garrison · {offer.ReinforcementWaves} reinforcement {(offer.ReinforcementWaves == 1 ? "wave" : "waves")}";

    /// <summary>"2 points + extraction · 3 enemy groups".</summary>
    public static string PatrolText(MissionOffer offer) =>
        $"{offer.PatrolPoints} {(offer.PatrolPoints == 1 ? "point" : "points")} + extraction · {offer.PatrolGroups} enemy {(offer.PatrolGroups == 1 ? "group" : "groups")}";

    /// <summary>" · Friendly +24" for a tracked faction; pirates and local forces hold no reputation.</summary>
    private string Standing(Party party) => party.Faction is { } faction ? $" · {_campaign.Reputation.Text(faction)}" : "";

    public static Color TierColor(ReputationTier tier) => tier switch
    {
        ReputationTier.Hated or ReputationTier.Hostile => new Color("e07a5a"),
        ReputationTier.Friendly or ReputationTier.Honored => new Color("8fc77e"),
        _ => Ui.Muted,
    };

    internal static Color FactionColor(Faction faction) => faction switch
    {
        Faction.Davion => new Color("d9a54c"),
        Faction.Kurita => new Color("cf5a52"),
        Faction.Liao => new Color("5db07a"),
        Faction.Marik => new Color("a378c7"),
        Faction.Steiner => new Color("5e94cf"),
        Faction.ComStar => new Color("c9d8e2"),
        _ => Ui.Muted,
    };

    /// <summary>Resource path of a tracked faction's emblem artwork under Assets/Factions/.</summary>
    public static string EmblemPath(Faction faction) => faction switch
    {
        Faction.Davion => "res://Assets/Factions/davion.png",
        Faction.Kurita => "res://Assets/Factions/kurita.png",
        Faction.Liao => "res://Assets/Factions/liao.png",
        Faction.Marik => "res://Assets/Factions/marik.png",
        Faction.Steiner => "res://Assets/Factions/steiner.png",
        Faction.ComStar => "res://Assets/Factions/comstar.png",
        _ => "res://Assets/Factions/local-forces.png",
    };

    /// <summary>Resource path of a contract party's emblem artwork (Great House, ComStar, pirates or local forces).</summary>
    public static string EmblemPath(Party party) => party.Faction is { } faction ? EmblemPath(faction)
        : party.Kind == PartyKind.Pirates ? "res://Assets/Factions/pirates.png" : "res://Assets/Factions/local-forces.png";

    internal static Color PartyColor(Party party) => party.Faction is { } faction ? FactionColor(faction)
        : party.Kind == PartyKind.Pirates ? new Color("d97c46") : new Color("8c9888");

    internal static Color KindColor(MissionKind kind) => kind switch
    {
        MissionKind.Raid => new Color("e08a58"),
        MissionKind.Defense => new Color("6aa8cc"),
        MissionKind.Patrol => new Color("79b885"),
        MissionKind.TakeAndHold => new Color("d9ba5c"),
        _ => Ui.Gold,
    };

    internal static string KindLabel(MissionKind kind) => kind switch
    {
        MissionKind.Raid => "Raid",
        MissionKind.Defense => "Defense",
        MissionKind.Patrol => "Patrol",
        MissionKind.TakeAndHold => "Take & Hold",
        _ => kind.ToString(),
    };

    internal static Color BiomeColor(Biome? biome) => biome switch
    {
        Biome.Arctic => new Color("7dc4e0"),
        Biome.Lunar => new Color("b3bcc4"),
        Biome.Highlands => new Color("9bb58e"),
        Biome.Desert => new Color("d9aa68"),
        Biome.Tropical => new Color("5db07a"),
        Biome.Grassland => new Color("98bf70"),
        Biome.Archipelago => new Color("69b5c4"),
        Biome.Volcanic => new Color("e07254"),
        Biome.Toxic => new Color("a8bf5a"),
        Biome.Valley => new Color("8fc77e"),
        _ => Ui.Muted,
    };

    internal static int ThreatLevel(string adjective) => adjective switch
    {
        "trivial" => 1,
        "easy" => 2,
        "manageable" => 3,
        "close fought" => 4,
        "challenging" => 5,
        "long shot" => 6,
        _ => 7,
    };

    internal static Color ThreatColor(string adjective) => ThreatLevel(adjective) switch
    {
        1 => new Color("7db882"),
        2 => new Color("8fc77e"),
        3 => new Color("b6c77a"),
        4 => new Color("d4b57a"),
        5 => new Color("e09658"),
        6 => new Color("e07254"),
        _ => new Color("d9534f"),
    };

    private static int PeakThreatLevel(MissionOffer offer, int companyTonnage) =>
        offer.OppositionParts.Select(part => ThreatLevel(RelativeStrength.Adjective(part.Tonnage, companyTonnage))).DefaultIfEmpty(1).Max();

    private static string PeakThreatAdjective(MissionOffer offer, int companyTonnage)
    {
        var best = "trivial";
        var level = 0;
        foreach (var part in offer.OppositionParts)
        {
            var adj = RelativeStrength.Adjective(part.Tonnage, companyTonnage);
            var rank = ThreatLevel(adj);
            if (rank > level) { level = rank; best = adj; }
        }
        return best;
    }

    internal static string CBills(long amount) => $"{amount.ToString("N0", CultureInfo.InvariantCulture)} C-bills";
    internal static string ShortCurrency(long amount) => $"₡ {amount.ToString("N0", CultureInfo.InvariantCulture)}";
    internal static string CompactCBills(long amount) => amount >= 1_000_000
        ? $"{(amount / 1_000_000.0).ToString("0.##", CultureInfo.InvariantCulture)}M ₡"
        : amount >= 1_000 ? $"{(amount / 1_000.0).ToString("0", CultureInfo.InvariantCulture)}k ₡"
        : $"{amount} ₡";
    private static (int A, int B, int C) RoundedShares(long a, long b, long c)
    {
        var total = a + b + c;
        if (total <= 0) return (0, 0, 0);
        // Largest-remainder rounding so the three shares always sum to 100%.
        double[] exact = [a * 100.0 / total, b * 100.0 / total, c * 100.0 / total];
        int[] floors = [(int)Math.Floor(exact[0]), (int)Math.Floor(exact[1]), (int)Math.Floor(exact[2])];
        var left = 100 - (floors[0] + floors[1] + floors[2]);
        foreach (var i in Enumerable.Range(0, 3).OrderByDescending(i => exact[i] - floors[i]).Take(left)) floors[i]++;
        return (floors[0], floors[1], floors[2]);
    }
    internal static string TravelShort(int? days) => days switch { null => "Unreachable", 0 => "In orbit", 1 => "1d", _ => $"{days}d" };
    /// <summary>The accepted mission's deadline, or the date an offer expires, which becomes its deadline, and the days left.</summary>
    private string DeadlineText(MissionOffer offer, bool isCurrent) => isCurrent ? DateText(_board.Deadline!.Value)
        : _campaign.DeadlineDays(offer) is { } days ? $"{DateText(offer.Expires!.Value)} · {days} {(days == 1 ? "day" : "days")} left" : "Unreachable";

    private static string DateText(DateOnly date) => date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();

    private void Layout()
    {
        if (_panel is null) return;
        var compact = Size.X < 1100 || Size.Y < 640;
        var marginX = compact ? 24f : 40f;
        var marginY = compact ? 20f : 36f;
        var width = Math.Min(1320f, Size.X - marginX);
        var height = Math.Min(820f, Size.Y - marginY);
        Ui.Place(_panel, (Size.X - width) / 2f, (Size.Y - height) / 2f, width, height);

        _reputationGrid.Columns = Size.X < 1060 ? 3 : 6;
        _leftPane.CustomMinimumSize = new Vector2(compact ? 255 : 372, 0);
        _intelGrid.Vertical = Size.X < 1000;
        _transitSplit.Vertical = Size.X < 980;
    }

    private enum StandingRole { None, Employer, Opponent }

    /// <summary>One tracked faction's compact standing card in the top diplomatic bar.</summary>
    private sealed partial class StandingChip : PanelContainer
    {
        public Label StandingLabel { get; }
        private readonly FactionSpec _spec;
        private readonly StandingGauge _gauge;

        public StandingChip(FactionSpec spec)
        {
            _spec = spec;
            SizeFlagsHorizontal = SizeFlags.ExpandFill;
            MouseFilter = MouseFilterEnum.Pass;
            AddThemeStyleboxOverride("panel", MakeBox(CardFill, Ui.Line, 1, 5, 4));

            var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            col.AddThemeConstantOverride("separation", 3);
            AddChild(col);

            var stripe = new ColorRect { Color = FactionColor(spec.Faction), CustomMinimumSize = new Vector2(0, 2), MouseFilter = MouseFilterEnum.Ignore };
            col.AddChild(stripe);

            var labelRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            labelRow.AddThemeConstantOverride("separation", 4);
            col.AddChild(labelRow);

            var emblem = new FactionEmblem(16);
            emblem.SetParty(Party.Of(spec.Faction));
            labelRow.AddChild(emblem);

            StandingLabel = Ui.Label(labelRow, "", 10, Ui.Muted);
            StandingLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            StandingLabel.ClipText = true;
            StandingLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            StandingLabel.MouseFilter = MouseFilterEnum.Pass;

            _gauge = new StandingGauge { CustomMinimumSize = new Vector2(0, 4), MouseFilter = MouseFilterEnum.Ignore };
            col.AddChild(_gauge);
        }

        public void UpdateStanding(string text, int value, Color tierColor, StandingRole role)
        {
            StandingLabel.Text = text;
            StandingLabel.AddThemeColorOverride("font_color", tierColor);
            var roleTip = role switch
            {
                StandingRole.Employer => "Employer on viewed offer.\n",
                StandingRole.Opponent => "Opponent on viewed offer.\n",
                _ => "",
            };
            TooltipText = StandingLabel.TooltipText = $"{roleTip}{text}\nStanding from −100 to +100. Successful, honorable work raises it.";
            _gauge.SetValue(value);

            var border = role switch
            {
                StandingRole.Employer => Ui.Gold,
                StandingRole.Opponent => DangerColor,
                _ => Ui.Line,
            };
            var fill = role switch
            {
                StandingRole.Employer => new Color("23271c"),
                StandingRole.Opponent => new Color("251b19"),
                _ => CardFill,
            };
            AddThemeStyleboxOverride("panel", MakeBox(fill, border, role == StandingRole.None ? 1 : 2, 5, 4));
        }
    }

    /// <summary>Slim −100..+100 centered bar for faction standing.</summary>
    private sealed partial class StandingGauge : Control
    {
        private int _value;
        public void SetValue(int value) { _value = Math.Clamp(value, -ReputationTuning.Limit, ReputationTuning.Limit); QueueRedraw(); }
        public override void _Draw()
        {
            var rect = new Rect2(Vector2.Zero, Size);
            DrawRect(rect, InsetFill);
            var mid = Size.X * .5f;
            if (_value != 0)
            {
                var share = Math.Abs(_value) / (float)ReputationTuning.Limit;
                var span = Math.Max(2f, mid * share);
                var bar = _value > 0 ? new Rect2(mid, 0, span, Size.Y) : new Rect2(mid - span, 0, span, Size.Y);
                DrawRect(bar, _value > 0 ? PositiveColor : DangerColor);
            }
            DrawLine(new Vector2(mid, 0), new Vector2(mid, Size.Y), new Color(Ui.Muted, .5f), 1f);
        }
    }

    /// <summary>Proportional stacked bar showing payment, salvage and insurance shares of total contract value.</summary>
    private sealed partial class ValueSplitBar : Control
    {
        private long _payment, _salvage, _insurance;
        public void SetValues(long payment, long salvage, long insurance)
        {
            _payment = Math.Max(0, payment);
            _salvage = Math.Max(0, salvage);
            _insurance = Math.Max(0, insurance);
            QueueRedraw();
        }
        public override void _Draw()
        {
            DrawRect(new Rect2(Vector2.Zero, Size), InsetFill);
            var total = _payment + _salvage + _insurance;
            if (total <= 0 || Size.X <= 0) return;
            var x = 0f;
            void Segment(long amount, Color color)
            {
                if (amount <= 0) return;
                var w = (float)(amount / (double)total) * Size.X;
                DrawRect(new Rect2(x, 0, w, Size.Y), color);
                if (x > 0.5f) DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), FrameFill, 1.5f);
                x += w;
            }
            Segment(_payment, PaymentColor);
            Segment(_salvage, SalvageColor);
            Segment(_insurance, InsuranceColor);
            DrawRect(new Rect2(Vector2.Zero, Size), Ui.Line, false, 1f);
        }
    }

    /// <summary>One opposition part's relative-strength row: part name, 7-pip segmented gauge and adjective.</summary>
    private sealed partial class ThreatRow : HBoxContainer
    {
        public ThreatRow(string partName, string adjective)
        {
            AddThemeConstantOverride("separation", 8);
            MouseFilter = MouseFilterEnum.Pass;
            TooltipText = "Relative strength compares this part's tonnage to your company's lances without revealing exact mechs or pilot skill.";

            var name = Ui.Label(this, partName, 12, Ui.Text);
            name.CustomMinimumSize = new Vector2(102, 0);
            name.ClipText = true;

            var bar = new ThreatBar(ThreatLevel(adjective), ThreatColor(adjective))
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(78, 12),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            AddChild(bar);

            var label = Ui.Label(this, adjective, 12, ThreatColor(adjective));
            label.CustomMinimumSize = new Vector2(88, 0);
            label.HorizontalAlignment = HorizontalAlignment.Right;
        }
    }

    private sealed partial class ThreatBar(int level, Color fill) : Control
    {
        private const int Segments = 7;
        public override void _Draw()
        {
            const float gap = 3f;
            var segW = (Size.X - gap * (Segments - 1)) / Segments;
            var h = Math.Min(8f, Size.Y);
            var y = (Size.Y - h) * .5f;
            for (var i = 0; i < Segments; i++)
            {
                var rect = new Rect2(i * (segW + gap), y, segW, h);
                DrawRect(rect, i < level ? fill : InsetFill);
                DrawRect(rect, i < level ? new Color(fill, .9f) : Ui.Line, false, 1f);
            }
        }
    }

    /// <summary>Faction emblem artwork from Assets/Factions/ with mipmapped scaling and a minimal fallback mark when unavailable.</summary>
    private sealed partial class FactionEmblem : Control
    {
        private readonly TextureRect _image;
        private Party? _party;
        public FactionEmblem(int size = 28)
        {
            CustomMinimumSize = new Vector2(size, size);
            SizeFlagsVertical = SizeFlags.ShrinkCenter;
            MouseFilter = MouseFilterEnum.Ignore;
            _image = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = TextureFilterEnum.LinearWithMipmaps,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            _image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(_image);
        }
        public void SetParty(Party party)
        {
            _party = party;
            _image.Texture = Ui.LoadTexture(EmblemPath(party));
            QueueRedraw();
        }
        public override void _Draw()
        {
            if (_party is null || _image.Texture is not null) return;
            var color = PartyColor(_party);
            DrawRect(new Rect2(1, 1, Size.X - 2, Size.Y - 2), new Color(color, .18f));
            DrawRect(new Rect2(1, 1, Size.X - 2, Size.Y - 2), new Color(color, .75f), false, 1f);
        }
    }

    /// <summary>Scannable mission dispatch card button in the left feed.</summary>
    public sealed partial class MissionOfferCard : Button
    {
        public string OfferId { get; }
        public string OfferTitle { get; }
        public string SidesText { get; }
        public string MetaText { get; }
        private readonly bool _isCurrent;
        private readonly bool _closed;
        private readonly Label _titleLabel;

        public MissionOfferCard(MissionOffer offer, Mech.ContractTerms standing, int? travelDays, string peakThreat,
            string? stateTag, bool isCurrent, bool closed, bool selected)
        {
            OfferId = offer.Id;
            OfferTitle = offer.Name;
            SidesText = $"{offer.Employer.ShortName} vs. {offer.Opponent.ShortName}";
            MetaText = $"{CompactCBills(standing.Payment)} · {standing.SalvagePicks}s · {TravelShort(travelDays)} · {peakThreat}";
            _isCurrent = isCurrent;
            _closed = closed;

            ToggleMode = true;
            ButtonPressed = selected;
            FocusMode = FocusModeEnum.All;
            CustomMinimumSize = new Vector2(0, 68);
            SizeFlagsHorizontal = SizeFlags.ExpandFill;

            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 8);
            row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            row.OffsetLeft = 4;
            row.OffsetRight = -8;
            row.OffsetTop = 5;
            row.OffsetBottom = -5;
            AddChild(row);

            var accent = new ColorRect
            {
                Color = isCurrent ? Ui.Gold : closed ? new Color("8c544b") : KindColor(offer.Kind),
                CustomMinimumSize = new Vector2(4, 0),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            row.AddChild(accent);

            var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            col.AddThemeConstantOverride("separation", 2);
            row.AddChild(col);

            // Top line: title + kind pill
            var topLine = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            topLine.AddThemeConstantOverride("separation", 6);
            col.AddChild(topLine);

            _titleLabel = Ui.Label(topLine, offer.Name, 13, closed ? Ui.Muted : selected || isCurrent ? Ui.Gold : Ui.Text);
            _titleLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _titleLabel.ClipText = true;
            _titleLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

            var kindTag = Ui.Label(topLine, KindLabel(offer.Kind).ToUpperInvariant(), 10, closed ? Ui.Muted : KindColor(offer.Kind));
            kindTag.SizeFlagsVertical = SizeFlags.ShrinkCenter;

            // Middle line: employer & opponent emblems + sides + status badge
            var midLine = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            midLine.AddThemeConstantOverride("separation", 5);
            col.AddChild(midLine);

            var empIcon = new FactionEmblem(16); empIcon.SetParty(offer.Employer); midLine.AddChild(empIcon);
            Ui.Label(midLine, offer.Employer.ShortName, 12, closed ? new Color(Ui.Muted, .75f) : Ui.Muted);
            Ui.Label(midLine, "vs.", 11, new Color(Ui.Muted, .7f));
            var oppIcon = new FactionEmblem(16); oppIcon.SetParty(offer.Opponent); midLine.AddChild(oppIcon);
            var oppShort = Ui.Label(midLine, offer.Opponent.ShortName, 12, closed ? new Color(Ui.Muted, .75f) : Ui.Muted);
            oppShort.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            oppShort.ClipText = true;
            oppShort.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

            if (stateTag is not null)
            {
                var badgeColor = isCurrent ? Ui.Gold : closed ? DangerColor : PositiveColor;
                var badge = Ui.Label(midLine, stateTag, 10, badgeColor);
                badge.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            }

            // Bottom line: pay · salvage · travel · threat
            var botLine = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            botLine.AddThemeConstantOverride("separation", 8);
            col.AddChild(botLine);

            Ui.Label(botLine, CompactCBills(standing.Payment), 11, closed ? Ui.Muted : PaymentColor);
            Ui.Label(botLine, $"{standing.SalvagePicks} {(standing.SalvagePicks == 1 ? "pick" : "picks")}", 11, closed ? Ui.Muted : SalvageColor);
            var travelLabel = Ui.Label(botLine, TravelShort(travelDays), 11, travelDays == 0 ? PositiveColor : travelDays is null ? DangerColor : Ui.Muted);
            travelLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var threatLabel = Ui.Label(botLine, peakThreat, 11, closed ? Ui.Muted : ThreatColor(peakThreat));
            threatLabel.HorizontalAlignment = HorizontalAlignment.Right;

            ApplyStyles(selected);
        }

        public void SetSelectedState(bool selected)
        {
            SetPressedNoSignal(selected);
            _titleLabel.AddThemeColorOverride("font_color", _closed ? Ui.Muted : selected || _isCurrent ? Ui.Gold : Ui.Text);
            ApplyStyles(selected);
        }

        private void ApplyStyles(bool selected)
        {
            var normalBg = _isCurrent ? new Color("292619") : _closed ? new Color("151714") : new Color("19201a");
            var normalBorder = _isCurrent ? new Color("9d8753") : _closed ? new Color("3a2d2a") : Ui.Line;
            var pressedBg = _isCurrent ? new Color("35311f") : new Color("2a3324");
            AddThemeStyleboxOverride("normal", MakeBox(normalBg, normalBorder, 1, 0, 0));
            AddThemeStyleboxOverride("hover", MakeBox(new Color("262f23"), Ui.Gold, 1, 0, 0));
            AddThemeStyleboxOverride("pressed", MakeBox(pressedBg, Ui.Gold, 2, 0, 0));
            AddThemeStyleboxOverride("focus", MakeBox(selected ? pressedBg : normalBg, Ui.Gold, 2, 0, 0));
        }
    }

    /// <summary>Interactive phosphor-style local star sector radar showing the DropShip, jump network, plotted transit route,
    /// and clickable pins for every mission offer on the board.</summary>
    public sealed partial class SectorRadar : Control
    {
        public event Action<string>? OfferPicked;
        public IReadOnlyList<string> PlottedOfferIds => _pins.Select(pin => pin.OfferId).ToArray();

        private readonly List<(string OfferId, string Name, string SystemId, Vector2 Pos)> _pins = [];
        private StarChart _chart = StarChart.Instance;
        private string _originId = "";
        private string? _transitFromId;
        private string? _targetId;
        private string? _viewedOfferId;
        private string[]? _route;
        private string[] _neighborhood = [];
        private readonly List<(string SystemId, string OfferId, string OfferName)> _offerSystems = [];
        private string? _hoveredOfferId;
        private Vector2 _min, _max;

        /// <summary>The global position of an offer's radar pin, or null when not plotted.</summary>
        public Vector2? PinGlobalPosition(string offerId)
        {
            foreach (var pin in _pins)
                if (pin.OfferId == offerId) return GlobalPosition + pin.Pos;
            var match = _offerSystems.FirstOrDefault(item => item.OfferId == offerId);
            return string.IsNullOrEmpty(match.SystemId) ? null : GlobalPosition + Project(match.SystemId);
        }

        public SectorRadar()
        {
            ClipContents = true;
            MouseFilter = MouseFilterEnum.Stop;
            Resized += QueueRedraw;
            MouseExited += () => { if (_hoveredOfferId is not null) { _hoveredOfferId = null; TooltipText = ""; QueueRedraw(); } };
        }

        public void Clear(Campaign campaign)
        {
            _chart = StarChart.Instance;
            _originId = campaign.MissionOrigin;
            _transitFromId = campaign.Travel.InOrbit ? null : campaign.Travel.OrbitSystemId;
            _targetId = null;
            _viewedOfferId = null;
            _route = null;
            _offerSystems.Clear();
            _neighborhood = [.. _chart.WithinJumps(_originId, 2)];
            ComputeBounds();
            QueueRedraw();
        }

        public void Configure(Campaign campaign, MissionBoard board, MissionOffer viewed, string[]? route)
        {
            _chart = StarChart.Instance;
            _originId = campaign.MissionOrigin;
            _transitFromId = campaign.Travel.InOrbit ? null : campaign.Travel.OrbitSystemId;
            _targetId = viewed.SystemId;
            _viewedOfferId = viewed.Id;
            _route = route;
            _offerSystems.Clear();
            if (board.Current is { } current) _offerSystems.Add((current.SystemId, current.Id, current.Name));
            foreach (var offer in board.Available) _offerSystems.Add((offer.SystemId, offer.Id, offer.Name));

            var area = new HashSet<string>(_chart.WithinJumps(_originId, MissionTuning.LocationJumps), StringComparer.Ordinal) { _originId, viewed.SystemId };
            if (_transitFromId is not null) area.Add(_transitFromId);
            if (route is not null) foreach (var id in route) area.Add(id);
            foreach (var item in _offerSystems) area.Add(item.SystemId);
            _neighborhood = [.. area];
            ComputeBounds();
            QueueRedraw();
        }

        private void ComputeBounds()
        {
            var points = new List<Vector2> { Coord(_originId) };
            if (_transitFromId is not null) points.Add(Coord(_transitFromId));
            if (_targetId is not null) points.Add(Coord(_targetId));
            if (_route is not null) foreach (var id in _route) points.Add(Coord(id));
            foreach (var item in _offerSystems) points.Add(Coord(item.SystemId));
            if (points.Count == 1)
                foreach (var id in _neighborhood) points.Add(Coord(id));

            var minX = points.Min(p => p.X); var maxX = points.Max(p => p.X);
            var minY = points.Min(p => p.Y); var maxY = points.Max(p => p.Y);
            var spanX = Math.Max(36f, maxX - minX);
            var spanY = Math.Max(28f, maxY - minY);
            var padX = spanX * .22f;
            var padY = spanY * .26f;
            _min = new Vector2((minX + maxX) * .5f - spanX * .5f - padX, (minY + maxY) * .5f - spanY * .5f - padY);
            _max = new Vector2((minX + maxX) * .5f + spanX * .5f + padX, (minY + maxY) * .5f + spanY * .5f + padY);
        }

        private Vector2 Coord(string id) { var s = _chart[id]; return new Vector2((float)s.X, (float)s.Y); }

        private Vector2 Project(string id) => ProjectCoord(Coord(id));

        private Vector2 ProjectCoord(Vector2 p)
        {
            var spanX = Math.Max(1f, _max.X - _min.X);
            var spanY = Math.Max(1f, _max.Y - _min.Y);
            const float margin = 14f;
            var usableW = Math.Max(1f, Size.X - margin * 2);
            var usableH = Math.Max(1f, Size.Y - margin * 2);
            var scale = Math.Min(usableW / spanX, usableH / spanY);
            var cx = (_min.X + _max.X) * .5f;
            var cy = (_min.Y + _max.Y) * .5f;
            return new Vector2(Size.X * .5f + (p.X - cx) * scale, Size.Y * .5f + (p.Y - cy) * scale);
        }

        public override void _Draw()
        {
            _pins.Clear();
            if (Size.X < 10 || Size.Y < 10 || string.IsNullOrEmpty(_originId)) return;

            var bg = new Color("0c130f");
            DrawRect(new Rect2(Vector2.Zero, Size), bg);

            var originPt = Project(_originId);
            var gridColor = new Color("203528");

            // Subtle phosphor range rings centered on the DropShip (clipped neatly inside radar frame)
            var ringBase = Math.Min(Size.X, Size.Y) * .36f;
            for (var r = 1; r <= 4; r++)
                DrawArc(originPt, ringBase * r, 0, Mathf.Tau, 48, new Color(gridColor, .5f), 1f);
            DrawLine(new Vector2(originPt.X, 0), new Vector2(originPt.X, Size.Y), new Color(gridColor, .32f), 1f);
            DrawLine(new Vector2(0, originPt.Y), new Vector2(Size.X, originPt.Y), new Color(gridColor, .32f), 1f);

            // Gather every star system visible inside the radar viewport so wide viewports show a rich surrounding starfield.
            var visibleSystems = new List<(string Id, Vector2 Pos)>();
            foreach (var sys in _chart.Systems)
            {
                var p = ProjectCoord(new Vector2((float)sys.X, (float)sys.Y));
                if (p.X >= -6 && p.X <= Size.X + 6 && p.Y >= -6 && p.Y <= Size.Y + 6)
                    visibleSystems.Add((sys.Id, p));
            }

            // Faint jump links between visible nearby systems (<= 30 LY)
            var linkColor = new Color("1b2f23");
            if (visibleSystems.Count <= 180)
            {
                for (var i = 0; i < visibleSystems.Count; i++)
                {
                    var (a, pa) = visibleSystems[i];
                    for (var j = i + 1; j < visibleSystems.Count; j++)
                    {
                        var (b, pb) = visibleSystems[j];
                        if (_chart.Distance(a, b) <= StarChart.MaximumJump + 1e-6)
                            DrawLine(pa, pb, linkColor, 1f);
                    }
                }
            }

            // Visible star dots tinted by faction
            var neighborhoodSet = new HashSet<string>(_neighborhood, StringComparer.Ordinal);
            foreach (var (id, p) in visibleSystems)
            {
                if (p.X < 3 || p.X > Size.X - 3 || p.Y < 3 || p.Y > Size.Y - 3) continue;
                var inReach = neighborhoodSet.Contains(id);
                var alpha = inReach ? .65f : .28f;
                var color = _chart[id].Faction is { } f ? new Color(FactionColor(f), alpha) : new Color(Ui.Muted, alpha * .6f);
                DrawCircle(p, inReach ? 2.4f : 1.7f, color);
            }

            // Other board offer markers (clickable hollow diamonds)
            foreach (var group in _offerSystems.GroupBy(item => item.SystemId, StringComparer.Ordinal))
            {
                var pos = Project(group.Key);
                var first = group.First();
                _pins.Add((first.OfferId, first.OfferName, group.Key, pos));
                if (group.Key == _targetId) continue;
                var hovered = group.Any(item => item.OfferId == _hoveredOfferId);
                var color = hovered ? Ui.Gold : new Color("a3ba94");
                DrawDiamond(pos, hovered ? 6f : 4.5f, color, filled: false);
            }

            // In-transit incoming leg if mid-jump
            if (_transitFromId is not null)
            {
                var fromPt = Project(_transitFromId);
                DrawLine(fromPt, originPt, new Color("5fc2a0"), 1.6f);
                DrawCircle(fromPt, 3f, new Color("5fc2a0"));
            }

            // Plotted route to target system
            var font = ThemeDB.FallbackFont;
            if (_targetId is not null && _targetId != _originId)
            {
                if (_route is { Length: >= 2 })
                {
                    for (var i = 0; i < _route.Length - 1; i++)
                    {
                        var a = Project(_route[i]);
                        var b = Project(_route[i + 1]);
                        DrawLine(a, b, new Color(Ui.Gold, .9f), 2.2f);
                        if (_route.Length <= 5 && a.DistanceTo(b) > 22)
                        {
                            var mid = (a + b) * .5f;
                            var days = _chart.JumpDays(_route[i], _route[i + 1]);
                            DrawTag(font, mid + new Vector2(0, -8), $"{days}d", new Color(Ui.Gold, .92f), 10, center: true);
                        }
                    }
                    for (var i = 1; i < _route.Length - 1; i++)
                        DrawCircle(Project(_route[i]), 3.8f, Ui.Gold);
                }
                else
                {
                    DrawLine(originPt, Project(_targetId), new Color(DangerColor, .65f), 1.5f);
                }
            }

            // DropShip origin marker + target reticle with non-overlapping smart label offsets
            var targetPt = _targetId is not null ? Project(_targetId) : originPt;
            var dir = _targetId is not null && _targetId != _originId ? (targetPt - originPt).Normalized() : Vector2.Right;
            DrawDiamond(originPt, 5.5f, Ui.Gold, filled: true);
            DrawTag(font, originPt + new Vector2(dir.X >= 0 ? -10 : 10, dir.Y >= 0 ? -12 : 12), _chart[_originId].Name, Ui.Gold, 11, alignRight: dir.X >= 0);

            if (_targetId is not null)
            {
                var reticle = _route is null && _targetId != _originId ? DangerColor : PositiveColor;
                DrawArc(targetPt, 9f, 0, Mathf.Tau, 24, reticle, 1.6f);
                DrawCircle(targetPt, 3.4f, reticle);
                if (_targetId != _originId)
                    DrawTag(font, targetPt + new Vector2(dir.X >= 0 ? 12 : -12, dir.Y >= 0 ? 12 : -12), _chart[_targetId].Name, Ui.Text, 11, alignRight: dir.X < 0);
            }

            // Subtle corner framing ticks
            var tick = new Color("476853");
            const float len = 8f;
            DrawLine(new Vector2(3, 3), new Vector2(3 + len, 3), tick, 1.2f);
            DrawLine(new Vector2(3, 3), new Vector2(3, 3 + len), tick, 1.2f);
            DrawLine(new Vector2(Size.X - 3, 3), new Vector2(Size.X - 3 - len, 3), tick, 1.2f);
            DrawLine(new Vector2(Size.X - 3, 3), new Vector2(Size.X - 3, 3 + len), tick, 1.2f);
            DrawLine(new Vector2(3, Size.Y - 3), new Vector2(3 + len, Size.Y - 3), tick, 1.2f);
            DrawLine(new Vector2(3, Size.Y - 3), new Vector2(3, Size.Y - 3 - len), tick, 1.2f);
            DrawLine(new Vector2(Size.X - 3, Size.Y - 3), new Vector2(Size.X - 3 - len, Size.Y - 3), tick, 1.2f);
            DrawLine(new Vector2(Size.X - 3, Size.Y - 3), new Vector2(Size.X - 3, Size.Y - 3 - len), tick, 1.2f);
        }

        private void DrawDiamond(Vector2 c, float r, Color color, bool filled)
        {
            Vector2[] pts = [c + new Vector2(0, -r), c + new Vector2(r, 0), c + new Vector2(0, r), c + new Vector2(-r, 0)];
            if (filled) DrawPolygon(pts, [color]);
            else DrawPolyline([pts[0], pts[1], pts[2], pts[3], pts[0]], color, 1.4f);
        }

        private void DrawTag(Font font, Vector2 anchor, string text, Color color, int size, bool alignRight = false, bool center = false)
        {
            var dim = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
            var x = center ? anchor.X - dim.X * .5f : alignRight ? anchor.X - dim.X : anchor.X;
            x = Math.Clamp(x, 6f, Math.Max(6f, Size.X - dim.X - 6f));
            var y = Math.Clamp(anchor.Y, size + 3f, Size.Y - 5f);
            DrawRect(new Rect2(x - 3, y - size, dim.X + 6, size + 4), new Color("0c130f", .82f));
            DrawString(font, new Vector2(x, y), text, HorizontalAlignment.Left, -1, size, color);
        }

        private (string OfferId, string Name, string SystemId, Vector2 Pos)? HitPin(Vector2 at)
        {
            (string OfferId, string Name, string SystemId, Vector2 Pos)? best = null;
            var bestDist = 14f;
            foreach (var pin in _pins)
            {
                var d = pin.Pos.DistanceTo(at);
                if (d < bestDist) { bestDist = d; best = pin; }
            }
            return best;
        }

        public override void _GuiInput(InputEvent @event)
        {
            if (@event is InputEventMouseMotion motion)
            {
                var hit = HitPin(motion.Position);
                var next = hit?.OfferId;
                if (next != _hoveredOfferId)
                {
                    _hoveredOfferId = next;
                    TooltipText = hit is { } h ? $"{h.Name} · {_chart[h.SystemId].Name}\nClick to inspect offer" : "";
                    QueueRedraw();
                }
            }
            else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
            {
                if (HitPin(click.Position) is { } hit)
                {
                    // Cycle offers if multiple offers share the same star system.
                    var atSystem = _offerSystems.Where(item => item.SystemId == hit.SystemId).Select(item => item.OfferId).ToArray();
                    var chosen = hit.OfferId;
                    if (atSystem.Length > 1 && hit.SystemId == _targetId)
                    {
                        var idx = Array.IndexOf(atSystem, _viewedOfferId);
                        chosen = atSystem[(idx + 1) % atSystem.Length];
                    }
                    OfferPicked?.Invoke(chosen);
                    AcceptEvent();
                }
            }
        }
    }
}
