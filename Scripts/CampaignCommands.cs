using System.Text.Json.Serialization;

namespace Mech;

/// <summary>A change a player slot asks of the campaign. Every screen changes the campaign through commands, so the same rules hold
/// whichever player sends one. Leader-only commands cover travel, contracts, time and company finances; the rest are open to every
/// player but act only on mechs the slot controls: its own lance and the reserves.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$command")]
[JsonDerivedType(typeof(AcceptMissionCommand), "accept-mission")]
[JsonDerivedType(typeof(AbandonMissionCommand), "abandon-mission")]
[JsonDerivedType(typeof(ProposeTermsCommand), "propose-terms")]
[JsonDerivedType(typeof(WalkAwayCommand), "walk-away")]
[JsonDerivedType(typeof(PlotJourneyCommand), "plot-journey")]
[JsonDerivedType(typeof(EmbarkCommand), "embark")]
[JsonDerivedType(typeof(CancelJourneyCommand), "cancel-journey")]
[JsonDerivedType(typeof(AdvanceDayCommand), "advance-day")]
[JsonDerivedType(typeof(PayNowCommand), "pay-now")]
[JsonDerivedType(typeof(DeferPaymentCommand), "defer-payment")]
[JsonDerivedType(typeof(SettleMissionCommand), "settle-mission")]
[JsonDerivedType(typeof(OrderRefitCommand), "order-refit")]
[JsonDerivedType(typeof(AssignWarriorCommand), "assign-warrior")]
[JsonDerivedType(typeof(SetLanceCommand), "set-lance")]
[JsonDerivedType(typeof(OrderRepairCommand), "order-repair")]
[JsonDerivedType(typeof(CancelRepairCommand), "cancel-repair")]
[JsonDerivedType(typeof(ViewMarketCommand), "view-market")]
[JsonDerivedType(typeof(BuyToStorageCommand), "buy-to-storage")]
[JsonDerivedType(typeof(ViewMechMarketCommand), "view-mech-market")]
[JsonDerivedType(typeof(BuyMechCommand), "buy-mech")]
[JsonDerivedType(typeof(SellMechCommand), "sell-mech")]
[JsonDerivedType(typeof(ViewRecruitsCommand), "view-recruits")]
[JsonDerivedType(typeof(RecruitOfficerCommand), "recruit-officer")]
[JsonDerivedType(typeof(DismissOfficerCommand), "dismiss-officer")]
[JsonDerivedType(typeof(RecruitWarriorCommand), "recruit-warrior")]
[JsonDerivedType(typeof(DismissWarriorCommand), "dismiss-warrior")]
[JsonDerivedType(typeof(SetWarriorVoiceCommand), "set-warrior-voice")]
public abstract record CampaignCommand
{
    [JsonIgnore] public virtual bool LeaderOnly => false;
    internal abstract object? Run(Campaign campaign, int slot);
}

/// <summary>A command whose result the sender is shown, such as the events a day brings.</summary>
public abstract record CampaignCommand<TResult> : CampaignCommand
{
    internal sealed override object? Run(Campaign campaign, int slot) => Apply(campaign, slot);
    internal abstract TResult Apply(Campaign campaign, int slot);
}

public sealed record AcceptMissionCommand(string MissionId) : CampaignCommand
{
    public override bool LeaderOnly => true;
    internal override object? Run(Campaign campaign, int slot) { campaign.AcceptMission(MissionId); return null; }
}

public sealed record AbandonMissionCommand : CampaignCommand
{
    public override bool LeaderOnly => true;
    internal override object? Run(Campaign campaign, int slot) { campaign.Missions.Abandon(); return null; }
}

/// <summary>Proposes terms for an available offer in a negotiation round; the result is the employer's answer.</summary>
public sealed record ProposeTermsCommand(string MissionId, ContractTerms Terms) : CampaignCommand<NegotiationResult>
{
    public override bool LeaderOnly => true;
    internal override NegotiationResult Apply(Campaign campaign, int slot) => campaign.ProposeTerms(MissionId, Terms);
}

/// <summary>Walks away from an offer: it stays on the board, but can no longer be negotiated or accepted.</summary>
public sealed record WalkAwayCommand(string MissionId) : CampaignCommand
{
    public override bool LeaderOnly => true;
    internal override object? Run(Campaign campaign, int slot) { campaign.WalkAway(MissionId); return null; }
}

/// <summary>Plots a route from the orbited system; the result says whether one was found.</summary>
public sealed record PlotJourneyCommand(string SystemId) : CampaignCommand<bool>
{
    public override bool LeaderOnly => true;
    internal override bool Apply(Campaign campaign, int slot) => campaign.PlotJourney(SystemId);
}

public sealed record EmbarkCommand : CampaignCommand
{
    public override bool LeaderOnly => true;
    internal override object? Run(Campaign campaign, int slot) { campaign.Embark(); return null; }
}

public sealed record CancelJourneyCommand : CampaignCommand
{
    public override bool LeaderOnly => true;
    internal override object? Run(Campaign campaign, int slot) { campaign.CancelJourney(); return null; }
}

public sealed record AdvanceDayCommand : CampaignCommand<DayResult>
{
    public override bool LeaderOnly => true;
    internal override DayResult Apply(Campaign campaign, int slot) => campaign.AdvanceOneDay();
}

public sealed record PayNowCommand : CampaignCommand<IReadOnlyList<CampaignEvent>>
{
    public override bool LeaderOnly => true;
    internal override IReadOnlyList<CampaignEvent> Apply(Campaign campaign, int slot) => campaign.PayNow();
}

