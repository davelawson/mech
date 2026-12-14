using Godot;
using System.Globalization;

namespace Mech;

/// <summary>A negotiable term of a contract, in the order the negotiation panel lists them.</summary>
public enum NegotiationTerm { Payment, Salvage, Insurance }

/// <summary>Live HPG contract negotiation console (docs/negotiation.md), over the mission board. Interactive term cards with
/// value-neutral trade helpers and proportional package visualizers sit beside an employer liaison console showing patience,
/// acceptance and cost strictly in bands (never as numbers), an animated HPG carrier scope, and a session round ledger. Only
/// the leader acts; joined players follow read-only.</summary>
public partial class NegotiationPanel : Control
{
    public event Action? Closed;
    public event Action<string, ContractTerms>? ProposeRequested;
    public event Action<string>? WalkAwayRequested;
    public event Action<string>? AcceptRequested;

    /// <summary>Only the leader negotiates; the other players follow the negotiation.</summary>
    public bool LeaderControls { get; set; } = true;
    public Button CloseButton { get; private set; } = null!;
    public Button ResetButton { get; private set; } = null!;
    public Button ProposeButton { get; private set; } = null!;
    public Button WalkAwayButton { get; private set; } = null!;
    public Button AcceptButton { get; private set; } = null!;
    public Label Heading { get; private set; } = null!;
    /// <summary>Each term's fine-step lower and raise buttons (Shift steps C-bill terms by 100,000).</summary>
    public IReadOnlyDictionary<NegotiationTerm, (Button Lower, Button Raise)> Steppers => _steppers;
    /// <summary>Large-step buttons (±100k C-bills, or ±2 salvage picks = ±100k value).</summary>
    public IReadOnlyDictionary<NegotiationTerm, (Button Lower, Button Raise)> LargeSteppers => _largeSteppers;
    /// <summary>Value-neutral restructuring shortcuts (always P-D ≤ 0, Certain acceptance).</summary>
    public Button TradePayToSalvageButton { get; private set; } = null!;
    public Button TradeSalvageToPayButton { get; private set; } = null!;
    public Button TradeInsuranceToPayButton { get; private set; } = null!;
    public Button TradePayToInsuranceButton { get; private set; } = null!;

    /// <summary>The terms the leader is about to propose.</summary>
    public ContractTerms Proposal { get; private set; } = new(0, 0, 0);
    public string? OfferId => _negotiation?.Offer.Id;
    public string PatienceText => _patience.Text;
    public string LastResultText => _lastResult.Text;
    public string AcceptanceText => $"Acceptance  {_acceptanceWord.Text}";
    public string CostText => $"Patience cost  {_costWord.Text}";
    public string HintText => _hint.Text;
    public string LiaisonQuoteText => _liaisonQuote.Text;
    public string ClassificationText => _classificationPill.Text;
    public IReadOnlyList<string> LedgerLines => _ledgerTexts;
    /// <summary>A term's canonical row text: name, initial, standing, proposed, and proposed change.</summary>
    public string[] Row(NegotiationTerm term) => [.. _rowValues[term]];

    private readonly Dictionary<NegotiationTerm, (Button Lower, Button Raise)> _steppers = [];
    private readonly Dictionary<NegotiationTerm, (Button Lower, Button Raise)> _largeSteppers = [];
    private readonly Dictionary<NegotiationTerm, TermCard> _termCards = [];
    private readonly Dictionary<NegotiationTerm, string[]> _rowValues = [];
    private readonly Dictionary<string, List<RoundRecord>> _history = new(StringComparer.Ordinal);
    private readonly List<string> _ledgerTexts = [];

    private Negotiation? _negotiation;
    private bool _readRoom, _lastWord, _counteroffer;
    private bool _held;
    private bool _compact;

    // Session round tracking & visual feedback
    private (string OfferId, int Rounds, ContractTerms Standing, ContractTerms Proposed)? _pendingProposal;
    private (string OfferId, int Rounds, ContractTerms Standing)? _lastObserved;
    private float _resultFlashTimer;
    private Color _resultFlashColor = Colors.Transparent;

    // Shell & Header
    private PanelContainer _panel = null!;
    private VBoxContainer _body = null!;
    private ColorRect _headerAccent = null!;
    private Label _channelPill = null!;
    private Label _kindBadge = null!;
    private Label _systemLabel = null!;
    private PartyEmblem _headerEmployerEmblem = null!;
    private Label _headerEmployerName = null!;
    private Label _headerEmployerStanding = null!;
    private PartyEmblem _headerOpponentEmblem = null!;
    private Label _headerOpponentName = null!;
    private HBoxContainer _columns = null!;

    // Left Column (Workbench)
    private VBoxContainer _leftCol = null!;
    private Label _valueInitLabel = null!;
    private Label _valueStandLabel = null!;
    private Label _valuePropLabel = null!;
    private Label _valueDeltaBadge = null!;
    private DualPackageBar _packageBar = null!;

    // Right Column (Employer Liaison & Risk Console)
    private VBoxContainer _rightCol = null!;
    private PanelContainer _liaisonCard = null!;
    private ColorRect _liaisonStripe = null!;
    private PartyEmblem _liaisonEmblem = null!;
    private Label _liaisonName = null!;
    private Label _liaisonStanding = null!;
    private HpgSignalScope _signalScope = null!;
    private Label _channelStatusDot = null!;
    private Label _patience = null!;
    private BandMeter _patienceMeter = null!;
    private Label _rounds = null!;
    private Label _liaisonQuote = null!;

    private PanelContainer _assessmentCard = null!;
    private Label _classificationPill = null!;
    private Label _acceptanceWord = null!;
    private BandMeter _acceptanceMeter = null!;
    private Label _costWord = null!;
    private BandMeter _costMeter = null!;
    private PanelContainer _exhaustWarning = null!;

    private PanelContainer _ledgerCard = null!;
    private Label _netGainBadge = null!;
    private Label _lastResult = null!;
    private VBoxContainer _ledgerList = null!;

    // Footer
    private Label _hint = null!;

    // Palette matching MissionsPanel's HPG mercenary terminal
    private static readonly Color FrameFill = new("1b2019");
    private static readonly Color CardFill = new("151b16");
    private static readonly Color InsetFill = new("101511");
    private static readonly Color PaymentColor = new("d9b86c");
    private static readonly Color SalvageColor = new("6eb896");
    private static readonly Color InsuranceColor = new("6c9cc4");
    private static readonly Color PositiveColor = new("8fc77e");
    private static readonly Color VibrantPositive = new("7cd492");
    private static readonly Color WarmAmber = new("e0a358");
    private static readonly Color DangerColor = new("e07a5a");
    private static readonly Color CriticalColor = new("d9534f");

