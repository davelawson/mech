using Godot;
using System.Globalization;

namespace Mech;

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
    public string HintText => _acceptHint.Text;
    /// <summary>The viewed offer's status line, such as "AVAILABLE OFFER · NEGOTIATIONS BROKEN OFF".</summary>
    public string StatusText => _status.Text;
    public Label MissionName { get; private set; } = null!;
    /// <summary>The list button of the offer shown in the details.</summary>
    public Button? ViewedButton => _missionButtons.FirstOrDefault(button => button.ButtonPressed);
    public IReadOnlyList<Button> MissionButtons => _missionButtons;
    private readonly List<Button> _missionButtons = [];
    private Campaign _campaign = null!;
    private MissionBoard _board = null!;
    private string? _viewedId;
    /// <summary>The available offer last shown in the details, or null when the current mission or nothing was shown.</summary>
    private MissionOffer? _viewedOffer;
    private PanelContainer _panel = null!;
    private VBoxContainer _index = null!;
    private Label _status = null!;
    private Label _briefing = null!;
    private Label _terms = null!;
    public string TermsText => _terms.Text;
    private Label _acceptHint = null!;
    private HFlowContainer _reputation = null!;
    public IReadOnlyList<Label> ReputationLabels => _reputation.GetChildren().OfType<Label>().Skip(1).ToArray();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0, 0, 0, .65f), MouseFilter = MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(shade);
        _panel = new PanelContainer(); _panel.AddThemeStyleboxOverride("panel", Ui.Box(new Color("25291f"), Ui.Gold, 2)); AddChild(_panel);
        var body = new VBoxContainer(); body.AddThemeConstantOverride("separation", 12); _panel.AddChild(body);
        var top = new HBoxContainer(); body.AddChild(top);
        var heading = Ui.Label(top, "MISSION OFFERS", 22, Ui.Gold); heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CloseButton = Ui.Sound(Ui.Button(top, "Back to office"), Cue.UiCancel); CloseButton.CustomMinimumSize = new Vector2(135, 38);
        CloseButton.Pressed += () => Closed?.Invoke();
        _reputation = new HFlowContainer(); _reputation.AddThemeConstantOverride("h_separation", 18); body.AddChild(_reputation);
        var content = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; content.AddThemeConstantOverride("separation", 24); body.AddChild(content);
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(205, 0) }; content.AddChild(left);
        _index = RosterUi.Scroll(left);
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; right.AddThemeConstantOverride("separation", 10); content.AddChild(right);
        var details = RosterUi.Scroll(right);
        _status = RosterUi.Text(details, "", 12, Ui.Muted);
        MissionName = RosterUi.Text(details, "", 26, Ui.Gold);
        _briefing = RosterUi.Text(details, "", 16);
        _terms = RosterUi.Text(details, "", 15);
        _acceptHint = RosterUi.Text(right, "", 12, Ui.Muted);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End }; actions.AddThemeConstantOverride("separation", 8); right.AddChild(actions);
        NegotiateButton = Ui.Button(actions, "Negotiate Terms"); NegotiateButton.CustomMinimumSize = new Vector2(165, 42);
        NegotiateButton.Pressed += () => { if (_viewedId is not null) NegotiateRequested?.Invoke(_viewedId); };
        AbandonButton = Ui.Button(actions, "Abandon Mission"); AbandonButton.CustomMinimumSize = new Vector2(165, 42);
        AbandonButton.Pressed += () => AbandonRequested?.Invoke();
        _panel.MinimumSizeChanged += () => Callable.From(Layout).CallDeferred();
        Resized += Layout; Layout(); Hide();
    }

    public void Open(Campaign campaign)
    {
        _campaign = campaign;
        var board = _board = campaign.Missions;
        _board.MarkOffersSeen();
        _viewedId = board.SelectedMissionId ?? board.Available.FirstOrDefault()?.Id; _viewedOffer = null;
        Show(); Refresh();
        (_missionButtons.FirstOrDefault(button => button.ButtonPressed) ?? CloseButton).CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Redraws the board; <paramref name="campaign"/> replaces the one shown, as a joined player's copy is replaced on each sync.</summary>
    public void Refresh(Campaign? campaign = null)
    {
        if (campaign is not null) { _campaign = campaign; _board = campaign.Missions; }
        var withdrawn = _viewedOffer is { } viewed && _board.Find(viewed.Id) is null ? viewed : null;
        RosterUi.Clear(_reputation);
        Ui.Label(_reputation, "REPUTATION", 12, Ui.Muted);
        foreach (var faction in Factions.All)
        {
            var label = Ui.Label(_reputation, $"{faction.Name} · {_campaign.Reputation.Text(faction.Faction)}", 13, TierColor(_campaign.Reputation.Tier(faction.Faction)));
            label.TooltipText = "Standing from −100 to +100. Successful, honorable work raises it.";
            label.MouseFilter = MouseFilterEnum.Pass;
        }
        RosterUi.Clear(_index); _missionButtons.Clear();
        // A withdrawn offer returns to the top of the list; an abandoned mission is gone, so fall back to the oldest offer.
        if (withdrawn is not null) _viewedId = _board.Available.FirstOrDefault()?.Id ?? _board.Current?.Id;
        else if (_viewedId is null || _board.Find(_viewedId) is null) _viewedId = _board.Current?.Id ?? _board.Available.FirstOrDefault()?.Id;
        if (_board.Current is { } current)
        {
            RosterUi.Text(_index, "CURRENT MISSION", 12, Ui.Gold);
            AddMission(current);
        }
        RosterUi.Text(_index, "AVAILABLE OFFERS", 12, Ui.Muted);
        foreach (var offer in _board.Available) AddMission(offer);
        if (!_board.Available.Any()) RosterUi.Text(_index, "No other offers available.", 13, Ui.Muted);
        ShowDetails(); Layout();
        if (withdrawn is not null) OfferWithdrawn?.Invoke(withdrawn);
    }

    private void AddMission(MissionOffer offer)
    {
        var button = Ui.Button(_index, $"{offer.Name}\n{offer.Employer.ShortName} vs. {offer.Opponent.ShortName}"); button.CustomMinimumSize = new Vector2(0, 48);
        button.TooltipText = $"Posted {DateText(offer.Posted)}\n{offer.Employer.Name}{Standing(offer.Employer)} vs. {offer.Opponent.Name}{Standing(offer.Opponent)}";
        button.ToggleMode = true; button.ButtonPressed = offer.Id == _viewedId;
        button.Pressed += () =>
        {
            _viewedId = offer.Id;
            foreach (var item in _missionButtons) item.SetPressedNoSignal(item == button);
            ShowDetails();
        };
        _missionButtons.Add(button);
    }

    private void ShowDetails()
    {
        var offer = _viewedId is null ? null : _board.Find(_viewedId);
        var isCurrent = offer is not null && offer.Id == _board.SelectedMissionId;
        _viewedOffer = isCurrent ? null : offer;
        var negotiation = offer is null || isCurrent ? null : _board.NegotiationFor(offer.Id, _campaign.Reputation);
        var closed = negotiation?.Closed == true;
        _status.Text = isCurrent ? "CURRENT MISSION · ACCEPTED" : closed ? "AVAILABLE OFFER · NEGOTIATIONS BROKEN OFF"
            : negotiation?.Open == true ? "AVAILABLE OFFER · NEGOTIATING" : "AVAILABLE OFFER";
        MissionName.Text = offer?.Name ?? "No missions available";
        _briefing.Text = offer is null ? "Check the phone again when new offers arrive." : $"{offer.Briefing}\n\nOBJECTIVE\n{offer.Objective}";
        _terms.Text = offer is null ? "" : Terms(negotiation?.Standing.ApplyTo(offer) ?? offer, isCurrent)
            + (negotiation is { } shown && shown.Standing != shown.Initial ? $"\nINITIAL TERMS  {TermsLine(shown.Initial)}" : "");
        var held = _board.Current is not null;
        NegotiateButton.Visible = offer is not null && !isCurrent;
        NegotiateButton.Disabled = held || closed;
        NegotiateButton.TooltipText = held ? "Abandon the current mission before negotiating another offer." : closed ? "You walked away from this offer."
            : LeaderControls ? "Negotiate the payment, salvage and insurance, then accept the mission." : "Follow the leader's negotiation.";
        AbandonButton.Visible = isCurrent; AbandonButton.Disabled = !LeaderControls;
        AbandonButton.TooltipText = LeaderControls ? "" : "Only the leader abandons missions.";
        _acceptHint.Text = isCurrent ? "Mission accepted. You can continue browsing other offers."
            : held ? "Abandon your current mission before negotiating or accepting another offer."
            : closed ? "You walked away from this offer. It can no longer be accepted."
            : LeaderControls ? "Negotiate the terms to undertake this mission." : "Only the leader negotiates and accepts missions.";
        RosterUi.TrapFocus(this);
    }

    private static string TermsLine(ContractTerms terms) =>
        $"{CBills(terms.Payment)} · {terms.SalvagePicks} {(terms.SalvagePicks == 1 ? "pick" : "picks")} · insurance up to {CBills(terms.InsuranceLimit)}";

    private string Terms(MissionOffer offer, bool isCurrent)
    {
        var travel = _campaign.TravelDaysTo(offer.SystemId);
        var deadline = isCurrent ? DateText(_board.Deadline!.Value)
            : _campaign.DeadlineDays(offer) is { } days ? $"{days} days after acceptance" : "Unreachable";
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

    private static string CBills(long amount) => $"{amount.ToString("N0", CultureInfo.InvariantCulture)} C-bills";
    private static string DateText(DateOnly date) => date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();

    private void Layout()
    {
        if (_panel is null) return;
        var width = Math.Min(960, Size.X - 48); var height = Math.Min(600, Size.Y - 48);
        Ui.Place(_panel, (Size.X - width) / 2, (Size.Y - height) / 2, width, height);
    }
}
