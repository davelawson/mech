using System.Text.Json;

namespace Mech.Tests;

/// <summary>Contract negotiation (docs/negotiation.md), run by the missions group's Missions suite.</summary>
internal static class NegotiationChecks
{
    public static void Run(Action<bool, string> check)
    {
        CheckRules(check);
        CheckWorkedExample(check);
        CheckBands(check);
        CheckBoard(check);
        CheckSaves(check);
    }

    private static bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;

    /// <summary>An offer with the worked example's terms: 300,000 payment, 4 picks and a 100,000 insurance limit, worth 600,000.</summary>
    private static MissionOffer Offer(Party employer) => new("offer-1", "Checks", "Briefing.", "Objective.", StarChart.Instance.StartingSystemId,
        Campaign.StartDate, [new(DraftCatalog.AllMechs[0].Id, WarriorExperience.Sergeant)], 300_000, 4, 100_000, employer, Party.Pirates, MissionKind.Raid);

    private static void CheckRules(Action<bool, string> check)
    {
        var reputation = new Reputation();
        check(new ContractTerms(300_000, 4, 100_000).Value == 600_000, "terms are worth their payment, insurance limit and 50,000 C-bills a pick");
        check(Negotiation.InitialPatienceFor(Party.Of(Faction.Davion), reputation) == 100 && Negotiation.InitialPatienceFor(Party.Pirates, reputation) == 100,
            "initial patience is 100 at neutral reputation, and for pirates");
        reputation.Adjust(Faction.Davion, 245); reputation.Adjust(Faction.Kurita, -590);
        check(Near(Negotiation.InitialPatienceFor(Party.Of(Faction.Davion), reputation), 124.5)
            && Near(Negotiation.InitialPatienceFor(Party.Of(Faction.Kurita), reputation), 41), "initial patience is 100 plus the exact reputation, in tenths");
        check(Negotiation.RoundCost(1) == 3 && Negotiation.RoundCost(2) == 6 && Negotiation.RoundCost(5) == 15, "round n costs 3n patience");

        var negotiation = new Negotiation(Offer(Party.Pirates), new());
        check(!negotiation.Open && negotiation.CanPropose && negotiation.Standing == negotiation.Initial, "a fresh negotiation stands on the offer's own terms");
        var doubled = negotiation.Assess(new(900_000, 4, 100_000));
        check(Near(doubled.Demand, 100) && Near(doubled.RefusalChance, 1) && Near(doubled.Cost, 103),
            "asking for the whole initial value again is a 100% demand, refused for certain at 100 patience, and costs 103");
        var traded = negotiation.Assess(new(400_000, 2, 100_000));
        check(traded.Concession && traded.RefusalChance == 0 && Near(traded.Cost, 3), "a trade worth nothing net is a concession costing only the round");
        var given = negotiation.Assess(new(200_000, 4, 100_000));
        check(given.Concession && Near(given.Cost, 3) && given.RefusalChance == 0, "a concession gives no patience back");

        check(negotiation.Refusal(negotiation.Standing) is not null, "a proposal must change the standing terms");
        check(negotiation.Refusal(new(305_000, 4, 100_000)) is not null && negotiation.Refusal(new(300_000, 4, 101_000)) is not null
            && negotiation.Refusal(new(310_000, 4, 90_000)) is null, "payment and insurance change in steps of 10,000 C-bills");
        var offGrid = new Negotiation(Offer(Party.Pirates) with { Payment = 292_000, InsuranceLimit = 31_000 }, new());
        check(offGrid.Refusal(new(292_000, 5, 31_000)) is null && offGrid.Refusal(new(300_000, 4, 31_000)) is null
            && offGrid.Refusal(new(302_000, 4, 31_000)) is not null, "a C-bill term left unchanged keeps its posted value; a changed one lands on the grid");
        check(negotiation.Refusal(new(-1_000, 4, 100_000)) is not null && negotiation.Refusal(new(300_000, -1, 100_000)) is not null
            && negotiation.Refusal(new(300_000, 4, -1_000)) is not null, "no term goes below zero");
        check(negotiation.Refusal(new(0, 40, 0)) is null, "salvage picks have no upper bound");

        // A roll below the refusal chance refuses; at or above it accepts. Both pay the round's cost.
        var refused = new Negotiation(Offer(Party.Pirates), new());
        var refusedResult = refused.Review(new(360_000, 4, 100_000), .09);
        check(refusedResult == NegotiationResult.Refused && refused.Standing == refused.Initial && Near(refused.Patience, 87) && refused.Rounds == 1
            && refused.Open && refused.LastResult == NegotiationResult.Refused, "a refused proposal leaves the standing terms and still costs patience");
        var accepted = new Negotiation(Offer(Party.Pirates), new());
        var acceptedResult = accepted.Review(new(360_000, 4, 100_000), .1);
        check(acceptedResult == NegotiationResult.Accepted && accepted.Standing == new ContractTerms(360_000, 4, 100_000) && Near(accepted.Patience, 87),
            "an accepted proposal becomes the standing terms and costs the same");
        check(Near(accepted.Assess(new(420_000, 4, 100_000)).Demand, 10), "a demand is measured against the initial value, not the standing value");

        // A demand of all the remaining patience is always refused; the round that exhausts patience still counts.
        var exhausted = new Negotiation(Offer(Party.Pirates), new());
        var greedy = new ContractTerms(900_000, 4, 100_000);
        check(exhausted.Review(greedy, .999999) == NegotiationResult.Refused && exhausted.Exhausted && !exhausted.CanPropose
            && exhausted.PatienceWord == "Exhausted" && exhausted.Refusal(new(310_000, 4, 100_000)) is not null,
            "exhausted patience ends proposals: only accepting or walking away remain");
        var final = new ContractTerms(350_000, 3, 100_000);
        check(exhausted.FinalRound(true) && exhausted.Review(final, 0, lastWord: true) == NegotiationResult.Accepted
            && Negotiation.Restore(exhausted.Offer, exhausted.Snapshot()) is { LastWordUsed: true } saved && !saved.FinalRound(true),
            "Last Word allows exactly one final trade, including after reload");
        var assisted = new Negotiation(Offer(Party.Pirates), new());
        assisted.Review(new(350_000, 4, 100_000), 0, counteroffer: true);
        check(assisted.Counteroffer is { } trade && trade.Payment == 350_000 && assisted.Refusal(trade) is null && assisted.Assess(trade).RefusalChance == 0
            && assisted.Standing == assisted.Initial && Negotiation.Restore(assisted.Offer, assisted.Snapshot())?.Counteroffer == trade,
            "a refusal suggests a certain trade without automatically accepting it");
        var lastRound = new Negotiation(Offer(Party.Pirates), new());
        lastRound.Review(new(780_000, 4, 100_000), .9);
        check(lastRound.Standing.Payment == 780_000 && Near(lastRound.Patience, 100 - 3 - 80) && lastRound.CanPropose,
            "a proposal accepted against long odds stands");
        lastRound.Review(new(780_000, 4, 190_000), .99);
        check(lastRound.Standing.InsuranceLimit == 190_000 && lastRound.Exhausted && Near(lastRound.Patience, 17 - 6 - 15),
            "the proposal that exhausts patience can still be accepted");
    }

