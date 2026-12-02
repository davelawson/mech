using Godot;
using System.Globalization;

namespace Mech;

/// <summary>A negotiable term of a contract, in the order the negotiation panel lists them.</summary>
public enum NegotiationTerm { Payment, Salvage, Insurance }

/// <summary>Negotiating one offer's terms (docs/negotiation.md), over the mission board. A table compares the initial, standing and
/// proposed terms; steppers set the proposal, 10,000 C-bills at a time or 100,000 with Shift held. The employer's patience, the last
/// answer and the proposal's chances are given in words. Only the leader acts; the other players follow it read-only.</summary>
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
    /// <summary>Each term's lower and raise buttons.</summary>
    public IReadOnlyDictionary<NegotiationTerm, (Button Lower, Button Raise)> Steppers => _steppers;
    /// <summary>The terms the leader is about to propose.</summary>
    public ContractTerms Proposal { get; private set; } = new(0, 0, 0);
    public string? OfferId => _negotiation?.Offer.Id;
    public string PatienceText => _patience.Text;
    public string LastResultText => _lastResult.Text;
    public string AcceptanceText => _acceptance.Text;
    public string CostText => _cost.Text;
    public string HintText => _hint.Text;
    /// <summary>A row's text, cell by cell: the term, its initial, standing and proposed values, and the proposal's change.</summary>
    public string[] Row(NegotiationTerm term) => [.. _rows[term].Select(label => label.Text)];

    private readonly Dictionary<NegotiationTerm, (Button Lower, Button Raise)> _steppers = [];
    private readonly Dictionary<NegotiationTerm, Label[]> _rows = [];
    private Label[] _valueRow = [];
    private Negotiation? _negotiation;
    private bool _held;
    private PanelContainer _panel = null!;
    private Label _parties = null!, _patience = null!, _rounds = null!, _lastResult = null!, _acceptance = null!, _cost = null!, _hint = null!;
    /// <summary>The stepper's two buttons and their gaps, beside the proposed value.</summary>
    private const int StepperExtra = 2 * 40 + 2 * 8;
    private const int TermWidth = 130, ValueWidth = 150, ChangeWidth = 110, RowHeight = 32;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0, 0, 0, .55f), MouseFilter = MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(shade);
        _panel = new PanelContainer(); _panel.AddThemeStyleboxOverride("panel", Ui.Box(new Color("25291f"), Ui.Gold, 2)); AddChild(_panel);
        var body = new VBoxContainer(); body.AddThemeConstantOverride("separation", 8); _panel.AddChild(body);

        var top = new HBoxContainer(); body.AddChild(top);
        var titles = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; titles.AddThemeConstantOverride("separation", 2); top.AddChild(titles);
        Ui.Label(titles, "CONTRACT NEGOTIATION", 12, Ui.Muted);
        Heading = Ui.Label(titles, "", 22, Ui.Gold); Heading.ClipText = true;
        _parties = Ui.Label(titles, "", 14, Ui.Muted); _parties.ClipText = true;
        CloseButton = Ui.Sound(Ui.Button(top, "Back to offers"), Cue.UiCancel); CloseButton.CustomMinimumSize = new Vector2(150, 38);
        CloseButton.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        CloseButton.Pressed += () => Closed?.Invoke();

        // The terms table: what the offer posted, what stands now, and what the leader proposes.
        var table = new VBoxContainer(); table.AddThemeConstantOverride("separation", 4); body.AddChild(table);
        Cells(table, Ui.Muted, 12, "TERM", "INITIAL", "STANDING", "PROPOSAL", "CHANGE");
        Rule(table);
        foreach (var term in Enum.GetValues<NegotiationTerm>()) _rows[term] = TermRow(table, term);
        Rule(table);
        _valueRow = Cells(table, Ui.Muted, 14, "Value", "", "", "", "");

        // The employer's side, in words: patience, the last answer, and this proposal's chances.
        var reading = new HBoxContainer(); reading.AddThemeConstantOverride("separation", 16); body.AddChild(reading);
        var employer = Card(reading, "EMPLOYER");
        _patience = Ui.Label(employer, "", 20, Ui.Gold);
        _rounds = Ui.Label(employer, "", 13, Ui.Muted);
        var answer = Card(reading, "LAST PROPOSAL");
        _lastResult = Ui.Label(answer, "", 20);
        Ui.Label(answer, "", 13);
        var chances = Card(reading, "THIS PROPOSAL");
        _acceptance = Ui.Label(chances, "", 16);
        _cost = Ui.Label(chances, "", 16);

        _hint = RosterUi.Text(body, "", 13, Ui.Muted); _hint.SizeFlagsVertical = SizeFlags.ExpandFill; _hint.VerticalAlignment = VerticalAlignment.Bottom;
        var actions = new HBoxContainer(); actions.AddThemeConstantOverride("separation", 10); body.AddChild(actions);
        ResetButton = Ui.Sound(Ui.Button(actions, "Reset"), Cue.UiCancel); ResetButton.CustomMinimumSize = new Vector2(110, 44);
        ResetButton.Pressed += ResetProposal;
        ProposeButton = Ui.Silent(Ui.Button(actions, "Propose Terms")); ProposeButton.CustomMinimumSize = new Vector2(160, 44);
        ProposeButton.Pressed += () => { if (_negotiation is { } negotiation) ProposeRequested?.Invoke(negotiation.Offer.Id, Proposal); };
        actions.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        WalkAwayButton = Ui.Button(actions, "Walk Away"); WalkAwayButton.CustomMinimumSize = new Vector2(130, 44);
        WalkAwayButton.Pressed += () => { if (_negotiation is { } negotiation) WalkAwayRequested?.Invoke(negotiation.Offer.Id); };
        AcceptButton = Ui.Sound(Ui.Button(actions, "Accept Mission"), Cue.UiConfirm); AcceptButton.CustomMinimumSize = new Vector2(165, 44);
        AcceptButton.Pressed += () => { if (_negotiation is { } negotiation) AcceptRequested?.Invoke(negotiation.Offer.Id); };

        _panel.MinimumSizeChanged += () => Callable.From(Layout).CallDeferred();
        Resized += Layout; Layout(); Hide();
    }

    private static Label[] Cells(Container parent, Color color, int size, params string[] texts)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, size > 12 ? RowHeight : 0) }; row.AddThemeConstantOverride("separation", 8); parent.AddChild(row);
        var labels = new Label[texts.Length];
        for (var i = 0; i < texts.Length; i++)
        {
            labels[i] = Ui.Label(row, texts[i], size, i == 0 && size > 12 ? Ui.Text : color);
            labels[i].CustomMinimumSize = new Vector2(i == 0 ? TermWidth : i == 4 ? ChangeWidth : ValueWidth + (i == 3 ? StepperExtra : 0), 0);
            labels[i].SizeFlagsHorizontal = SizeFlags.ExpandFill;
            labels[i].HorizontalAlignment = i is 0 ? HorizontalAlignment.Left : i == 3 ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        }
        return labels;
    }

    /// <summary>A term's row: its name, initial and standing values, a stepper around the proposed value, and the change proposed.</summary>
    private Label[] TermRow(Container parent, NegotiationTerm term)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, RowHeight) }; row.AddThemeConstantOverride("separation", 8); parent.AddChild(row);
        Label Cell(Node holder, int width, HorizontalAlignment align, int size = 15, Color? color = null)
        {
            var label = Ui.Label(holder, "", size, color); label.CustomMinimumSize = new Vector2(width, 0); label.HorizontalAlignment = align;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill; return label;
        }
        var name = Cell(row, TermWidth, HorizontalAlignment.Left); name.Text = term.ToString();
        var initial = Cell(row, ValueWidth, HorizontalAlignment.Right, 15, Ui.Muted);
        var standing = Cell(row, ValueWidth, HorizontalAlignment.Right);
        // The stepper spans the proposal column, its buttons at either edge.
        var stepper = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; stepper.AddThemeConstantOverride("separation", 8); row.AddChild(stepper);
        var lower = Ui.Button(stepper, "−"); lower.CustomMinimumSize = new Vector2(40, 32);
        var proposed = Cell(stepper, ValueWidth, HorizontalAlignment.Center, 16, Ui.Gold);
        var raise = Ui.Button(stepper, "+"); raise.CustomMinimumSize = new Vector2(40, 32);
        lower.Pressed += () => Step(term, -1, Input.IsKeyPressed(Key.Shift));
        raise.Pressed += () => Step(term, 1, Input.IsKeyPressed(Key.Shift));
        _steppers[term] = (lower, raise);
        var change = Cell(row, ChangeWidth, HorizontalAlignment.Right);
        return [name, initial, standing, proposed, change];
    }

    private static string StepText(NegotiationTerm term) => term == NegotiationTerm.Salvage ? "1 pick" : CBills(NegotiationTuning.CBillStep);

    private static void Rule(Container parent) => parent.AddChild(new ColorRect { Color = Ui.Line, CustomMinimumSize = new Vector2(0, 1) });

    private static VBoxContainer Card(Container parent, string title)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; card.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Line)); parent.AddChild(card);
        var body = new VBoxContainer(); body.AddThemeConstantOverride("separation", 4); card.AddChild(body);
        Ui.Label(body, title, 12, Ui.Muted);
        return body;
    }

    /// <summary>Opens on an offer's negotiation, proposing its standing terms.</summary>
    public void Open(Campaign campaign, string offerId)
    {
        Show(); Refresh(campaign, offerId);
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
        var offer = negotiation.Offer;
        Heading.Text = offer.Name;
        _parties.Text = $"{offer.Employer.Name}{Standing(campaign, offer.Employer)} vs. {offer.Opponent.Name} · {offer.KindText} · {StarChart.Instance[offer.SystemId].Name}";
        _patience.Text = negotiation.PatienceWord;
        _rounds.Text = negotiation.Rounds switch { 0 => "No proposals made", 1 => "1 proposal made", var count => $"{count} proposals made" };
        _lastResult.Text = negotiation.LastResult switch { NegotiationResult.Accepted => "Accepted", NegotiationResult.Refused => "Refused", _ => "None yet" };
        _lastResult.AddThemeColorOverride("font_color", negotiation.LastResult switch
        {
            NegotiationResult.Accepted => new Color("8fc77e"), NegotiationResult.Refused => new Color("e07a5a"), _ => Ui.Muted,
        });
        Proposal = negotiation.Standing;
        ShowProposal();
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

    private bool CanEdit => LeaderControls && !_held && _negotiation is { CanPropose: true };

    private void ShowProposal()
    {
        if (_negotiation is not { } negotiation) return;
        var (initial, standing, proposal) = (negotiation.Initial, negotiation.Standing, Proposal);
        void Fill(NegotiationTerm term, Func<ContractTerms, long> value, Func<long, string> text)
        {
            var cells = _rows[term];
            cells[1].Text = text(value(initial)); cells[2].Text = text(value(standing)); cells[3].Text = text(value(proposal));
            var change = value(proposal) - value(standing);
            cells[4].Text = change == 0 ? "—" : (change > 0 ? "+" : "−") + text(Math.Abs(change));
            cells[4].AddThemeColorOverride("font_color", change == 0 ? Ui.Muted : Ui.Gold);
            var (lower, raise) = _steppers[term];
            lower.Disabled = !CanEdit || value(proposal) <= 0; raise.Disabled = !CanEdit;
            var tooltip = TermTooltip();
            if (tooltip is not null) lower.TooltipText = raise.TooltipText = tooltip;
            else
            {
                var bigStep = term == NegotiationTerm.Salvage ? "" : $"\nHold Shift for {CBills(NegotiationTuning.LargeCBillStep)}.";
                lower.TooltipText = $"Lower by {StepText(term)}.{bigStep}"; raise.TooltipText = $"Raise by {StepText(term)}.{bigStep}";
            }
        }
        Fill(NegotiationTerm.Payment, terms => terms.Payment, amount => CBills(amount));
        Fill(NegotiationTerm.Salvage, terms => terms.SalvagePicks, picks => Picks(picks));
        Fill(NegotiationTerm.Insurance, terms => terms.InsuranceLimit, amount => CBills(amount));
        _valueRow[1].Text = CBills(initial.Value); _valueRow[2].Text = CBills(standing.Value); _valueRow[3].Text = CBills(proposal.Value);
        var difference = proposal.Value - standing.Value;
        _valueRow[4].Text = difference == 0 ? "—" : (difference > 0 ? "+" : "−") + CBills(Math.Abs(difference));

        var refusal = negotiation.Refusal(proposal);
        var changed = proposal != standing;
        if (negotiation.Closed || negotiation.Exhausted || _held || !changed) { _acceptance.Text = "Acceptance  —"; _cost.Text = "Patience cost  —"; }
        else
        {
            var assessment = negotiation.Assess(proposal);
            _acceptance.Text = $"Acceptance  {assessment.AcceptanceWord}";
            _cost.Text = $"Patience cost  {assessment.CostWord}";
        }
        ResetButton.Disabled = !CanEdit || !changed;
        ProposeButton.Disabled = !CanEdit || refusal is not null;
        ProposeButton.TooltipText = TermTooltip() ?? refusal ?? "Put these terms to the employer.";
        WalkAwayButton.Disabled = !LeaderControls || _held || negotiation.Closed;
        WalkAwayButton.TooltipText = !LeaderControls ? "Only the leader negotiates." : "Break off negotiations: the offer stays on the board, but can no longer be accepted.";
        AcceptButton.Disabled = !LeaderControls || _held || negotiation.Closed;
        AcceptButton.TooltipText = !LeaderControls ? "Only the leader accepts missions." : _held ? "Abandon the current mission before accepting another offer."
            : changed ? "Accept the standing terms, not this proposal, and return to the office." : "Accept the standing terms and return to the office.";
        _hint.Text = !LeaderControls ? "The leader is negotiating these terms."
            : _held ? "Abandon your current mission before negotiating or accepting another offer."
            : negotiation.Closed ? "You walked away from this offer. It can no longer be accepted."
            : negotiation.Exhausted ? "The employer's patience is exhausted: accept the standing terms or walk away."
            : "Set the terms with − and + (hold Shift for bigger steps), then propose them. Every proposal uses up patience, whatever the answer.";
        RosterUi.TrapFocus(this);
    }

    private string? TermTooltip() => !LeaderControls ? "Only the leader negotiates." : _held ? "Abandon the current mission before negotiating." : null;

    private static string Standing(Campaign campaign, Party party) => party.Faction is { } faction ? $" ({campaign.Reputation.Text(faction)})" : "";
    private static string CBills(long amount) => $"{amount.ToString("N0", CultureInfo.InvariantCulture)} C-bills";
    private static string Picks(long picks) => $"{picks} {(picks == 1 ? "pick" : "picks")}";

    private void Layout()
    {
        if (_panel is null) return;
        // As tall as its contents, so a large window shows no empty band above the actions.
        var width = Math.Min(960, Size.X - 48); var height = Math.Min(_panel.GetCombinedMinimumSize().Y + 24, Size.Y - 48);
        Ui.Place(_panel, (Size.X - width) / 2, (Size.Y - height) / 2, width, height);
    }
}
