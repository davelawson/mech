using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>Negotiating on the phone (docs/negotiation.md): proposing, walking away, accepting the standing terms, and the
    /// warnings before accepting or letting time pass ends other negotiations. Follows TestMissionsUi, with no mission held.</summary>
    private async Task TestNegotiationUi()
    {
        var office = _app.Office; var panel = _app.Missions;
        _app.ShowOffice(); await Frames();
        var board = _app.State.Missions;
        Check(board.Current is null, "negotiation checks start with no mission held");
        await Click(office.PhoneButton);
        var offer = board.Available[0];
        Check(panel.MissionName.Text == offer.Name && panel.ProposeButton.Visible && panel.WalkAwayButton.Visible && panel.ProposeButton.Disabled
            && panel.Proposal == ContractTerms.Of(offer) && panel.AssessmentText == "Change the terms to make a proposal."
            && panel.NegotiationText.StartsWith("EMPLOYER PATIENCE  "), "an offer opens with its own terms and the employer's patience in words");

        panel.PaymentInput.Value = offer.Payment + 10_000;
        var assessment = board.NegotiationFor(offer.Id, _app.State.Reputation).Assess(panel.Proposal);
        Check(!panel.ProposeButton.Disabled && panel.AssessmentText == $"ACCEPTANCE  {assessment.AcceptanceWord}  ·  PATIENCE COST  {assessment.CostWord}"
            && !panel.AssessmentText.Contains('%'), "a proposal shows its chance of acceptance and patience cost only in words");
        await Click(panel.ProposeButton);
        var negotiation = board.NegotiationFor(offer.Id, _app.State.Reputation);
        Check(negotiation.Open && negotiation.Rounds == 1 && panel.Visible && panel.Proposal == negotiation.Standing
            && panel.NegotiationText.Contains("1 proposal made · last " + (negotiation.LastResult == NegotiationResult.Accepted ? "accepted" : "refused")),
            "proposing puts the terms to the employer and shows the answer");
        panel.SalvageInput.Value = negotiation.Standing.SalvagePicks + 1;
        await Capture("missions-negotiation");
        Check(panel.TermsText.Contains($"PAYMENT  {negotiation.Standing.Payment.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} C-bills"), "the terms shown are the standing terms");

        // A second offer: walk away from it, with confirmation.
        var second = board.Available[1];
        panel.MissionButtons[1].EmitSignal(BaseButton.SignalName.Pressed);
        await Click(panel.WalkAwayButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Walk away?" && !board.WalkedAway(second.Id), "walking away asks for confirmation");
        await Click(DialogButton("Walk Away"));
        Check(board.WalkedAway(second.Id) && board.Find(second.Id) is not null && panel.AcceptButton.Disabled && panel.ProposeButton.Disabled
            && panel.HintText.Contains("can no longer be accepted"), "an offer walked away from stays listed but cannot be accepted");

        // A third offer is opened too; accepting it warns that the first negotiation ends.
        var third = board.Available[2];
        panel.MissionButtons[2].EmitSignal(BaseButton.SignalName.Pressed);
        panel.InsuranceInput.Value = third.InsuranceLimit + 1_000;
        await Click(panel.ProposeButton);
        var thirdTerms = board.NegotiationFor(third.Id, _app.State.Reputation).Standing;
        await Click(panel.AcceptButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Accept mission?" && board.Current is null, "accepting warns when other negotiations are open");
        await Click(DialogButton("Accept Mission"));
        Check(board.Current is { } held && held.Id == third.Id && ContractTerms.Of(held) == thirdTerms && board.WalkedAway(offer.Id) && !panel.Visible,
            "accepting takes the standing terms and ends the other negotiation");

        // Holding a contract, no offer can be negotiated.
        await Click(office.PhoneButton);
        var other = board.Available.First(item => !board.WalkedAway(item.Id));
        panel.MissionButtons.First(button => button.Text.StartsWith(other.Name + "\n")).EmitSignal(BaseButton.SignalName.Pressed);
        Check(panel.ProposeButton.Disabled && panel.WalkAwayButton.Disabled && panel.AcceptButton.Disabled, "no negotiating while a mission is held");
        await Click(panel.CloseButton);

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
}