    /// <summary>The worked example in docs/negotiation.md.</summary>
    private static void CheckWorkedExample(Action<bool, string> check)
    {
        var reputation = new Reputation(); reputation.Adjust(Faction.Davion, 200);
        var negotiation = new Negotiation(Offer(Party.Of(Faction.Davion)), reputation);
        check(negotiation.Patience == 120 && negotiation.PatienceWord == "Accommodating", "example: patience starts at 120, Accommodating");
        var first = new ContractTerms(360_000, 4, 100_000); var one = negotiation.Assess(first);
        check(Near(one.Demand, 10) && one.AcceptanceWord == "Very likely" && Near(one.Cost, 13) && one.CostWord == "Minor", "example round 1 assessment");
        negotiation.Review(first, .5);
        check(Near(negotiation.Patience, 107) && negotiation.PatienceWord == "Accommodating" && negotiation.Standing == first, "example round 1 is accepted");
        var second = new ContractTerms(360_000, 6, 100_000); var two = negotiation.Assess(second);
        check(Near(two.RefusalChance, 100_000 / 6_000.0 / 107) && two.AcceptanceWord == "Likely" && two.CostWord == "Minor", "example round 2 assessment");
        negotiation.Review(second, .01);
        check(Near(negotiation.Patience, 107 - 6 - 100 / 6.0) && negotiation.PatienceWord == "Receptive" && negotiation.Standing == first, "example round 2 is refused");
        var third = new ContractTerms(400_000, 4, 60_000); var three = negotiation.Assess(third);
        check(three.Concession && three.AcceptanceWord == "Certain" && Near(three.Cost, 9) && three.CostWord == "Minor", "example round 3 is a concession");
        negotiation.Review(third, 0);
        check(Near(negotiation.Patience, 107 - 6 - 100 / 6.0 - 9) && negotiation.PatienceWord == "Receptive" && negotiation.Standing == third, "example round 3 is accepted");
    }

