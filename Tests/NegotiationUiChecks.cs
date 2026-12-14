using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>The negotiation panel (docs/negotiation.md): stepping terms on the 10,000 C-bill grid (100,000 with Shift), Reset,
    /// proposing, walking away, accepting the standing terms, and the warnings before accepting or letting time pass ends other
    /// negotiations. Follows TestMissionsUi, with no mission held.</summary>
    private async Task TestNegotiationUi()
    {
        var office = _app.Office; var missions = _app.Missions; var panel = _app.Negotiation;
        _app.ShowOffice(); await Frames();
        var board = _app.State.Missions;
        Check(board.Current is null, "negotiation checks start with no mission held");
        await Click(office.PhoneButton);
        var offer = board.Available[0];
        Check(missions.MissionName.Text == offer.Name && missions.NegotiateButton.Visible && !missions.NegotiateButton.Disabled,
            "an available offer is negotiated from the board");
        await Click(missions.NegotiateButton);
        Check(panel.Visible && missions.Visible && _app.Navigation.CurrentScreen == CommandScreen.Negotiation && panel.Heading.Text == offer.Name
            && panel.Proposal == ContractTerms.Of(offer) && panel.ProposeButton.Disabled && panel.ResetButton.Disabled
            && panel.PatienceText == NegotiationTuning.PatienceWord(Negotiation.InitialPatienceFor(offer.Employer, _app.State.Reputation))
            && panel.LastResultText == "None yet" && panel.AcceptanceText == "Acceptance  —",
            "the negotiation opens over the board on the offer's own terms, with the employer's patience in words");
        Check(panel.Row(NegotiationTerm.Payment)[1] == Money(offer.Payment) && panel.Row(NegotiationTerm.Payment)[2] == Money(offer.Payment)
            && panel.Row(NegotiationTerm.Payment)[4] == "—", "the table lists the initial, standing and proposed terms");

        var staff = _app.State.Roster!;
        staff.Appoint(new("advisor", "Test", "mara-vale", OfficerPost.Negotiator, ["Intelligence Network", "Read the Room"]));
        panel.Refresh(_app.State); await Frames();
        await Click(panel.Steppers[NegotiationTerm.Payment].Raise);
        var terms = board.NegotiationFor(offer.Id, _app.State.Reputation);
        var intel = MissionsPanel.OppositionDetails(offer, offer.OppositionParts[0].Name, staff);
        Check(panel.PatienceText == $"{terms.Patience:0.##}" && panel.AcceptanceText == $"Acceptance  {(1 - terms.Assess(panel.Proposal).RefusalChance) * 100:0.##}%"
            && intel.Contains(UnitCatalog.Spec(offer.Opposition[0].MechId).DisplayName), "negotiator reveals actual opposition, patience and live acceptance odds");
        staff.DismissOfficer("advisor"); panel.Refresh(_app.State); await Frames();

        // Steps land on the 10,000 C-bill grid; Shift makes them 100,000.
        var grid = NegotiationTuning.CBillStep;
        var raised = offer.Payment / grid * grid + grid;
        await Click(panel.Steppers[NegotiationTerm.Payment].Raise);
        Check(panel.Proposal.Payment == raised && panel.Row(NegotiationTerm.Payment)[3] == Money(raised)
            && panel.Row(NegotiationTerm.Payment)[4] == "+" + Money(raised - offer.Payment), "+ raises payment to the next 10,000 C-bills");
        var assessment = board.NegotiationFor(offer.Id, _app.State.Reputation).Assess(panel.Proposal);
        Check(!panel.ProposeButton.Disabled && !panel.ResetButton.Disabled && panel.AcceptanceText == $"Acceptance  {assessment.AcceptanceWord}"
            && panel.CostText == $"Patience cost  {assessment.CostWord}" && !panel.AcceptanceText.Contains('%') && !panel.CostText.Contains('%'),
            "a proposal shows its chance of acceptance and patience cost only in words");
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = true });
        await Click(panel.Steppers[NegotiationTerm.Insurance].Raise);
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = false });
        var insured = offer.InsuranceLimit / grid * grid + NegotiationTuning.LargeCBillStep;
        Check(panel.Proposal.InsuranceLimit == insured, "Shift and + raise the insurance limit by 100,000 C-bills");
        await Click(panel.Steppers[NegotiationTerm.Insurance].Lower);
        Check(panel.Proposal.InsuranceLimit == insured - grid, "− lowers it by 10,000 C-bills");
        await Click(panel.Steppers[NegotiationTerm.Salvage].Raise);
        Check(panel.Proposal.SalvagePicks == offer.SalvagePicks + 1, "salvage moves a pick at a time");
        await Click(panel.LargeSteppers[NegotiationTerm.Salvage].Raise);
        Check(panel.Proposal.SalvagePicks == offer.SalvagePicks + 3, "+2 salvage raises by two picks");
        await Click(panel.LargeSteppers[NegotiationTerm.Salvage].Lower);
        Check(panel.Proposal.SalvagePicks == offer.SalvagePicks + 1, "−2 salvage lowers by two picks");
        await Click(panel.ResetButton);
        Check(panel.Proposal == ContractTerms.Of(offer) && panel.ResetButton.Disabled && panel.ProposeButton.Disabled,
            "Reset returns the proposal to the standing terms");

        // Large C-bill steppers move by 100,000 on the 10,000 grid without Shift.
        var bigPay = offer.Payment / grid * grid + NegotiationTuning.LargeCBillStep;
        await Click(panel.LargeSteppers[NegotiationTerm.Payment].Raise);
        Check(panel.Proposal.Payment == bigPay, "+100k raises payment by 100,000 C-bills on the 10,000 grid");
        await Click(panel.ResetButton);

        // Even-trade shortcuts restructure the package at zero extra demand (Certain acceptance).
        Check(!string.IsNullOrWhiteSpace(panel.LiaisonQuoteText), "the employer liaison displays a faction wire quote");
        if (!panel.TradePayToSalvageButton.Disabled)
        {
            await Click(panel.TradePayToSalvageButton);
            Check(panel.Proposal.SalvagePicks == offer.SalvagePicks + 1 && panel.Proposal.Value <= ContractTerms.Of(offer).Value
                && panel.AcceptanceText == "Acceptance  Certain" && !panel.ProposeButton.Disabled
                && (panel.ClassificationText == "EVEN TRADE" || panel.ClassificationText == "CONCESSION"),
                "Pay → +1 Salv restructures into salvage with Certain acceptance");
            await Click(panel.TradeSalvageToPayButton);
            Check(panel.Proposal.SalvagePicks == offer.SalvagePicks && panel.Proposal.Value <= ContractTerms.Of(offer).Value,
                "Salv → +Pay trades salvage back into payment without adding demand");
            await Click(panel.ResetButton);
        }
        if (!panel.TradePayToInsuranceButton.Disabled)
        {
            await Click(panel.TradePayToInsuranceButton);
            Check(panel.Proposal.InsuranceLimit > offer.InsuranceLimit && panel.Proposal.Payment < offer.Payment
                && panel.Proposal.Value <= ContractTerms.Of(offer).Value && panel.AcceptanceText == "Acceptance  Certain",
                "Pay → Ins shifts value into insurance at zero extra demand");
            await Click(panel.TradeInsuranceToPayButton);
            Check(panel.Proposal.Value <= ContractTerms.Of(offer).Value, "Ins → Pay shifts insurance back into payment");
            await Click(panel.ResetButton);
        }

        await Click(panel.Steppers[NegotiationTerm.Payment].Raise);
        await Click(panel.ProposeButton);
        var negotiation = board.NegotiationFor(offer.Id, _app.State.Reputation);
        Check(negotiation.Open && negotiation.Rounds == 1 && panel.Visible && panel.Proposal == negotiation.Standing
            && panel.LastResultText == (negotiation.LastResult == NegotiationResult.Accepted ? "Accepted" : "Refused")
            && panel.PatienceText == negotiation.PatienceWord
            && panel.LedgerLines.Count == 1 && panel.LedgerLines[0].StartsWith("R1", StringComparison.Ordinal),
            "proposing puts the terms to the employer, shows the answer and records the round in the ledger");
        Check(panel.Row(NegotiationTerm.Payment)[2] == Money(negotiation.Standing.Payment), "the standing column follows the answer");
        await Click(panel.Steppers[NegotiationTerm.Salvage].Raise);
        await Capture("negotiation");
        await PressKey(Key.Escape);
        Check(!panel.Visible && missions.Visible && missions.StatusText == "AVAILABLE OFFER · NEGOTIATING"
            && missions.TermsText.Contains($"PAYMENT  {Money(negotiation.Standing.Payment)}") && missions.NegotiateButton.HasFocus(),
            "back returns to the board, which shows the standing terms");
        await Click(missions.NegotiateButton);
        Check(panel.LedgerLines.Count == 1 && panel.LedgerLines[0].StartsWith("R1", StringComparison.Ordinal),
            "reopening the negotiation preserves its session round ledger");
        await PressKey(Key.Escape);

        // A second offer: walk away from it, with confirmation.
        var second = board.Available[1];
        missions.MissionButtons[1].EmitSignal(BaseButton.SignalName.Pressed);
        await Click(missions.NegotiateButton);
        await Click(panel.WalkAwayButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Walk away?" && !board.WalkedAway(second.Id), "walking away asks for confirmation");
        await Click(DialogButton("Walk Away"));
        Check(board.WalkedAway(second.Id) && board.Find(second.Id) is not null && !panel.Visible && missions.Visible && missions.NegotiateButton.Disabled
            && missions.StatusText.EndsWith("NEGOTIATIONS BROKEN OFF") && missions.HintText.Contains("can no longer be accepted"),
            "an offer walked away from stays listed but cannot be negotiated or accepted");

        // A third offer is negotiated too; accepting it warns that the first negotiation ends.
        var third = board.Available[2];
        missions.MissionButtons[2].EmitSignal(BaseButton.SignalName.Pressed);
        await Click(missions.NegotiateButton);
        await Click(panel.Steppers[NegotiationTerm.Insurance].Raise);
        await Click(panel.ProposeButton);
        var thirdTerms = board.NegotiationFor(third.Id, _app.State.Reputation).Standing;
        await Click(panel.AcceptButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Accept mission?" && board.Current is null, "accepting warns when other negotiations are open");
        await Click(DialogButton("Accept Mission"));
        Check(board.Current is { } held && held.Id == third.Id && ContractTerms.Of(held) == thirdTerms && board.WalkedAway(offer.Id)
            && !panel.Visible && !missions.Visible && office.Visible, "accepting takes the standing terms, ends the other negotiation and returns to the office");
        var travel = _app.State.Travel;
        if (third.SystemId != travel.OrbitSystemId)
        {
            Check(_app.Dialog.Visible && _app.Dialog.Heading == "Set course?" && _app.Dialog.Body.Contains(StarChart.Instance[third.SystemId].Name),
                "accepting a mission in another system offers to set a course for it");
            await Click(DialogButton("Set Course"));
            Check(!_app.Dialog.Visible && travel.InOrbit && travel.Journey?[^1] == third.SystemId && travel.Candidate is null,
                "Set Course embarks on a journey to the mission's system, departing the next day");
            _app.State.CancelJourney(); _app.ShowOffice(); await Frames();
        }
        else Check(!_app.Dialog.Visible, "no course is offered for a mission in the system already orbited");

        // Holding a contract, no offer can be negotiated.
        await Click(office.PhoneButton);
        var other = board.Available.First(item => !board.WalkedAway(item.Id));
        missions.MissionButtons.OfType<MissionsPanel.MissionOfferCard>().First(card => card.OfferId == other.Id).EmitSignal(BaseButton.SignalName.Pressed);
        Check(missions.NegotiateButton.Disabled, "no negotiating while a mission is held");
        await Click(missions.CloseButton);

        // Letting time pass warns first, then ends open negotiations.
        _app.State.Missions.Abandon();
        var last = board.Available.First(item => !board.WalkedAway(item.Id));
        _app.State.ProposeTerms(last.Id, ContractTerms.Of(last) with { SalvagePicks = last.SalvagePicks + 1 });
        _app.ShowOffice(); await Frames();
        var date = _app.State.Date;
        await Click(office.SnoozeButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "End negotiations?" && !_app.IsAdvancing && _app.State.Date == date,
            "letting time pass with a negotiation open asks first");
        await PressKey(Key.Escape);
        Check(!_app.Dialog.Visible && board.OpenNegotiations.Count == 1 && _app.State.Date == date, "cancelling keeps the negotiation and the date");
        await Click(office.SnoozeButton); await Click(DialogButton("End Negotiations")); await Delay(.25);
        Check(_app.State.Date > date && board.OpenNegotiations.Count == 0 && board.Find(last.Id) is { } kept && board.WalkedAway(kept.Id),
            "confirming lets time pass and ends the negotiation as walked away");
        _app.StopAdvancing();
        ClearSaves();
    }

    private static string Money(long amount) => $"{amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} C-bills";
}
