namespace Mech;

/// <summary>The negotiable terms of a contract: payment and insurance limit in C-bills, and salvage picks.</summary>
public sealed record ContractTerms(long Payment, int SalvagePicks, long InsuranceLimit)
{
    public static ContractTerms Of(MissionOffer offer) => new(offer.Payment, offer.SalvagePicks, offer.InsuranceLimit);
    /// <summary>The terms' worth in C-bills, at the rates offer generation splits its budget by.</summary>
    public long Value => Payment + InsuranceLimit + NegotiationTuning.CBillsPerSalvagePick * SalvagePicks;
    /// <summary>Within bounds, and on the 1,000 C-bill grid offers are posted on. A proposal's changed C-bill terms also need the
    /// coarser 10,000 grid (see <see cref="Negotiation.Refusal"/>).</summary>
    public bool Valid => Payment is >= 0 and <= NegotiationTuning.MaxCBills && InsuranceLimit is >= 0 and <= NegotiationTuning.MaxCBills
        && SalvagePicks is >= 0 and <= NegotiationTuning.MaxPicks
        && Payment % MissionTuning.RewardRounding == 0 && InsuranceLimit % MissionTuning.RewardRounding == 0;
    public MissionOffer ApplyTo(MissionOffer offer) => offer with { Payment = Payment, SalvagePicks = SalvagePicks, InsuranceLimit = InsuranceLimit };
}

/// <summary>Numbers for contract negotiation, recorded in docs/negotiation.md. Patience is in percentage points.</summary>
public static class NegotiationTuning
{
    /// <summary>Initial patience at neutral reputation, and for pirates, who hold none.</summary>
    public const double BasePatience = 100;
    /// <summary>Round n costs n times this.</summary>
    public const double RoundCost = 3;
    /// <summary>A proposal changes payment or the insurance limit to a multiple of this; one left unchanged may keep its posted value.</summary>
    public const long CBillStep = 10_000;
    /// <summary>The negotiation panel's step with Shift held.</summary>
    public const long LargeCBillStep = 100_000;
    public const long CBillsPerSalvagePick = MissionTuning.CBillsPerSalvagePick;
    /// <summary>Not rules: they only keep a term's value from overflowing. Any proposal near them is refused for certain.</summary>
    public const long MaxCBills = 1_000_000_000_000;
    public const int MaxPicks = 1_000_000;

    // Each word covers values from its threshold up to the next one's.
    public static readonly (double AtLeast, string Word)[] PatienceBands =
        [(150, "Eager"), (100, "Accommodating"), (60, "Receptive"), (30, "Guarded"), (10, "Strained")];
    public const string LastPatience = "At the limit", ExhaustedPatience = "Exhausted";
    // Each word covers refusal chances up to and including its percentage.
    public static readonly (double UpTo, string Word)[] AcceptanceBands =
        [(0, "Certain"), (15, "Very likely"), (35, "Likely"), (60, "Uncertain"), (85, "Unlikely")];
    public const string VeryUnlikely = "Very unlikely", WillBeRefused = "Will be refused";
    // Each word covers shares of remaining patience below its percentage.
    public static readonly (double Below, string Word)[] CostBands =
        [(10, "Negligible"), (25, "Minor"), (50, "Significant"), (75, "Heavy"), (100, "Severe")];
    public const string ExhaustsPatience = "Exhausts patience";

    public static string PatienceWord(double patience)
    {
        if (patience <= 0) return ExhaustedPatience;
        foreach (var (atLeast, word) in PatienceBands) if (patience >= atLeast) return word;
        return LastPatience;
    }

    /// <summary>How likely a proposal is to be accepted, from its refusal chance in percent.</summary>
    public static string AcceptanceWord(double refusalPercent)
    {
        if (refusalPercent >= 100) return WillBeRefused;
        foreach (var (upTo, word) in AcceptanceBands) if (refusalPercent <= upTo) return word;
        return VeryUnlikely;
    }

    /// <summary>How heavily a cost weighs against the patience remaining before the round.</summary>
    public static string CostWord(double cost, double patience)
    {
        if (patience <= 0 || cost >= patience) return ExhaustsPatience;
        var share = cost / patience * 100;
        foreach (var (below, word) in CostBands) if (share < below) return word;
        return ExhaustsPatience;
    }
}