    private static void CheckBands(Action<bool, string> check)
    {
        (double Patience, string Word)[] patience = [(200, "Eager"), (150, "Eager"), (149.9, "Accommodating"), (100, "Accommodating"), (99.9, "Receptive"),
            (60, "Receptive"), (59.9, "Guarded"), (30, "Guarded"), (29.9, "Strained"), (10, "Strained"), (9.9, "At the limit"), (.1, "At the limit"),
            (0, "Exhausted"), (-12, "Exhausted")];
        foreach (var (value, word) in patience)
            check(NegotiationTuning.PatienceWord(value) == word, $"patience {value} is {word} ({NegotiationTuning.PatienceWord(value)})");
        (double Percent, string Word)[] acceptance = [(0, "Certain"), (.1, "Very likely"), (15, "Very likely"), (15.1, "Likely"), (35, "Likely"),
            (35.1, "Uncertain"), (60, "Uncertain"), (60.1, "Unlikely"), (85, "Unlikely"), (85.1, "Very unlikely"), (99.9, "Very unlikely"), (100, "Will be refused")];
        foreach (var (value, word) in acceptance)
            check(NegotiationTuning.AcceptanceWord(value) == word, $"a {value}% refusal chance is {word} ({NegotiationTuning.AcceptanceWord(value)})");
        (double Cost, string Word)[] cost = [(0, "Negligible"), (9.9, "Negligible"), (10, "Minor"), (24.9, "Minor"), (25, "Significant"), (49.9, "Significant"),
            (50, "Heavy"), (74.9, "Heavy"), (75, "Severe"), (99.9, "Severe"), (100, "Exhausts patience"), (140, "Exhausts patience")];
        foreach (var (value, word) in cost)
            check(NegotiationTuning.CostWord(value, 100) == word, $"a cost of {value} of 100 patience is {word} ({NegotiationTuning.CostWord(value, 100)})");
        check(NegotiationTuning.CostWord(5, 20) == "Significant", "a cost is weighed against the patience remaining");
    }

    /// <summary>The next multiple of 10,000 C-bills above an amount.</summary>
    private static long Up(long amount) => amount / NegotiationTuning.CBillStep * NegotiationTuning.CBillStep + NegotiationTuning.CBillStep;

    private static void CheckBoard(Action<bool, string> check)
    {
        var campaign = CampaignChecks.NewCompany(11);
        var board = campaign.Missions;
        var offers = board.Available.Take(3).ToArray();
        var (first, second, third) = (offers[0], offers[1], offers[2]);
        var fresh = board.NegotiationFor(first.Id, campaign.Reputation);
        check(board.OpenNegotiations.Count == 0 && !fresh.Open && board.NegotiationFor(first.Id, campaign.Reputation) != fresh,
            "viewing an offer opens no negotiation");

        var raise = ContractTerms.Of(first) with { Payment = Up(first.Payment) };
        campaign.ProposeTerms(first.Id, raise);
        var open = board.NegotiationFor(first.Id, campaign.Reputation);
        check(open.Open && open.Rounds == 1 && board.OpenNegotiations.Single() == open, "the first proposal opens a negotiation, kept on the board");
        campaign.ProposeTerms(second.Id, ContractTerms.Of(second) with { InsuranceLimit = Up(second.InsuranceLimit) });
        check(board.OpenNegotiations.Count == 2, "several negotiations can be open at once");

        campaign.WalkAway(third.Id);
        check(board.WalkedAway(third.Id) && board.Find(third.Id) is not null && board.OpenNegotiations.Count == 2,
            "walking away keeps the offer on the board, even before any proposal");
        var threw = false;
        try { campaign.AcceptMission(third.Id); } catch (InvalidOperationException) { threw = true; }
        check(threw && board.Current is null, "an offer walked away from cannot be accepted");
        threw = false;
        try { campaign.ProposeTerms(third.Id, ContractTerms.Of(third) with { Payment = Up(third.Payment) }); } catch (InvalidOperationException) { threw = true; }
        check(threw, "an offer walked away from cannot be negotiated");

        var standing = board.NegotiationFor(first.Id, campaign.Reputation).Standing;
        campaign.AcceptMission(first.Id);
        check(board.Current is { } current && ContractTerms.Of(current) == standing && current.Id == first.Id,
            "accepting takes the offer on its standing terms");
        check(board.WalkedAway(second.Id) && board.OpenNegotiations.Count == 0 && board.Find(second.Id) is not null,
            "accepting one offer ends every other open negotiation as walked away");
        threw = false;
        try { campaign.ProposeTerms(board.Available[3].Id, ContractTerms.Of(board.Available[3]) with { Payment = 0 }); } catch (InvalidOperationException) { threw = true; }
        check(threw, "no offer can be negotiated while a mission is held");
        threw = false;
        try { campaign.Execute(new WalkAwayCommand(board.Available[3].Id), 1); } catch (Exception) { threw = true; }
        check(threw, "only the leader negotiates");

        // A change of date ends every open negotiation.
        var day = CampaignChecks.NewCompany(12);
        var offer = day.Missions.Available[^1];
        day.ProposeTerms(offer.Id, ContractTerms.Of(offer) with { SalvagePicks = offer.SalvagePicks + 1 });
        day.AdvanceOneDay();
        check(day.Missions.Find(offer.Id) is not null && day.Missions.WalkedAway(offer.Id) && day.Missions.OpenNegotiations.Count == 0,
            "a new day ends open negotiations as walked away");
        threw = false;
        try { day.AcceptMission(offer.Id); } catch (InvalidOperationException) { threw = true; }
        check(threw, "an offer whose negotiation ended with the day cannot be accepted");
    }