    private sealed record RoundRecord(int Round, ContractTerms Before, ContractTerms? Proposed, NegotiationResult Result);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0, 0, 0, .68f), MouseFilter = MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);

        _panel = new PanelContainer();
        _panel.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(FrameFill, Ui.Gold, 2, 14, 10));
        AddChild(_panel);

        _body = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        _body.AddThemeConstantOverride("separation", 8);
        _panel.AddChild(_body);

        BuildHeader(_body);

        _columns = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        _columns.AddThemeConstantOverride("separation", 12);
        _body.AddChild(_columns);

        BuildWorkbenchColumn(_columns);
        BuildLiaisonColumn(_columns);
        BuildFooter(_body);

        _panel.MinimumSizeChanged += () => Callable.From(Layout).CallDeferred();
        Resized += Layout;
        Layout();
        Hide();
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _signalScope.Advance((float)delta);

        if (_resultFlashTimer <= 0f) return;
        _resultFlashTimer = Math.Max(0f, _resultFlashTimer - (float)delta);
        var strength = _resultFlashTimer / 0.7f;
        var border = Ui.Line.Lerp(_resultFlashColor, strength * 0.9f);
        var bg = CardFill.Lerp(_resultFlashColor, strength * 0.14f);
        _ledgerCard.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(bg, border, strength > 0.15f ? 2 : 1, 10, 7));
    }

    private void BuildHeader(Container parent)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(CardFill, Ui.Line, 1, 0, 0));
        parent.AddChild(card);

        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", 0);
        card.AddChild(split);

        _headerAccent = new ColorRect { Color = Ui.Gold, CustomMinimumSize = new Vector2(5, 0), MouseFilter = MouseFilterEnum.Ignore };
        split.AddChild(_headerAccent);

        var pad = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pad.AddThemeConstantOverride("margin_left", 12);
        pad.AddThemeConstantOverride("margin_right", 10);
        pad.AddThemeConstantOverride("margin_top", 6);
        pad.AddThemeConstantOverride("margin_bottom", 6);
        split.AddChild(pad);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        pad.AddChild(row);

        var titles = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        titles.AddThemeConstantOverride("separation", 3);
        row.AddChild(titles);

        var metaRow = new HBoxContainer();
        metaRow.AddThemeConstantOverride("separation", 8);
        titles.AddChild(metaRow);

        Ui.Label(metaRow, "HPG CONTRACT NEGOTIATION", 10, Ui.Muted);
        _channelPill = Pill(metaRow, "LIVE CHANNEL", 10, VibrantPositive, InsetFill, new Color(VibrantPositive, .6f));
        _kindBadge = Pill(metaRow, "", 10, Ui.Text, InsetFill, Ui.Line);
        _systemLabel = Ui.Label(metaRow, "", 11, Ui.Muted);
        _systemLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _systemLabel.ClipText = true;

        var titleRow = new HBoxContainer();
        titleRow.AddThemeConstantOverride("separation", 10);
        titles.AddChild(titleRow);

        Heading = Ui.Label(titleRow, "", 20, Ui.Gold);
        Heading.ClipText = true;
        Heading.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        Heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Heading.SizeFlagsStretchRatio = 1.4f;

        var parties = new HBoxContainer();
        parties.AddThemeConstantOverride("separation", 6);
        parties.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        titleRow.AddChild(parties);

        _headerEmployerEmblem = new PartyEmblem(20);
        parties.AddChild(_headerEmployerEmblem);
        _headerEmployerName = Ui.Label(parties, "", 12, Ui.Text);
        _headerEmployerStanding = Ui.Label(parties, "", 11, Ui.Muted);
        Ui.Label(parties, "vs.", 11, Ui.Muted);
        _headerOpponentEmblem = new PartyEmblem(18);
        parties.AddChild(_headerOpponentEmblem);
        _headerOpponentName = Ui.Label(parties, "", 12, Ui.Muted);
        _headerOpponentName.ClipText = true;
        _headerOpponentName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _headerOpponentName.CustomMinimumSize = new Vector2(40, 0);

        CloseButton = Ui.Sound(Ui.Button(row, "Back to offers"), Cue.UiCancel);
        CloseButton.CustomMinimumSize = new Vector2(132, 34);
        CloseButton.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        CloseButton.Pressed += () => Closed?.Invoke();
    }

    private void BuildWorkbenchColumn(Container parent)
    {
        _leftCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.48f, SizeFlagsVertical = SizeFlags.ExpandFill };
        _leftCol.AddThemeConstantOverride("separation", 6);
        parent.AddChild(_leftCol);

        var colHead = new HBoxContainer();
        colHead.AddThemeConstantOverride("separation", 8);
        _leftCol.AddChild(colHead);
        var title = Ui.Label(colHead, "CONTRACT TERMS", 10, Ui.Muted);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Ui.Label(colHead, "Click, scroll wheel, or Shift+step", 10, new Color(Ui.Muted, .8f));

        foreach (var term in Enum.GetValues<NegotiationTerm>())
        {
            var card = new TermCard(term, TermAccent(term), OnStepRequested);
            _leftCol.AddChild(card);
            _termCards[term] = card;
            _steppers[term] = (card.LowerButton, card.RaiseButton);
            _largeSteppers[term] = (card.LargeLowerButton, card.LargeRaiseButton);
            _rowValues[term] = [term.ToString(), "", "", "", "—"];
        }

        // Package value & composition card + zero-demand even-trade bar
        var valueCard = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        valueCard.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(CardFill, Ui.Line, 1, 10, 7));
        _leftCol.AddChild(valueCard);

        var vcol = new VBoxContainer();
        vcol.AddThemeConstantOverride("separation", 5);
        valueCard.AddChild(vcol);

        var vHead = new HBoxContainer();
        vHead.AddThemeConstantOverride("separation", 6);
        vcol.AddChild(vHead);

        Ui.Label(vHead, "PACKAGE VALUE", 10, Ui.Muted);
        _valueInitLabel = Ui.Label(vHead, "", 11, Ui.Muted);
        Ui.Label(vHead, "→", 10, new Color(Ui.Muted, .6f));
        _valueStandLabel = Ui.Label(vHead, "", 11, Ui.Text);
        Ui.Label(vHead, "→", 10, new Color(Ui.Muted, .6f));
        _valuePropLabel = Ui.Label(vHead, "", 12, Ui.Gold);
        _valuePropLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _valuePropLabel.ClipText = true;
        _valueDeltaBadge = Pill(vHead, "—", 10, Ui.Muted, InsetFill, Ui.Line);

        _packageBar = new DualPackageBar { CustomMinimumSize = new Vector2(0, 28), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        vcol.AddChild(_packageBar);

        var tradeRow = new HBoxContainer();
        tradeRow.AddThemeConstantOverride("separation", 5);
        vcol.AddChild(tradeRow);

        var tradeLabel = Ui.Label(tradeRow, "EVEN TRADES", 9, Ui.Muted);
        tradeLabel.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        TradePayToSalvageButton = TradeChip(tradeRow, "Pay → +1 Salv", () => ApplyTrade(TryTradePayToSalvage));
        TradeSalvageToPayButton = TradeChip(tradeRow, "Salv → +Pay", () => ApplyTrade(TryTradeSalvageToPay));
        TradeInsuranceToPayButton = TradeChip(tradeRow, "Ins → Pay", () => ApplyTrade(TryTradeInsuranceToPay));
        TradePayToInsuranceButton = TradeChip(tradeRow, "Pay → Ins", () => ApplyTrade(TryTradePayToInsurance));
    }

    private void BuildLiaisonColumn(Container parent)
    {
        _rightCol = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.0f, SizeFlagsVertical = SizeFlags.ExpandFill };
        _rightCol.AddThemeConstantOverride("separation", 6);
        parent.AddChild(_rightCol);

        var colHead = new HBoxContainer();
        _rightCol.AddChild(colHead);
        var title = Ui.Label(colHead, "EMPLOYER LIAISON", 10, Ui.Muted);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _channelStatusDot = Ui.Label(colHead, "● OPEN", 10, VibrantPositive);

        // Card 1: Employer Liaison & Patience (with top House accent stripe and live HPG carrier scope)
        _liaisonCard = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _liaisonCard.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(CardFill, Ui.Line, 1, 0, 0));
        _rightCol.AddChild(_liaisonCard);

        var lshell = new VBoxContainer();
        lshell.AddThemeConstantOverride("separation", 0);
        _liaisonCard.AddChild(lshell);

        _liaisonStripe = new ColorRect { Color = Ui.Gold, CustomMinimumSize = new Vector2(0, 2), MouseFilter = MouseFilterEnum.Ignore };
        lshell.AddChild(_liaisonStripe);

        var lpad = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        lpad.AddThemeConstantOverride("margin_left", 10);
        lpad.AddThemeConstantOverride("margin_right", 10);
        lpad.AddThemeConstantOverride("margin_top", 6);
        lpad.AddThemeConstantOverride("margin_bottom", 7);
        lshell.AddChild(lpad);

        var lcol = new VBoxContainer();
        lcol.AddThemeConstantOverride("separation", 5);
        lpad.AddChild(lcol);

        var idRow = new HBoxContainer();
        idRow.AddThemeConstantOverride("separation", 8);
        lcol.AddChild(idRow);

        _liaisonEmblem = new PartyEmblem(34);
        idRow.AddChild(_liaisonEmblem);

        var idText = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        idText.AddThemeConstantOverride("separation", 1);
        idRow.AddChild(idText);

        var nameScopeRow = new HBoxContainer();
        nameScopeRow.AddThemeConstantOverride("separation", 6);
        idText.AddChild(nameScopeRow);

        _liaisonName = Ui.Label(nameScopeRow, "", 13, Ui.Text);
        _liaisonName.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _liaisonName.ClipText = true;
        _liaisonName.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

        _signalScope = new HpgSignalScope { CustomMinimumSize = new Vector2(56, 16), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        nameScopeRow.AddChild(_signalScope);

        var subRow = new HBoxContainer();
        subRow.AddThemeConstantOverride("separation", 8);
        idText.AddChild(subRow);
        _liaisonStanding = Ui.Label(subRow, "", 11, Ui.Muted);
        _liaisonStanding.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _liaisonStanding.ClipText = true;
        _rounds = Ui.Label(subRow, "", 11, Ui.Muted);

        var patRow = new HBoxContainer();
        patRow.AddThemeConstantOverride("separation", 8);
        lcol.AddChild(patRow);
        Ui.Label(patRow, "PATIENCE", 10, Ui.Muted);
        _patience = Ui.Label(patRow, "", 16, Ui.Gold);
        _patience.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _patience.HorizontalAlignment = HorizontalAlignment.Right;

        _patienceMeter = new BandMeter(6) { CustomMinimumSize = new Vector2(0, 8), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        lcol.AddChild(_patienceMeter);

        var quoteWell = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        quoteWell.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(InsetFill, new Color(Ui.Line, .8f), 1, 8, 5));
        lcol.AddChild(quoteWell);

        _liaisonQuote = RosterUi.Text(quoteWell, "", 11, new Color("c8cec0"));
        _liaisonQuote.CustomMinimumSize = new Vector2(0, 28);

        // Card 2: Proposal Assessment
        _assessmentCard = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _assessmentCard.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(CardFill, Ui.Line, 1, 10, 7));
        _rightCol.AddChild(_assessmentCard);

        var acol = new VBoxContainer();
        acol.AddThemeConstantOverride("separation", 5);
        _assessmentCard.AddChild(acol);

        var aHead = new HBoxContainer();
        aHead.AddThemeConstantOverride("separation", 6);
        acol.AddChild(aHead);
        var aTitle = Ui.Label(aHead, "THIS PROPOSAL", 10, Ui.Muted);
        aTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _classificationPill = Pill(aHead, "NO CHANGES", 10, Ui.Muted, InsetFill, Ui.Line);

        var accRow = new HBoxContainer();
        acol.AddChild(accRow);
        var accKey = Ui.Label(accRow, "Acceptance", 12, Ui.Muted);
        accKey.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _acceptanceWord = Ui.Label(accRow, "—", 13, Ui.Text);
        _acceptanceMeter = new BandMeter(6) { CustomMinimumSize = new Vector2(0, 7), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        acol.AddChild(_acceptanceMeter);

        var costRow = new HBoxContainer();
        acol.AddChild(costRow);
        var costKey = Ui.Label(costRow, "Patience cost", 12, Ui.Muted);
        costKey.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _costWord = Ui.Label(costRow, "—", 13, Ui.Text);
        _costMeter = new BandMeter(6) { CustomMinimumSize = new Vector2(0, 7), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        acol.AddChild(_costMeter);

        _exhaustWarning = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _exhaustWarning.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(new Color("2d1917"), CriticalColor, 1, 7, 3));
        var warnLabel = Ui.Label(_exhaustWarning, "Final round — this proposal exhausts employer patience.", 10, DangerColor);
        warnLabel.ClipText = true;
        acol.AddChild(_exhaustWarning);
        _exhaustWarning.Hide();

        // Card 3: Last Proposal & Session Round Ledger
        _ledgerCard = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        _ledgerCard.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(CardFill, Ui.Line, 1, 10, 7));
        _rightCol.AddChild(_ledgerCard);

        var rcol = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        rcol.AddThemeConstantOverride("separation", 4);
        _ledgerCard.AddChild(rcol);

        var rHead = new HBoxContainer();
        rHead.AddThemeConstantOverride("separation", 8);
        rcol.AddChild(rHead);
        var rTitle = Ui.Label(rHead, "LAST PROPOSAL", 10, Ui.Muted);
        rTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _netGainBadge = Pill(rHead, "", 10, PositiveColor, InsetFill, new Color(PositiveColor, .6f));
        _netGainBadge.Hide();
        _lastResult = Ui.Label(rHead, "None yet", 14, Ui.Muted);

        rcol.AddChild(new ColorRect { Color = new Color(Ui.Line, .65f), CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });

        _ledgerList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        _ledgerList.AddThemeConstantOverride("separation", 2);
        rcol.AddChild(_ledgerList);
    }

    private void BuildFooter(Container parent)
    {
        var foot = new VBoxContainer();
        foot.AddThemeConstantOverride("separation", 5);
        parent.AddChild(foot);

        _hint = RosterUi.Text(foot, "", 12, Ui.Muted);

        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 8);
        foot.AddChild(actions);

        ResetButton = Ui.Sound(Ui.Button(actions, "Reset"), Cue.UiCancel);
        ResetButton.CustomMinimumSize = new Vector2(96, 38);
        ResetButton.Pressed += ResetProposal;

        ProposeButton = Ui.Silent(Ui.Button(actions, "Propose Terms"));
        ProposeButton.CustomMinimumSize = new Vector2(156, 38);
        ProposeButton.Pressed += SubmitProposal;

        actions.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        WalkAwayButton = Ui.Button(actions, "Walk Away");
        WalkAwayButton.CustomMinimumSize = new Vector2(124, 38);
        WalkAwayButton.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(new Color("2b1c1a"), DangerColor, 1, 12, 6));
        WalkAwayButton.AddThemeStyleboxOverride("hover", MissionsPanel.MakeBox(new Color("3e2622"), DangerColor, 2, 12, 6));
        WalkAwayButton.AddThemeStyleboxOverride("pressed", MissionsPanel.MakeBox(new Color("4c2e29"), CriticalColor, 2, 12, 6));
        WalkAwayButton.Pressed += () => { if (_negotiation is { } negotiation) WalkAwayRequested?.Invoke(negotiation.Offer.Id); };

        AcceptButton = Ui.Sound(Ui.Button(actions, "Accept Mission"), Cue.UiConfirm);
        AcceptButton.CustomMinimumSize = new Vector2(160, 38);
        AcceptButton.Pressed += () => { if (_negotiation is { } negotiation) AcceptRequested?.Invoke(negotiation.Offer.Id); };
    }

    private static Button TradeChip(Container parent, string text, Action action)
    {
        var button = Ui.Button(parent, text);
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.CustomMinimumSize = new Vector2(0, 24);
        button.AddThemeFontSizeOverride("font_size", 10);
        button.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(InsetFill, Ui.Line, 1, 5, 2));
        button.AddThemeStyleboxOverride("hover", MissionsPanel.MakeBox(new Color("243025"), SalvageColor, 1, 5, 2));
        button.AddThemeStyleboxOverride("pressed", MissionsPanel.MakeBox(new Color("2f3f30"), Ui.Gold, 1, 5, 2));
        button.AddThemeStyleboxOverride("disabled", MissionsPanel.MakeBox(InsetFill, new Color(Ui.Line, .5f), 1, 5, 2));
        button.Pressed += action;
        return button;
    }

    private static Label Pill(Container parent, string text, int fontSize, Color textColor, Color fill, Color border)
    {
        var label = Ui.Label(parent, text, fontSize, textColor);
        label.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(fill, border, 1, 6, 1));
        return label;
    }

    private static Color TermAccent(NegotiationTerm term) => term switch
    {
        NegotiationTerm.Payment => PaymentColor,
        NegotiationTerm.Salvage => SalvageColor,
        _ => InsuranceColor,
    };

    private void SubmitProposal()
    {
        if (_negotiation is not { } negotiation) return;
        _pendingProposal = (negotiation.Offer.Id, negotiation.Rounds, negotiation.Standing, Proposal);
        ProposeRequested?.Invoke(negotiation.Offer.Id, Proposal);
    }

    /// <summary>Opens on an offer's negotiation, proposing its standing terms.</summary>
    public void Open(Campaign campaign, string offerId)
    {
        _resultFlashTimer = 0f;
        _ledgerCard.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(CardFill, Ui.Line, 1, 10, 7));
        Show();
        Refresh(campaign, offerId);
        Callable.From(() => (ProposeButton.Disabled ? CloseButton : _steppers[NegotiationTerm.Payment].Raise).GrabFocus()).CallDeferred();
    }

    /// <summary>Shows the negotiation as it now stands, as after a review or a joined player's sync; the proposal returns to the standing terms.</summary>
    public void Refresh(Campaign campaign, string? offerId = null)
    {
        offerId ??= _negotiation?.Offer.Id;
        var board = campaign.Missions;
        if (offerId is null || board.Available.All(item => item.Id != offerId)) { _negotiation = null; return; }
        var negotiation = _negotiation = board.NegotiationFor(offerId, campaign.Reputation);
        _held = board.Current is not null;
        _readRoom = campaign.Roster?.Has(Specialty.ReadRoom) == true;
        _lastWord = campaign.Roster?.Has(Specialty.LastWord) == true;
        _counteroffer = campaign.Roster?.Has(Specialty.Counteroffer) == true;

        RecordRoundIfAdvanced(negotiation);

        var offer = negotiation.Offer;
        var empColor = MissionsPanel.PartyColor(offer.Employer);
        _headerAccent.Color = empColor;
        _liaisonStripe.Color = empColor;
        Heading.Text = offer.Name;
        _kindBadge.Text = MissionsPanel.KindLabel(offer.Kind).ToUpperInvariant();
        var kindColor = MissionsPanel.KindColor(offer.Kind);
        _kindBadge.AddThemeColorOverride("font_color", kindColor);
        _kindBadge.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(InsetFill, new Color(kindColor, .6f), 1, 6, 1));
        _systemLabel.Text = StarChart.Instance[offer.SystemId].Name;

        _headerEmployerEmblem.SetParty(offer.Employer);
        _headerEmployerName.Text = offer.Employer.ShortName;
        var standingText = StandingLabel(campaign, offer.Employer, out var standingColor);
        _headerEmployerStanding.Text = string.IsNullOrEmpty(standingText) ? "" : $"({standingText})";
        _headerEmployerStanding.AddThemeColorOverride("font_color", standingColor);
        _headerEmployerStanding.Visible = !string.IsNullOrEmpty(standingText);

        _headerOpponentEmblem.SetParty(offer.Opponent);
        _headerOpponentName.Text = offer.Opponent.ShortName;

        // Liaison card identity & patience
        _liaisonEmblem.SetParty(offer.Employer);
        _liaisonName.Text = offer.Employer.Name;
        _liaisonStanding.Text = string.IsNullOrEmpty(standingText) ? "Independent / Untracked" : $"Standing: {standingText}";
        _liaisonStanding.AddThemeColorOverride("font_color", standingColor);

        _patience.Text = _readRoom ? $"{Math.Max(0, negotiation.Patience):0.##}" : negotiation.PatienceWord;
        var (patLevel, patColor) = PatienceBand(negotiation.PatienceWord);
        _patience.AddThemeColorOverride("font_color", patColor);
        _patienceMeter.SetBand(patLevel, patColor, active: true);
        _patienceMeter.TooltipText = _readRoom ? $"Remaining patience · {_patience.Text}" : $"Employer patience: {negotiation.PatienceWord}.\nShown only as a band; each round reduces patience further.";
        _signalScope.SetSignal(negotiation.Closed ? 0 : patLevel, negotiation.Closed ? CriticalColor : patColor);

        _rounds.Text = negotiation.Rounds switch
        {
            0 => "No proposals made",
            1 => "1 proposal made",
            var count => $"{count} proposals made",
        };

        UpdateChannelBadges(negotiation);
        UpdateLastResultAndLedger(negotiation);

        Proposal = _counteroffer && (negotiation.CanPropose || negotiation.FinalRound(_lastWord))
            ? negotiation.Counteroffer ?? negotiation.Standing : negotiation.Standing;
        ShowProposal();
        Layout();
    }

    private void RecordRoundIfAdvanced(Negotiation negotiation)
    {
        var offerId = negotiation.Offer.Id;
        if (negotiation.Rounds == 0) _history.Remove(offerId);

        if (_pendingProposal is { } pending && pending.OfferId == offerId && negotiation.Rounds == pending.Rounds + 1
            && negotiation.LastResult is { } pendingResult)
        {
            AppendHistory(offerId, new RoundRecord(negotiation.Rounds, pending.Standing, pending.Proposed, pendingResult));
            TriggerResultFlash(pendingResult);
            _pendingProposal = null;
        }
        else if (_lastObserved is { } prev && prev.OfferId == offerId && negotiation.Rounds > prev.Rounds
            && negotiation.LastResult is { } syncedResult)
        {
            var proposed = syncedResult == NegotiationResult.Accepted ? negotiation.Standing : null;
            AppendHistory(offerId, new RoundRecord(negotiation.Rounds, prev.Standing, proposed, syncedResult));
            TriggerResultFlash(syncedResult);
        }

        _lastObserved = (offerId, negotiation.Rounds, negotiation.Standing);
    }

    private void AppendHistory(string offerId, RoundRecord record)
    {
        if (!_history.TryGetValue(offerId, out var list)) _history[offerId] = list = [];
        list.Add(record);
    }

    private void TriggerResultFlash(NegotiationResult result)
    {
        _resultFlashTimer = 0.7f;
        _resultFlashColor = result == NegotiationResult.Accepted ? PositiveColor : DangerColor;
    }

    private void UpdateChannelBadges(Negotiation negotiation)
    {
        string pillText, dotText;
        Color color;
        if (!LeaderControls)
        {
            pillText = "FOLLOWING LEADER"; dotText = "● READ-ONLY"; color = InsuranceColor;
        }
        else if (negotiation.Closed)
        {
            pillText = "BROKEN OFF"; dotText = "● CLOSED"; color = CriticalColor;
        }
        else if (negotiation.FinalRound(_lastWord))
        {
            pillText = "LAST WORD"; dotText = "● FINAL"; color = Ui.Gold;
        }
        else if (negotiation.Exhausted)
        {
            pillText = "PATIENCE EXHAUSTED"; dotText = "● FINAL"; color = DangerColor;
        }
        else if (_held)
        {
            pillText = "CONTRACT HELD"; dotText = "● LOCKED"; color = Ui.Muted;
        }
        else if (negotiation.Rounds > 0)
        {
            pillText = $"ROUND {negotiation.Rounds + 1} · OPEN"; dotText = "● OPEN"; color = Ui.Gold;
        }
        else
        {
            pillText = "LIVE CHANNEL"; dotText = "● OPEN"; color = VibrantPositive;
        }

        _channelPill.Text = pillText;
        _channelPill.AddThemeColorOverride("font_color", color);
        _channelPill.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(InsetFill, new Color(color, .6f), 1, 6, 1));
        _channelStatusDot.Text = dotText;
        _channelStatusDot.AddThemeColorOverride("font_color", color);
    }

    private void UpdateLastResultAndLedger(Negotiation negotiation)
    {
        _lastResult.Text = negotiation.LastResult switch
        {
            NegotiationResult.Accepted => "Accepted",
            NegotiationResult.Refused => "Refused",
            _ => "None yet",
        };
        _lastResult.AddThemeColorOverride("font_color", negotiation.LastResult switch
        {
            NegotiationResult.Accepted => PositiveColor,
            NegotiationResult.Refused => DangerColor,
            _ => Ui.Muted,
        });

        var netGain = negotiation.Standing.Value - negotiation.Initial.Value;
        if (netGain != 0)
        {
            var gainColor = netGain > 0 ? PositiveColor : DangerColor;
            _netGainBadge.Text = $"{(netGain > 0 ? "+" : "−")}{MissionsPanel.CompactCBills(Math.Abs(netGain))} won";
            _netGainBadge.AddThemeColorOverride("font_color", gainColor);
            _netGainBadge.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(InsetFill, new Color(gainColor, .6f), 1, 5, 1));
            _netGainBadge.Show();
        }
        else _netGainBadge.Hide();

        foreach (var child in _ledgerList.GetChildren()) child.QueueFree();
        _ledgerTexts.Clear();

        var maxRows = _compact ? 2 : 4;
        if (_history.TryGetValue(negotiation.Offer.Id, out var list) && list.Count > 0)
        {
            var start = Math.Max(0, list.Count - maxRows);
            for (var i = list.Count - 1; i >= start; i--)
            {
                var entry = list[i];
                var summary = entry.Proposed is { } prop ? CompactDeltaSummary(entry.Before, prop) : "Proposal reviewed";
                var outcome = entry.Result == NegotiationResult.Accepted ? "Accepted" : "Refused";
                var lineText = $"R{entry.Round}  {summary}  ·  {outcome}";
                _ledgerTexts.Add(lineText);

                var row = new HBoxContainer();
                row.AddThemeConstantOverride("separation", 6);
                _ledgerList.AddChild(row);

                var outcomeColor = entry.Result == NegotiationResult.Accepted ? PositiveColor : DangerColor;
                Ui.Label(row, entry.Result == NegotiationResult.Accepted ? "●" : "×", 10, outcomeColor);
                Ui.Label(row, $"R{entry.Round}", 10, Ui.Muted);
                var desc = Ui.Label(row, summary, 11, Ui.Text);
                desc.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                desc.ClipText = true;
                desc.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                Ui.Label(row, outcome, 11, outcomeColor);
            }
        }
        else if (negotiation.Rounds > 0)
        {
            var net = CompactDeltaSummary(negotiation.Initial, negotiation.Standing);
            var text = negotiation.Standing == negotiation.Initial
                ? "Standing terms match the opening offer."
                : $"Net vs. initial: {net}";
            _ledgerTexts.Add(text);
            RosterUi.Text(_ledgerList, text, 11, negotiation.Standing == negotiation.Initial ? Ui.Muted : PositiveColor);
        }
        else
        {
            var tip = "Tip: value-neutral swaps between pay, salvage and insurance are always Certain.";
            _ledgerTexts.Add(tip);
            RosterUi.Text(_ledgerList, tip, 11, Ui.Muted);
        }
    }

    private void OnStepRequested(NegotiationTerm term, int direction, bool large, int salvageStep)
    {
        if (term == NegotiationTerm.Salvage && salvageStep > 1)
        {
            if (_negotiation is null || !CanEdit) return;
            Proposal = Proposal with { SalvagePicks = Math.Clamp(Proposal.SalvagePicks + direction * salvageStep, 0, NegotiationTuning.MaxPicks) };
            ShowProposal();
            return;
        }
        Step(term, direction, large);
    }

    /// <summary>Moves a term one step, or a large step: C-bill terms land on the 10,000 grid, so a posted 292,000 rises to 300,000.</summary>
    public void Step(NegotiationTerm term, int direction, bool large)
    {
        if (_negotiation is null || !CanEdit) return;
        long Move(long value)
        {
            var step = large ? NegotiationTuning.LargeCBillStep : NegotiationTuning.CBillStep;
            var grid = NegotiationTuning.CBillStep;
            var moved = direction > 0 ? value / grid * grid + step : (value + grid - 1) / grid * grid - step;
            return Math.Clamp(moved, 0, NegotiationTuning.MaxCBills / grid * grid);
        }
        Proposal = term switch
        {
            NegotiationTerm.Payment => Proposal with { Payment = Move(Proposal.Payment) },
            NegotiationTerm.Insurance => Proposal with { InsuranceLimit = Move(Proposal.InsuranceLimit) },
            _ => Proposal with { SalvagePicks = Math.Clamp(Proposal.SalvagePicks + direction, 0, NegotiationTuning.MaxPicks) },
        };
        ShowProposal();
    }

    /// <summary>The proposal returns to the standing terms.</summary>
    public void ResetProposal()
    {
        if (_negotiation is null) return;
        Proposal = _negotiation.Standing;
        ShowProposal();
    }

    private void ApplyTrade(Func<ContractTerms, ContractTerms?> trade)
    {
        if (_negotiation is null || !CanEdit) return;
        if (trade(Proposal) is not { } next) return;
        Proposal = next;
        ShowProposal();
    }

    private static ContractTerms? TryTradePayToSalvage(ContractTerms current)
    {
        const long step = NegotiationTuning.CBillsPerSalvagePick;
        const long grid = NegotiationTuning.CBillStep;
        if (current.Payment < step || current.SalvagePicks >= NegotiationTuning.MaxPicks) return null;
        var nextPay = (current.Payment - step) / grid * grid;
        return current with { Payment = nextPay, SalvagePicks = current.SalvagePicks + 1 };
    }

    private static ContractTerms? TryTradeSalvageToPay(ContractTerms current)
    {
        const long step = NegotiationTuning.CBillsPerSalvagePick;
        const long grid = NegotiationTuning.CBillStep;
        if (current.SalvagePicks <= 0) return null;
        var nextPay = Math.Min(NegotiationTuning.MaxCBills / grid * grid, (current.Payment + step) / grid * grid);
        return current with { Payment = nextPay, SalvagePicks = current.SalvagePicks - 1 };
    }

    private static ContractTerms? TryTradeInsuranceToPay(ContractTerms current)
    {
        const long shift = 50_000;
        const long grid = NegotiationTuning.CBillStep;
        if (current.InsuranceLimit <= 0) return null;
        var nextIns = current.InsuranceLimit >= shift ? (current.InsuranceLimit - shift) / grid * grid : 0;
        var freed = current.InsuranceLimit - nextIns;
        var nextPay = Math.Min(NegotiationTuning.MaxCBills / grid * grid, (current.Payment + freed) / grid * grid);
        if (nextPay <= current.Payment) return null;
        return current with { Payment = nextPay, InsuranceLimit = nextIns };
    }

    private static ContractTerms? TryTradePayToInsurance(ContractTerms current)
    {
        const long shift = 50_000;
        const long grid = NegotiationTuning.CBillStep;
        if (current.Payment <= 0) return null;
        var nextPay = current.Payment >= shift ? (current.Payment - shift) / grid * grid : 0;
        var freed = current.Payment - nextPay;
        var nextIns = Math.Min(NegotiationTuning.MaxCBills / grid * grid, (current.InsuranceLimit + freed) / grid * grid);
        if (nextIns <= current.InsuranceLimit) return null;
        return current with { Payment = nextPay, InsuranceLimit = nextIns };
    }

    private bool CanEdit => LeaderControls && !_held && _negotiation is { } deal && (deal.CanPropose || deal.FinalRound(_lastWord));

    private void ShowProposal()
    {
        if (_negotiation is not { } negotiation) return;
        var (initial, standing, proposal) = (negotiation.Initial, negotiation.Standing, Proposal);
        var disabledTip = TermTooltip();

        void Fill(NegotiationTerm term, Func<ContractTerms, long> value, Func<long, string> text, Func<long, string>? subText = null)
        {
            var initVal = value(initial);
            var standVal = value(standing);
            var propVal = value(proposal);
            var change = propVal - standVal;
            var initStr = text(initVal);
            var standStr = text(standVal);
            var propStr = text(propVal);
            var changeStr = change == 0 ? "—" : (change > 0 ? "+" : "−") + text(Math.Abs(change));
            _rowValues[term] = [term.ToString(), initStr, standStr, propStr, changeStr];

            var card = _termCards[term];
            card.Update(initVal, standVal, propVal, initStr, standStr, propStr, changeStr, change,
                subText?.Invoke(propVal), CanEdit, disabledTip);
        }

        Fill(NegotiationTerm.Payment, t => t.Payment, CBills);
        Fill(NegotiationTerm.Salvage, t => t.SalvagePicks, Picks,
            picks => $"= {MissionsPanel.ShortCurrency(picks * NegotiationTuning.CBillsPerSalvagePick)}");
        Fill(NegotiationTerm.Insurance, t => t.InsuranceLimit, CBills);

        // Package value totals & dual split bar (consistent ₡ notation matching MissionsPanel)
        _valueInitLabel.Text = $"Init {MissionsPanel.ShortCurrency(initial.Value)}";
        _valueStandLabel.Text = $"Stand {MissionsPanel.ShortCurrency(standing.Value)}";
        _valuePropLabel.Text = $"Prop {MissionsPanel.ShortCurrency(proposal.Value)}";

        var valueDiff = proposal.Value - standing.Value;
        var diffText = valueDiff == 0 ? "—" : (valueDiff > 0 ? "+" : "−") + CBills(Math.Abs(valueDiff));
        var diffColor = valueDiff > 0 ? Ui.Gold : valueDiff < 0 ? PositiveColor : Ui.Muted;
        _valueDeltaBadge.Text = diffText;
        _valueDeltaBadge.AddThemeColorOverride("font_color", diffColor);
        _valueDeltaBadge.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(InsetFill, valueDiff == 0 ? Ui.Line : new Color(diffColor, .7f), 1, 6, 1));
        _packageBar.SetTerms(initial, standing, proposal);

        // Trade shortcut buttons
        ConfigureTradeButton(TradePayToSalvageButton, TryTradePayToSalvage(proposal),
            "Trade payment for +1 salvage pick at zero extra demand (Certain).", disabledTip);
        ConfigureTradeButton(TradeSalvageToPayButton, TryTradeSalvageToPay(proposal),
            "Trade 1 salvage pick for payment at zero extra demand (Certain).", disabledTip);
        ConfigureTradeButton(TradeInsuranceToPayButton, TryTradeInsuranceToPay(proposal),
            "Shift insurance limit into payment at zero extra demand (Certain).", disabledTip);
        ConfigureTradeButton(TradePayToInsuranceButton, TryTradePayToInsurance(proposal),
            "Shift payment into insurance limit at zero extra demand (Certain).", disabledTip);

        // Only Read the Room reveals the figures behind the bands.
        var refusal = negotiation.Refusal(proposal, _lastWord);
        var changed = proposal != standing;
        ProposalAssessment? assessment = null;

        if (negotiation.Closed || negotiation.Exhausted && !negotiation.FinalRound(_lastWord) || _held || !changed)
        {
            _acceptanceWord.Text = "—";
            _acceptanceWord.AddThemeColorOverride("font_color", Ui.Muted);
            _acceptanceMeter.SetBand(0, Ui.Muted, active: false);

            _costWord.Text = "—";
            _costWord.AddThemeColorOverride("font_color", Ui.Muted);
            _costMeter.SetBand(0, Ui.Muted, active: false);

            SetClassification("NO CHANGES", Ui.Muted);
            _exhaustWarning.Hide();
        }
        else
        {
            assessment = negotiation.Assess(proposal);
            var (accLevel, accColor) = AcceptanceBand(assessment.AcceptanceWord);
            _acceptanceWord.Text = _readRoom ? $"{(1 - assessment.RefusalChance) * 100:0.##}%" : assessment.AcceptanceWord;
            _acceptanceWord.AddThemeColorOverride("font_color", accColor);
            _acceptanceMeter.SetBand(accLevel, accColor, active: true);

            var (costLevel, costColor) = CostBand(assessment.CostWord);
            _costWord.Text = assessment.CostWord;
            _costWord.AddThemeColorOverride("font_color", costColor);
            _costMeter.SetBand(costLevel, costColor, active: true);

            if (valueDiff < 0) SetClassification("CONCESSION", VibrantPositive);
            else if (valueDiff == 0) SetClassification("EVEN TRADE", SalvageColor);
            else SetClassification($"DEMAND +{MissionsPanel.CompactCBills(valueDiff)}", accLevel >= 4 ? Ui.Gold : accLevel >= 2 ? WarmAmber : DangerColor);

            _exhaustWarning.Visible = assessment.CostWord == NegotiationTuning.ExhaustsPatience;
        }

        _liaisonQuote.Text = BuildLiaisonQuote(negotiation, assessment, changed, valueDiff);

        // Actions: emphasize Propose Terms when a valid draft is ready, Accept Mission otherwise
        ResetButton.Disabled = !CanEdit || !changed;
        var canSubmit = CanEdit && refusal is null;
        ProposeButton.Disabled = !canSubmit;
        ProposeButton.TooltipText = disabledTip ?? refusal ?? "Put these terms to the employer.";
        StyleProposeButton(canSubmit);

        WalkAwayButton.Disabled = !LeaderControls || _held || negotiation.Closed;
        WalkAwayButton.TooltipText = !LeaderControls ? "Only the leader negotiates."
            : "Break off negotiations: the offer stays on the board, but can no longer be accepted.";
        AcceptButton.Disabled = !LeaderControls || _held || negotiation.Closed;
        AcceptButton.TooltipText = !LeaderControls ? "Only the leader accepts missions."
            : _held ? "Abandon the current mission before accepting another offer."
            : changed ? "Accept the standing terms, not this proposal, and return to the office."
            : "Accept the standing terms and return to the office.";
        StyleAcceptButton(!AcceptButton.Disabled && !canSubmit);

        _hint.Text = !LeaderControls ? "The leader is negotiating these terms."
            : _held ? "Abandon your current mission before negotiating or accepting another offer."
            : negotiation.Closed ? "You walked away from this offer. It can no longer be accepted."
            : _counteroffer && proposal == negotiation.Counteroffer && CanEdit ? "Counteroffer · Submit these terms for guaranteed acceptance, or adjust them."
            : negotiation.FinalRound(_lastWord) ? "Last Word · One proposal remains. Offer an even trade or a concession."
            : negotiation.Exhausted ? "The employer's patience is exhausted: accept the standing terms or walk away."
            : changed ? "Click Propose Terms to submit your changes, or Accept Mission to take the standing terms as-is."
            : "Adjust terms with − / + (Shift for 100k), mouse wheel, or Even Trades. Every proposal uses up patience, whatever the answer.";
        _hint.AddThemeColorOverride("font_color", negotiation.Exhausted || negotiation.Closed ? DangerColor : changed ? Ui.Gold : Ui.Muted);

        RosterUi.TrapFocus(this);
    }

    private void StyleProposeButton(bool primary)
    {
        ProposeButton.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(
            primary ? new Color("283823") : CardFill, primary ? Ui.Gold : Ui.Line, primary ? 2 : 1, 12, 6));
        ProposeButton.AddThemeStyleboxOverride("hover", MissionsPanel.MakeBox(new Color("34492d"), Ui.Gold, 2, 12, 6));
        ProposeButton.AddThemeStyleboxOverride("pressed", MissionsPanel.MakeBox(new Color("405837"), Ui.Gold, 2, 12, 6));
        ProposeButton.AddThemeStyleboxOverride("disabled", MissionsPanel.MakeBox(InsetFill, Ui.Line, 1, 12, 6));
    }

    private void StyleAcceptButton(bool primary)
    {
        AcceptButton.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(
            primary ? new Color("2d2a1c") : new Color("20221a"), primary ? Ui.Gold : new Color(Ui.Gold, .65f), primary ? 2 : 1, 12, 6));
        AcceptButton.AddThemeStyleboxOverride("hover", MissionsPanel.MakeBox(new Color("3d3824"), Ui.Gold, 2, 12, 6));
        AcceptButton.AddThemeStyleboxOverride("pressed", MissionsPanel.MakeBox(new Color("4c462c"), Ui.Gold, 2, 12, 6));
        AcceptButton.AddThemeStyleboxOverride("disabled", MissionsPanel.MakeBox(InsetFill, Ui.Line, 1, 12, 6));
    }

    private void ConfigureTradeButton(Button button, ContractTerms? next, string summary, string? disabledTip)
    {
        button.Disabled = !CanEdit || next is null;
        if (disabledTip is not null) { button.TooltipText = disabledTip; return; }
        if (next is null) { button.TooltipText = $"{summary}\nNot enough in the source term for this trade."; return; }
        var desc = CompactDeltaSummary(Proposal, next);
        button.TooltipText = $"{summary}\nShift: {desc}";
    }

    private void SetClassification(string text, Color color)
    {
        _classificationPill.Text = text;
        _classificationPill.AddThemeColorOverride("font_color", color);
        _classificationPill.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(InsetFill, new Color(color, .65f), 1, 6, 1));
    }

    private string? TermTooltip() => !LeaderControls ? "Only the leader negotiates."
        : _held ? "Abandon the current mission before negotiating." : null;

    private static string StandingLabel(Campaign campaign, Party party, out Color color)
    {
        if (party.Faction is not { } faction) { color = Ui.Muted; return ""; }
        color = MissionsPanel.TierColor(campaign.Reputation.Tier(faction));
        return campaign.Reputation.Text(faction);
    }

    private static (int Level, Color Color) PatienceBand(string word) => word switch
    {
        "Eager" => (6, VibrantPositive),
        "Accommodating" => (5, PositiveColor),
        "Receptive" => (4, Ui.Gold),
        "Guarded" => (3, WarmAmber),
        "Strained" => (2, DangerColor),
        "At the limit" => (1, CriticalColor),
        _ => (0, CriticalColor),
    };

    private static (int Level, Color Color) AcceptanceBand(string word) => word switch
    {
        "Certain" => (6, VibrantPositive),
        "Very likely" => (5, PositiveColor),
        "Likely" => (4, new Color("b6c77a")),
        "Uncertain" => (3, Ui.Gold),
        "Unlikely" => (2, WarmAmber),
        "Very unlikely" => (1, DangerColor),
        _ => (0, CriticalColor),
    };

    private static (int Level, Color Color) CostBand(string word) => word switch
    {
        "Negligible" => (1, VibrantPositive),
        "Minor" => (2, PositiveColor),
        "Significant" => (3, Ui.Gold),
        "Heavy" => (4, WarmAmber),
        "Severe" => (5, DangerColor),
        _ => (6, CriticalColor),
    };

    private string BuildLiaisonQuote(Negotiation negotiation, ProposalAssessment? draft, bool changed, long valueDiff)
    {
        var party = negotiation.Offer.Employer;
        if (negotiation.Closed) return Quote(party,
            davion: "“Channel closed. AFFS Command will contract another outfit.”",
            kurita: "“The transmission is terminated. Do not waste our time again.”",
            liao: "“A regrettable impasse. The Confederation withdraws this wire.”",
            marik: "“Talks are over. Plenty of units in the League want this work.”",
            steiner: "“Negotiations concluded without contract. Good day, mercs.”",
            comstar: "“This HPG circuit is closed. Peace of Blake be with you.”",
            pirates: "“Your loss. We'll find someone with more nerve.”",
            local: "“We're done here. Good luck finding better work in-sector.”");

        if (negotiation.FinalRound(_lastWord)) return "“One last proposal. Keep it within the agreed budget.”";
        if (negotiation.Exhausted) return Quote(party,
            davion: "“That is my final authority. Sign the standing terms or pass.”",
            kurita: "“No further revisions will be heard. Accept as it stands, or leave.”",
            liao: "“Our patience is spent. These terms are final.”",
            marik: "“I've got no more room from Parliament. Take it or walk.”",
            steiner: "“Quartermaster approval ends here. Sign now or decline.”",
            comstar: "“The Order will entertain no further amendments. Decide.”",
            pirates: "“Enough haggling! Take what's on the table or shove off.”",
            local: "“Our council won't budge another C-bill. Yes or no?”");

        if (changed && draft is not null)
        {
            if (draft.AcceptanceWord == NegotiationTuning.WillBeRefused)
                return "“Don't insult us with that figure—trim the ask or offset it.”";
            if (draft.CostWord == NegotiationTuning.ExhaustsPatience)
                return "“Careful—pushing that hard will end the conversation.”";
            if (valueDiff <= 0)
                return valueDiff < 0
                    ? "“Generous trim. We can sign off on a concession without hesitation.”"
                    : "“Shifting the split at the same total? That's easy to approve.”";
        }

        if (negotiation.LastResult == NegotiationResult.Accepted) return Quote(party,
            davion: "“Approved. Those revised figures are now on the contract.”",
            kurita: "“Acceptable. The new terms are entered into the record.”",
            liao: "“Agreed. You negotiate with admirable precision.”",
            marik: "“Deal on that round. Anything else before we seal it?”",
            steiner: "“Within procurement limits. Updated terms stand.”",
            comstar: "“Recorded and affirmed. The standing terms reflect your revision.”",
            pirates: "“Alright, alright—you've got it. Don't push your luck.”",
            local: "“Fair enough. We've updated the contract on our end.”");

        if (negotiation.LastResult == NegotiationResult.Refused) return Quote(party,
            davion: "“Too steep for this billet. The previous terms still stand.”",
            kurita: "“Refused. Do not mistake generosity for weakness.”",
            liao: "“Impossible. Reconsider your expectations, mercenary.”",
            marik: "“No chance—committee would skin me. Standing terms hold.”",
            steiner: "“Denied by requisition. Try a more measured adjustment.”",
            comstar: "“The Order declines. The prior terms remain unaltered.”",
            pirates: "“Ha! Dream on. Standing offer's still there if you want it.”",
            local: "“We simply can't pay that. Our last figures still stand.”");

        return Quote(party,
            davion: "“Standard AFFS terms are on the wire. State your revisions.”",
            kurita: "“The Combine's offer is before you. Speak plainly.”",
            liao: "“The Confederation welcomes your counter-proposal, within reason.”",
            marik: "“League dispatch here. Tell me how you want the package shaped.”",
            steiner: "“Commonwealth procurement on the line. Review the figures.”",
            comstar: "“ComStar circuit open. Present any requested adjustments.”",
            pirates: "“Here's the cut. Want more salvage or more cash, speak up.”",
            local: "“We need BattleMechs on the ground. Let's talk numbers.”");
    }

    private static string Quote(Party party, string davion, string kurita, string liao, string marik,
        string steiner, string comstar, string pirates, string local) => party.Faction switch
    {
        Faction.Davion => davion,
        Faction.Kurita => kurita,
        Faction.Liao => liao,
        Faction.Marik => marik,
        Faction.Steiner => steiner,
        Faction.ComStar => comstar,
        _ => party.Kind == PartyKind.Pirates ? pirates : local,
    };

    private static string CompactDeltaSummary(ContractTerms from, ContractTerms to)
    {
        var parts = new List<string>(3);
        var dPay = to.Payment - from.Payment;
        var dSalv = to.SalvagePicks - from.SalvagePicks;
        var dIns = to.InsuranceLimit - from.InsuranceLimit;
        if (dPay != 0) parts.Add($"{(dPay > 0 ? "+" : "−")}{MissionsPanel.CompactCBills(Math.Abs(dPay))} pay");
        if (dSalv != 0) parts.Add($"{(dSalv > 0 ? "+" : "−")}{Math.Abs(dSalv)} salv");
        if (dIns != 0) parts.Add($"{(dIns > 0 ? "+" : "−")}{MissionsPanel.CompactCBills(Math.Abs(dIns))} ins");
        return parts.Count == 0 ? "No change" : string.Join(", ", parts);
    }

    private static string CBills(long amount) => $"{amount.ToString("N0", CultureInfo.InvariantCulture)} C-bills";
    private static string Picks(long picks) => $"{picks} {(picks == 1 ? "pick" : "picks")}";

    private void Layout()
    {
        if (_panel is null) return;
        var compact = Size.X < 1060 || Size.Y < 620;
        if (compact != _compact)
        {
            _compact = compact;
            ApplyDensity(compact);
        }

        var marginX = compact ? 16f : 44f;
        var marginY = compact ? 12f : 36f;
        var width = Math.Min(1120f, Size.X - marginX);
        var minH = _panel.GetCombinedMinimumSize().Y;
        var height = Math.Min(minH + (compact ? 4f : 12f), Size.Y - marginY);
        Ui.Place(_panel, (Size.X - width) / 2f, (Size.Y - height) / 2f, width, height);
    }

    private void ApplyDensity(bool compact)
    {
        _panel.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(FrameFill, Ui.Gold, 2, compact ? 10 : 14, compact ? 7 : 10));
        _body.AddThemeConstantOverride("separation", compact ? 5 : 8);
        _columns.AddThemeConstantOverride("separation", compact ? 8 : 12);
        _leftCol.AddThemeConstantOverride("separation", compact ? 4 : 6);
        _rightCol.AddThemeConstantOverride("separation", compact ? 4 : 6);

        Heading.AddThemeFontSizeOverride("font_size", compact ? 17 : 20);
        CloseButton.CustomMinimumSize = new Vector2(compact ? 118 : 132, compact ? 30 : 34);
        _liaisonEmblem.SetIconSize(compact ? 26 : 34);
        _liaisonQuote.CustomMinimumSize = new Vector2(0, compact ? 22 : 30);
        _packageBar.CustomMinimumSize = new Vector2(0, compact ? 24 : 30);

        var actionH = compact ? 32 : 38;
        ResetButton.CustomMinimumSize = new Vector2(compact ? 84 : 96, actionH);
        ProposeButton.CustomMinimumSize = new Vector2(compact ? 136 : 156, actionH);
        WalkAwayButton.CustomMinimumSize = new Vector2(compact ? 110 : 124, actionH);
        AcceptButton.CustomMinimumSize = new Vector2(compact ? 142 : 160, actionH);

        foreach (var card in _termCards.Values) card.SetCompact(compact);
        if (_negotiation is not null) UpdateLastResultAndLedger(_negotiation);
    }

    /// <summary>One negotiable term card: accent bar, initial → standing reference trail, aligned fine &amp; large steppers
    /// (plus scroll-wheel support), change delta readout, and proportional range bar.</summary>
    private sealed partial class TermCard : PanelContainer
    {
        public Button LowerButton { get; }
        public Button RaiseButton { get; }
        public Button LargeLowerButton { get; }
        public Button LargeRaiseButton { get; }

        private readonly NegotiationTerm _term;
        private readonly Color _accent;
        private readonly Action<NegotiationTerm, int, bool, int> _step;
        private readonly MarginContainer _pad;
        private readonly VBoxContainer _inner;
        private readonly Label _initialLabel;
        private readonly Label _standingLabel;
        private readonly Label _proposedLabel;
        private readonly Label _changeLabel;
        private readonly Label? _subLabel;
        private readonly TermRangeBar _bar;
        private bool _canEdit;

        public TermCard(NegotiationTerm term, Color accent, Action<NegotiationTerm, int, bool, int> step)
        {
            _term = term;
            _accent = accent;
            _step = step;
            SizeFlagsHorizontal = SizeFlags.ExpandFill;
            MouseFilter = MouseFilterEnum.Pass;
            AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(CardFill, Ui.Line, 1, 0, 0));

            var split = new HBoxContainer();
            split.AddThemeConstantOverride("separation", 0);
            AddChild(split);

            split.AddChild(new ColorRect { Color = accent, CustomMinimumSize = new Vector2(4, 0), MouseFilter = MouseFilterEnum.Ignore });

            _pad = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _pad.AddThemeConstantOverride("margin_left", 10);
            _pad.AddThemeConstantOverride("margin_right", 10);
            _pad.AddThemeConstantOverride("margin_top", 6);
            _pad.AddThemeConstantOverride("margin_bottom", 6);
            split.AddChild(_pad);

            _inner = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _inner.AddThemeConstantOverride("separation", 4);
            _pad.AddChild(_inner);

            // Top reference row: Term name | Init → Standing | Delta
            var top = new HBoxContainer();
            top.AddThemeConstantOverride("separation", 8);
            _inner.AddChild(top);

            var title = Ui.Label(top, term.ToString().ToUpperInvariant(), 11, accent);
            title.CustomMinimumSize = new Vector2(74, 0);

            _initialLabel = Ui.Label(top, "", 11, Ui.Muted);
            Ui.Label(top, "→", 10, new Color(Ui.Muted, .55f));
            _standingLabel = Ui.Label(top, "", 11, Ui.Text);
            _standingLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;

            _changeLabel = Ui.Label(top, "—", 12, Ui.Muted);
            _changeLabel.HorizontalAlignment = HorizontalAlignment.Right;

            // Interactive stepper row — outer buttons always move by ±100,000 C-bills worth (±2 salvage picks)
            var ctrl = new HBoxContainer();
            ctrl.AddThemeConstantOverride("separation", 5);
            _inner.AddChild(ctrl);

            var isSalvage = term == NegotiationTerm.Salvage;
            LargeLowerButton = StepButton(ctrl, isSalvage ? "−2" : "−100k", 50, 28, 11);
            LargeLowerButton.Pressed += () => _step(_term, -1, true, isSalvage ? 2 : 1);

            LowerButton = StepButton(ctrl, isSalvage ? "−1" : "−10k", 42, 28, 11);
            LowerButton.Pressed += () => _step(_term, -1, Input.IsKeyPressed(Key.Shift), 1);

            var valBox = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            valBox.AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(InsetFill, new Color(Ui.Line, .85f), 1, 8, 2));
            ctrl.AddChild(valBox);

            var valRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            valRow.AddThemeConstantOverride("separation", 8);
            valBox.AddChild(valRow);

            _proposedLabel = Ui.Label(valRow, "", 15, accent);
            _proposedLabel.HorizontalAlignment = HorizontalAlignment.Center;
            if (isSalvage) _subLabel = Ui.Label(valRow, "", 11, Ui.Muted);

            RaiseButton = StepButton(ctrl, isSalvage ? "+1" : "+10k", 42, 28, 11);
            RaiseButton.Pressed += () => _step(_term, 1, Input.IsKeyPressed(Key.Shift), 1);

            LargeRaiseButton = StepButton(ctrl, isSalvage ? "+2" : "+100k", 50, 28, 11);
            LargeRaiseButton.Pressed += () => _step(_term, 1, true, isSalvage ? 2 : 1);

            _bar = new TermRangeBar(accent) { CustomMinimumSize = new Vector2(0, 5), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            _inner.AddChild(_bar);
        }

        private static Button StepButton(Container parent, string text, int width, int height, int fontSize)
        {
            var btn = Ui.Button(parent, text);
            btn.CustomMinimumSize = new Vector2(width, height);
            btn.AddThemeFontSizeOverride("font_size", fontSize);
            btn.AddThemeStyleboxOverride("normal", MissionsPanel.MakeBox(new Color("1e251f"), Ui.Line, 1, 4, 2));
            btn.AddThemeStyleboxOverride("hover", MissionsPanel.MakeBox(new Color("2b3629"), Ui.Gold, 1, 4, 2));
            btn.AddThemeStyleboxOverride("pressed", MissionsPanel.MakeBox(new Color("384532"), Ui.Gold, 1, 4, 2));
            btn.AddThemeStyleboxOverride("disabled", MissionsPanel.MakeBox(InsetFill, new Color(Ui.Line, .5f), 1, 4, 2));
            return btn;
        }

        public void SetCompact(bool compact)
        {
            _pad.AddThemeConstantOverride("margin_top", compact ? 4 : 6);
            _pad.AddThemeConstantOverride("margin_bottom", compact ? 4 : 6);
            _inner.AddThemeConstantOverride("separation", compact ? 3 : 4);
            var h = compact ? 24 : 28;
            var smallW = compact ? 36 : 42;
            var bigW = compact ? 44 : 50;
            LowerButton.CustomMinimumSize = new Vector2(smallW, h);
            RaiseButton.CustomMinimumSize = new Vector2(smallW, h);
            LargeLowerButton.CustomMinimumSize = new Vector2(bigW, h);
            LargeRaiseButton.CustomMinimumSize = new Vector2(bigW, h);
            _proposedLabel.AddThemeFontSizeOverride("font_size", compact ? 13 : 15);
            _bar.CustomMinimumSize = new Vector2(0, compact ? 4 : 6);
        }

        public void Update(long initVal, long standVal, long propVal, string initStr, string standStr, string propStr,
            string changeStr, long change, string? subText, bool canEdit, string? disabledTip)
        {
            _canEdit = canEdit;
            _initialLabel.Text = $"Init {initStr}";
            _standingLabel.Text = standVal == initVal ? $"Standing {standStr}" : $"Standing {standStr} *";
            _standingLabel.AddThemeColorOverride("font_color", standVal > initVal ? PositiveColor : standVal < initVal ? DangerColor : Ui.Text);
            _proposedLabel.Text = propStr;
            _proposedLabel.AddThemeColorOverride("font_color", change != 0 ? Ui.Gold : _accent);
            _changeLabel.Text = changeStr;
            _changeLabel.AddThemeColorOverride("font_color", change > 0 ? Ui.Gold : change < 0 ? PositiveColor : Ui.Muted);
            if (_subLabel is not null && subText is not null) _subLabel.Text = subText;

            var border = change != 0 ? new Color(_accent, .75f) : Ui.Line;
            AddThemeStyleboxOverride("panel", MissionsPanel.MakeBox(change != 0 ? new Color("192119") : CardFill, border, 1, 0, 0));

            LowerButton.Disabled = !canEdit || propVal <= 0;
            RaiseButton.Disabled = !canEdit;
            LargeLowerButton.Disabled = !canEdit || propVal <= 0;
            LargeRaiseButton.Disabled = !canEdit;

            if (disabledTip is not null)
            {
                LowerButton.TooltipText = RaiseButton.TooltipText = LargeLowerButton.TooltipText = LargeRaiseButton.TooltipText = disabledTip;
            }
            else if (_term == NegotiationTerm.Salvage)
            {
                LowerButton.TooltipText = "Lower by 1 pick.";
                RaiseButton.TooltipText = "Raise by 1 pick.";
                LargeLowerButton.TooltipText = "Lower by 2 picks (100,000 C-bills value).";
                LargeRaiseButton.TooltipText = "Raise by 2 picks (100,000 C-bills value).";
            }
            else
            {
                var stepText = CBills(NegotiationTuning.CBillStep);
                var bigText = CBills(NegotiationTuning.LargeCBillStep);
                LowerButton.TooltipText = $"Lower by {stepText}.\nHold Shift for {bigText}.";
                RaiseButton.TooltipText = $"Raise by {stepText}.\nHold Shift for {bigText}.";
                LargeLowerButton.TooltipText = $"Lower by {bigText}.";
                LargeRaiseButton.TooltipText = $"Raise by {bigText}.";
            }

            _bar.SetValues(initVal, standVal, propVal);
        }

        public override void _GuiInput(InputEvent @event)
        {
            if (!_canEdit || @event is not InputEventMouseButton { Pressed: true } mb) return;
            if (mb.ButtonIndex == MouseButton.WheelUp) { _step(_term, 1, mb.ShiftPressed, 1); AcceptEvent(); }
            else if (mb.ButtonIndex == MouseButton.WheelDown) { _step(_term, -1, mb.ShiftPressed, 1); AcceptEvent(); }
        }
    }

    /// <summary>Micro-track comparing Initial (notch), Standing (base fill), and Proposed (gain extension or cut zone).</summary>
    private sealed partial class TermRangeBar(Color accent) : Control
    {
        private long _init, _stand, _prop;

        public void SetValues(long init, long stand, long prop)
        {
            _init = Math.Max(0, init);
            _stand = Math.Max(0, stand);
            _prop = Math.Max(0, prop);
            QueueRedraw();
        }

        public override void _Draw()
        {
            var rect = new Rect2(Vector2.Zero, Size);
            DrawRect(rect, InsetFill);
            var peak = Math.Max(Math.Max(_init, _stand), _prop);
            var scale = Math.Max(1.0, peak * 1.2);

            float X(long v) => (float)(v / scale) * Size.X;

            if (_prop >= _stand)
            {
                var standW = X(_stand);
                var propW = X(_prop);
                if (standW > 0.5f) DrawRect(new Rect2(0, 0, standW, Size.Y), new Color(accent, .55f));
                if (propW > standW + 0.5f) DrawRect(new Rect2(standW, 0, propW - standW, Size.Y), Ui.Gold);
            }
            else
            {
                var propW = X(_prop);
                var standW = X(_stand);
                if (propW > 0.5f) DrawRect(new Rect2(0, 0, propW, Size.Y), new Color(accent, .75f));
                if (standW > propW + 0.5f) DrawRect(new Rect2(propW, 0, standW - propW, Size.Y), new Color(DangerColor, .38f));
            }

            if (_init > 0)
            {
                var ix = Math.Clamp(X(_init), 1f, Size.X - 1f);
                DrawLine(new Vector2(ix, 0), new Vector2(ix, Size.Y), new Color(Ui.Text, .85f), 1.5f);
            }

            DrawRect(rect, new Color(Ui.Line, .8f), false, 1f);
        }
    }

    /// <summary>Synchronized dual proportional bar comparing Standing vs. Proposed contract composition on the same C-bill scale,
    /// with an Initial total-value reference hairline so value-neutral trades vs. net demands are instantly visible.</summary>
    private sealed partial class DualPackageBar : Control
    {
        private ContractTerms _initial = new(0, 0, 0);
        private ContractTerms _standing = new(0, 0, 0);
        private ContractTerms _proposal = new(0, 0, 0);

        public void SetTerms(ContractTerms initial, ContractTerms standing, ContractTerms proposal)
        {
            _initial = initial;
            _standing = standing;
            _proposal = proposal;
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (Size.X < 20 || Size.Y < 10) return;
            var maxVal = Math.Max(1L, Math.Max(Math.Max(_initial.Value, _standing.Value), _proposal.Value));
            var scale = maxVal * 1.05;
            const float labelW = 60f;
            var barX = labelW;
            var barW = Math.Max(10f, Size.X - labelW);
            const float gap = 4f;
            var topH = Math.Max(7f, (Size.Y - gap) * 0.44f);
            var botY = topH + gap;
            var botH = Math.Max(9f, Size.Y - botY);
            var font = ThemeDB.FallbackFont;
            const int fontSize = 9;
            var ascent = font.GetAscent(fontSize);

            DrawString(font, new Vector2(0, (topH + ascent) * 0.5f - 1f), "STANDING", HorizontalAlignment.Left, -1, fontSize, Ui.Muted);
            DrawString(font, new Vector2(0, botY + (botH + ascent) * 0.5f - 1f), "PROPOSED", HorizontalAlignment.Left, -1, fontSize,
                _proposal != _standing ? Ui.Gold : Ui.Text);

            void DrawStrip(float y, float h, ContractTerms terms, float alpha)
            {
                DrawRect(new Rect2(barX, y, barW, h), InsetFill);
                var x = barX;
                void Seg(long val, Color c)
                {
                    if (val <= 0) return;
                    var w = (float)(val / scale) * barW;
                    DrawRect(new Rect2(x, y, w, h), new Color(c, alpha));
                    if (x > barX + 0.5f) DrawLine(new Vector2(x, y), new Vector2(x, y + h), FrameFill, 1.5f);
                    x += w;
                }
                Seg(terms.Payment, PaymentColor);
                Seg(terms.SalvagePicks * NegotiationTuning.CBillsPerSalvagePick, SalvageColor);
                Seg(terms.InsuranceLimit, InsuranceColor);
                DrawRect(new Rect2(barX, y, barW, h), new Color(Ui.Line, .9f), false, 1f);
            }

            DrawStrip(0, topH, _standing, 0.72f);
            DrawStrip(botY, botH, _proposal, 1.0f);

            var standEnd = barX + (float)(_standing.Value / scale) * barW;
            var propEnd = barX + (float)(_proposal.Value / scale) * barW;
            if (propEnd > standEnd + 1f)
                DrawRect(new Rect2(standEnd, botY, propEnd - standEnd, botH), Ui.Gold, false, 1.5f);
            else if (propEnd < standEnd - 1f)
                DrawRect(new Rect2(propEnd, botY, standEnd - propEnd, botH), new Color(PositiveColor, .25f));

            var initX = Math.Clamp(barX + (float)(_initial.Value / scale) * barW, barX + 1f, Size.X - 1f);
            DrawLine(new Vector2(initX, 0), new Vector2(initX, Size.Y), new Color(Ui.Text, .65f), 1.2f);
        }
    }

    /// <summary>Phosphor HPG carrier oscilloscope driven strictly by the employer's discrete patience band (0 = flat line,
    /// 6 = calm steady carrier, lower active bands = increasingly tense high-frequency wave).</summary>
    private sealed partial class HpgSignalScope : Control
    {
        private int _band = 5;
        private Color _color = PositiveColor;
        private float _phase;

        public HpgSignalScope() => MouseFilter = MouseFilterEnum.Ignore;

        public void SetSignal(int band, Color color)
        {
            _band = Math.Clamp(band, 0, 6);
            _color = color;
            QueueRedraw();
        }

        public void Advance(float delta)
        {
            if (_band <= 0) return;
            var speed = 2.6f + (6 - _band) * 1.35f;
            _phase = (_phase + delta * speed) % Mathf.Tau;
            QueueRedraw();
        }

        public override void _Draw()
        {
            var rect = new Rect2(Vector2.Zero, Size);
            DrawRect(rect, new Color("0c130f"));
            var mid = Size.Y * 0.5f;
            DrawLine(new Vector2(1, mid), new Vector2(Size.X - 1, mid), new Color("1f3227"), 1f);

            const int samples = 24;
            var pts = new Vector2[samples];
            if (_band <= 0)
            {
                DrawLine(new Vector2(3, mid), new Vector2(Size.X - 3, mid), new Color(_color, .55f), 1.3f);
            }
            else
            {
                var amp = Math.Min(mid - 2.5f, 3.2f + (6 - _band) * 0.65f);
                var freq = 1.6f + (6 - _band) * 0.55f;
                var tension = Math.Max(0, 4 - _band) * 0.35f;
                for (var i = 0; i < samples; i++)
                {
                    var t = i / (float)(samples - 1);
                    var env = MathF.Sin(t * MathF.PI);
                    var wave = MathF.Sin(t * MathF.Tau * freq + _phase)
                        + tension * MathF.Sin(t * MathF.Tau * freq * 2.7f - _phase * 1.9f);
                    var y = Math.Clamp(mid - wave * amp * env, 2f, Size.Y - 2f);
                    pts[i] = new Vector2(2f + t * (Size.X - 4f), y);
                }
                DrawPolyline(pts, new Color(_color, .9f), 1.4f, antialiased: true);
            }

            DrawRect(rect, new Color("2a3d30"), false, 1f);
        }
    }

    /// <summary>Discrete stepped band meter driven strictly by the allowed band index (never raw numbers).</summary>
    private sealed partial class BandMeter(int segments) : Control
    {
        private int _filled;
        private Color _color = Ui.Muted;
        private bool _active;

        public void SetBand(int filled, Color color, bool active)
        {
            _filled = Math.Clamp(filled, 0, segments);
            _color = color;
            _active = active;
            QueueRedraw();
        }

        public override void _Draw()
        {
            const float gap = 3f;
            var segW = (Size.X - gap * (segments - 1)) / segments;
            if (segW <= 1f) return;
            for (var i = 0; i < segments; i++)
            {
                var rect = new Rect2(i * (segW + gap), 0, segW, Size.Y);
                var lit = _active && i < _filled;
                DrawRect(rect, lit ? _color : InsetFill);
                DrawRect(rect, lit ? new Color(_color, .95f) : _active && _filled == 0 ? new Color(_color, .55f) : Ui.Line, false, 1f);
            }
        }
    }

    /// <summary>Faction or party emblem artwork from Assets/Factions/ with fallback crest.</summary>
    private sealed partial class PartyEmblem : Control
    {
        private readonly TextureRect _image;
        private Party? _party;

        public PartyEmblem(int size = 28)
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

        public void SetIconSize(int size) => CustomMinimumSize = new Vector2(size, size);

        public void SetParty(Party party)
        {
            _party = party;
            _image.Texture = Ui.LoadTexture(MissionsPanel.EmblemPath(party));
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_party is null || _image.Texture is not null) return;
            var color = MissionsPanel.PartyColor(_party);
            DrawRect(new Rect2(1, 1, Size.X - 2, Size.Y - 2), new Color(color, .18f));
            DrawRect(new Rect2(1, 1, Size.X - 2, Size.Y - 2), new Color(color, .75f), false, 1f);
        }
    }
}