/// <summary>The employer's answer to a proposal.</summary>
public enum NegotiationResult { Accepted, Refused }

/// <summary>A proposal's demand, refusal chance and patience cost, measured before it is reviewed.</summary>
public sealed record ProposalAssessment(double Demand, double RefusalChance, double Cost, double PatienceBefore)
{
    public bool Concession => Demand <= 0;
    public string AcceptanceWord => NegotiationTuning.AcceptanceWord(RefusalChance * 100);
    public string CostWord => NegotiationTuning.CostWord(Cost, PatienceBefore);
}

/// <summary>A save's negotiation over one offer on the board. Rounds is the number reviewed; LastResult the latest review's.
/// A walked-away offer is Closed and keeps its other fields as they ended.</summary>
public sealed record NegotiationSnapshot(string OfferId, ContractTerms Standing, double InitialPatience, double Patience, int Rounds,
    NegotiationResult? LastResult, bool Closed, bool LastWordUsed = false, ContractTerms? Counteroffer = null, bool Carried = false);

/// <summary>A negotiation over one offer: the standing terms, the employer's patience and the rounds so far.
/// It is open from its first proposal until the offer is accepted or the leader walks away. See docs/negotiation.md.</summary>
public sealed class Negotiation
{
    public MissionOffer Offer { get; }
    public ContractTerms Initial { get; }
    public ContractTerms Standing { get; private set; }
    public double InitialPatience { get; }
    public double Patience { get; private set; }
    /// <summary>Rounds reviewed so far; the next proposal is round Rounds + 1.</summary>
    public int Rounds { get; private set; }
    public NegotiationResult? LastResult { get; private set; }
    /// <summary>The leader walked away: the offer can no longer be negotiated or accepted.</summary>
    public bool Closed { get; private set; }
    public bool Open => Rounds > 0 && !Closed;
    public bool Exhausted => Patience <= 0;
    public bool CanPropose => !Closed && !Exhausted;
    public bool Carried { get; internal set; }
    public bool LastWordUsed { get; private set; }
    public ContractTerms? Counteroffer { get; private set; }
    public bool FinalRound(bool lastWord) => lastWord && Exhausted && !Closed && !LastWordUsed;
    public string PatienceWord => NegotiationTuning.PatienceWord(Patience);

    /// <summary>A negotiation not yet begun: the offer's own terms, and patience set by the employer's reputation.</summary>
    public Negotiation(MissionOffer offer, Reputation reputation)
    {
        Offer = offer; Initial = Standing = ContractTerms.Of(offer);
        InitialPatience = Patience = InitialPatienceFor(offer.Employer, reputation);
    }

    private Negotiation(MissionOffer offer, NegotiationSnapshot save)
    {
        Offer = offer; Initial = ContractTerms.Of(offer);
        Standing = save.Standing; InitialPatience = save.InitialPatience; Patience = save.Patience; Rounds = save.Rounds;
        LastResult = save.LastResult; Closed = save.Closed; LastWordUsed = save.LastWordUsed; Counteroffer = save.Counteroffer; Carried = save.Carried;
    }

    /// <summary>100 plus the exact reputation with the employer; pirates, who hold none, use 100.</summary>
    public static double InitialPatienceFor(Party employer, Reputation reputation) => NegotiationTuning.BasePatience
        + (employer.Faction is { } faction ? reputation.Tenths(faction) / (double)ReputationTuning.Scale : 0);

    /// <summary>Round n costs 3n.</summary>
    public static double RoundCost(int round) => NegotiationTuning.RoundCost * round;

    /// <summary>The demand, refusal chance and patience cost of proposing these terms this round.</summary>
    public ProposalAssessment Assess(ContractTerms proposal)
    {
        var demand = (proposal.Value - Standing.Value) * 100.0 / Initial.Value;
        var refusal = demand <= 0 ? 0 : Patience <= 0 ? 1 : Math.Min(1, demand / Patience);
        return new(demand, refusal, RoundCost(Rounds + 1) + Math.Max(0, demand), Patience);
    }