    private static string Json(Campaign campaign) => JsonSerializer.Serialize(campaign.Snapshot());

    private static void CheckSaves(Action<bool, string> check)
    {
        var campaign = CampaignChecks.NewCompany(21);
        var board = campaign.Missions;
        var offer = board.Available[0];
        campaign.ProposeTerms(offer.Id, ContractTerms.Of(offer) with { Payment = Up(offer.Payment) + 40_000 });
        campaign.WalkAway(board.Available[1].Id);
        var restored = Campaign.Restore(campaign.Snapshot());
        var negotiation = restored.Missions.NegotiationFor(offer.Id, restored.Reputation);
        check(Json(restored) == Json(campaign) && negotiation.Open && negotiation.Rounds == 1 && restored.Missions.WalkedAway(board.Available[1].Id),
            "open and walked-away negotiations survive saving");

        // Reloading and making the same proposal gets the same answer.
        var answers = Enumerable.Range(0, 2).Select(_ =>
        {
            var copy = Campaign.Restore(campaign.Snapshot());
            var id = copy.Missions.Available[2].Id; var terms = ContractTerms.Of(copy.Missions.Available[2]);
            // Propose until the employer's patience runs out or a proposal closes the talks, at most six rounds.
            var replies = new List<NegotiationResult>();
            for (var round = 1; round <= 6 && copy.Missions.NegotiationFor(id, copy.Reputation) is { Closed: false, Exhausted: false }; round++)
                replies.Add(copy.ProposeTerms(id, terms with { Payment = Up(terms.Payment) + 30_000 * round }));
            return replies.ToArray();
        }).ToArray();
        check(answers[0].Length >= 2 && answers[0].SequenceEqual(answers[1]), "reviews follow the saved state");
        var untouched = CampaignChecks.NewCompany(21);
        untouched.AdvanceOneDay(); campaign.AdvanceOneDay();
        check(campaign.Missions.Available.Select(item => item.Name).SequenceEqual(untouched.Missions.Available.Select(item => item.Name)),
            "negotiating does not change which offers are posted");

        var legacy = campaign.Snapshot() with { Missions = campaign.Snapshot().Missions! with { Negotiations = null, NegotiationRandomState = null } };
        var loaded = Campaign.Restore(legacy);
        check(loaded.Missions.OpenNegotiations.Count == 0 && !loaded.Missions.Available.Any(item => loaded.Missions.WalkedAway(item.Id)),
            "a save made before negotiation loads with none");

        var bad = campaign.Snapshot();
        NegotiationSnapshot Broken(NegotiationSnapshot save) => save with { OfferId = "offer-999" };
        var tampered = bad with { Missions = bad.Missions! with { Negotiations = [.. bad.Missions.Negotiations!.Select(Broken)] } };
        var rejected = false;
        try { Campaign.Restore(tampered); } catch (ArgumentException) { rejected = true; }
        check(rejected, "a negotiation over an offer not on the board is rejected");

        // An accepted mission keeps negotiated terms beyond what generation posts.
        var rich = CampaignChecks.NewCompany(22);
        rich.AcceptMission(rich.Missions.Available[0].Id);
        var save = rich.Snapshot();
        save = save with { Missions = save.Missions! with { Current = save.Missions.Current! with { SalvagePicks = MissionTuning.MaxSalvagePicks + 4, Payment = 0 } } };
        check(Campaign.Restore(save).Missions.Current!.SalvagePicks == MissionTuning.MaxSalvagePicks + 4,
            "an accepted mission's negotiated terms survive saving, beyond what generation posts");
    }
}