public sealed record DeferPaymentCommand : CampaignCommand<IReadOnlyList<CampaignEvent>>
{
    public override bool LeaderOnly => true;
    internal override IReadOnlyList<CampaignEvent> Apply(Campaign campaign, int slot) => campaign.DeferPayment();
}

/// <summary>Settles the current mission from its battle; only the leader's machine runs the battle, so only it reports.</summary>
public sealed record SettleMissionCommand(MissionReport Report) : CampaignCommand<MissionSettlement>
{
    public override bool LeaderOnly => true;
    internal override MissionSettlement Apply(Campaign campaign, int slot) => campaign.SettleMission(Report);
}

/// <summary>Orders a refit of a mech to a loadout, paying for the items it buys from the company's cash.</summary>
public sealed record OrderRefitCommand(string MechId, LoadoutPlan Plan, string[] Bought) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot)
    {
        Campaign.RequireControl(campaign.RequireRoster(), slot, MechId);
        campaign.OrderRefit(MechId, Plan, Bought);
        return null;
    }
}

/// <summary>Assigns a MechWarrior to a mech, or unassigns it (null). Moving a MechWarrior from another mech changes that mech too,
/// so the slot must control both.</summary>
public sealed record AssignWarriorCommand(string MechId, string? WarriorId, bool ConfirmSwap = false) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot)
    {
        var roster = campaign.RequireRoster();
        Campaign.RequireControl(roster, slot, MechId);
        if (WarriorId is not null && roster.Assignment(WarriorId) is { } previous) Campaign.RequireControl(roster, slot, previous.Id);
        roster.Assign(MechId, WarriorId, ConfirmSwap);
        return null;
    }
}

/// <summary>Moves a mech between the slot's own lance and the reserves (null).</summary>
public sealed record SetLanceCommand(string MechId, int? Lance) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot)
    {
        var roster = campaign.RequireRoster();
        Campaign.RequireControl(roster, slot, MechId);
        if (Lance is { } lance && lance != slot) throw new InvalidOperationException("A player can only move mechs into their own lance.");
        roster.SetLance(MechId, Lance);
        return null;
    }
}

/// <summary>Orders a repair of a mech, using only the Available spares (those the sender's pending changes leave); it is paid for from the company's cash when a repair bay starts it.</summary>
public sealed record OrderRepairCommand(string MechId, RepairScope Scope, Dictionary<string, int>? Available = null) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot)
    {
        Campaign.RequireControl(campaign.RequireRoster(), slot, MechId);
        campaign.OrderRepair(MechId, Scope, Available);
        return null;
    }
}

/// <summary>Cancels a mech's repair order; work already started forfeits its payment.</summary>
public sealed record CancelRepairCommand(string MechId) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot)
    {
        Campaign.RequireControl(campaign.RequireRoster(), slot, MechId);
        campaign.CancelRepair(MechId);
        return null;
    }
}

/// <summary>A player opening the market where the DropShip orbits: the leader stocks it, or rolls it over to today.</summary>
public sealed record ViewMarketCommand : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot) { campaign.ViewMarket(); return null; }
}

/// <summary>Buys items from the orbited market straight into storage, paid at once.</summary>
public sealed record BuyToStorageCommand(string StorageId, int Count) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot) { campaign.BuyToStorage(StorageId, Count); return null; }
}

/// <summary>A player opening the hangar's Mechs tab: the leader stocks the mech market where the DropShip orbits, or brings it up to today.</summary>
public sealed record ViewMechMarketCommand : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot) { campaign.ViewMechMarket(); return null; }
}

/// <summary>Buys a mech listed where the DropShip orbits into the sender's lance, or the reserves when it is full, paid at once.</summary>
public sealed record BuyMechCommand(string OfferId) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot) { campaign.BuyMech(OfferId, slot); return null; }
}

/// <summary>Sells a mech the sender controls, with everything installed on it.</summary>
public sealed record SellMechCommand(string MechId) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot)
    {
        Campaign.RequireControl(campaign.RequireRoster(), slot, MechId);
        campaign.SellMech(MechId);
        return null;
    }
}

/// <summary>A player opening the personnel files: the hiring list where the DropShip orbits is brought up to today.</summary>
public sealed record ViewRecruitsCommand : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot) { campaign.ViewRecruits(); return null; }
}

public sealed record RecruitOfficerCommand(string OfficerId) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot) { campaign.RecruitOfficer(OfficerId); return null; }
}

public sealed record DismissOfficerCommand(string OfficerId) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot) { campaign.DismissOfficer(OfficerId); return null; }
}

/// <summary>Hires a MechWarrior listed where the DropShip orbits, paid at once from the company's cash.</summary>
public sealed record RecruitWarriorCommand(string WarriorId) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot) { campaign.Recruit(WarriorId); return null; }
}

/// <summary>Dismisses a MechWarrior for good. One piloting a mech in another player's lance is that player's to dismiss.</summary>
public sealed record DismissWarriorCommand(string WarriorId) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot)
    {
        var roster = campaign.RequireRoster();
        if (roster.Assignment(WarriorId) is { } mech) Campaign.RequireControl(roster, slot, mech.Id);
        campaign.Dismiss(WarriorId);
        return null;
    }
}

/// <summary>Gives a living MechWarrior in the company another voice. One piloting a mech in another player's lance is that player's to
/// change.</summary>
public sealed record SetWarriorVoiceCommand(string WarriorId, string Voice) : CampaignCommand
{
    internal override object? Run(Campaign campaign, int slot)
    {
        var roster = campaign.RequireRoster();
        if (roster.Assignment(WarriorId) is { } mech) Campaign.RequireControl(roster, slot, mech.Id);
        roster.SetVoice(WarriorId, Voice);
        return null;
    }
}