    /// <summary>Why these terms cannot be proposed now; null when they can.</summary>
    public string? Refusal(ContractTerms proposal, bool lastWord = false) => Closed ? "Negotiations over this offer have been broken off."
        : Exhausted && !FinalRound(lastWord) ? "The employer's patience is exhausted: accept the standing terms or walk away."
        : !proposal.Valid ? "No term can go below zero."
        : proposal == Standing ? "The proposal does not change the standing terms."
        : OffGrid(proposal.Payment, Standing.Payment) || OffGrid(proposal.InsuranceLimit, Standing.InsuranceLimit)
            ? "Payment and the insurance limit change in steps of 10,000 C-bills."
        : null;

    private static bool OffGrid(long proposed, long standing) => proposed != standing && proposed % NegotiationTuning.CBillStep != 0;

    /// <summary>The employer reviews a proposal against a roll in [0, 1): it is refused when the roll falls below the refusal chance.
    /// Either way the round's cost is then paid.</summary>
    public NegotiationResult Review(ContractTerms proposal, double roll, bool lastWord = false, bool counteroffer = false)
    {
        if (Refusal(proposal, lastWord) is { } reason) throw new InvalidOperationException(reason);
        var assessment = Assess(proposal);
        var result = roll < assessment.RefusalChance ? NegotiationResult.Refused : NegotiationResult.Accepted;
        if (result == NegotiationResult.Accepted) Standing = proposal;
        LastWordUsed |= Exhausted;
        Counteroffer = counteroffer && result == NegotiationResult.Refused ? SuggestTrade(proposal) : null;
        Patience -= assessment.Cost;
        Rounds++; LastResult = result;
        return result;
    }

    // Keep the requested increase when another term can pay for it. Round down to a legal, certain offer.
    private ContractTerms? SuggestTrade(ContractTerms request)
    {
        long Floor(long amount) => Math.Max(0, amount / NegotiationTuning.CBillStep * NegotiationTuning.CBillStep);
        var excess = request.Value - Standing.Value;
        var pay = request with { Payment = Floor(request.Payment - excess) };
        var insurance = request with { InsuranceLimit = Floor(request.InsuranceLimit - excess) };
        var picks = request with { SalvagePicks = (int)Math.Max(0, (Standing.Value - request.Payment - request.InsuranceLimit) / NegotiationTuning.CBillsPerSalvagePick) };
        ContractTerms[] choices = request.Payment > Standing.Payment ? [insurance, picks, pay] : [pay, insurance, picks];
        return choices.FirstOrDefault(offer => offer != Standing && offer.Value <= Standing.Value && offer.Valid);
    }

    public void WalkAway()
    {
        if (Closed) throw new InvalidOperationException("Negotiations over this offer have already been broken off.");
        Closed = true;
    }

    public NegotiationSnapshot Snapshot() => new(Offer.Id, Standing, InitialPatience, Patience, Rounds, LastResult, Closed, LastWordUsed, Counteroffer, Carried);

    public static Negotiation? Restore(MissionOffer offer, NegotiationSnapshot? save)
    {
        if (save is null || save.OfferId != offer.Id || save.Standing is not { Valid: true } || !double.IsFinite(save.InitialPatience)
            || !double.IsFinite(save.Patience) || save.Patience > save.InitialPatience || save.Rounds < 0
            || save.LastWordUsed && (save.Rounds == 0 || save.Patience > 0)
            || save.Counteroffer is { } terms && (save.LastResult != NegotiationResult.Refused || !terms.Valid || terms.Value > save.Standing.Value
                || terms == save.Standing || OffGrid(terms.Payment, save.Standing.Payment) || OffGrid(terms.InsuranceLimit, save.Standing.InsuranceLimit))
            || save.Rounds == 0 && (save.Carried || save.Patience != save.InitialPatience || save.LastResult is not null || save.Standing != ContractTerms.Of(offer))
            || save.Rounds > 0 && save.LastResult is null || save.LastResult is { } last && !Enum.IsDefined(last))
            return null;
        return new(offer, save);
    }
}
