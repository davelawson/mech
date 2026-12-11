using System.Text.Json;

namespace Mech.Tests;

internal static class MissionChecks
{
    private static readonly Lazy<MissionOffer[]> SampleOffers = new(() => Enumerable.Range(0, 800)
        .Select(i => MissionGenerator.Generate(new MissionRandom((ulong)i), 1, Campaign.StartDate, StarChart.Instance.StartingSystemId, StarChart.Instance)).ToArray());

    /// <summary>A briefing rates each part of the opposition against the company's lances and tells nothing else of it.</summary>
    private static void CheckRelativeStrength(Action<bool, string> check)
    {
        (int Tons, string Adjective)[] scale = [(1, "trivial"), (199, "trivial"), (200, "easy"), (299, "easy"), (300, "manageable"), (359, "manageable"),
            (360, "close fought"), (400, "close fought"), (439, "close fought"), (440, "challenging"), (499, "challenging"), (500, "long shot"),
            (599, "long shot"), (600, "overwhelming"), (5000, "overwhelming")];
        foreach (var (tons, adjective) in scale)
            check(RelativeStrength.Adjective(tons, 400) == adjective, $"{tons} t against 400 t of lances is {adjective} ({RelativeStrength.Adjective(tons, 400)})");
        check(RelativeStrength.Adjective(20, 0) == "overwhelming", "with nothing in lances, anything is overwhelming");

        MissionOffer Offer(MissionKind kind, int locations, params EnemyMech[] opposition) => new("offer-1", "Checks", "Briefing.", "Objective.",
            StarChart.Instance.StartingSystemId, Campaign.StartDate, opposition, 100_000, 0, 0, Party.Of(Faction.Davion), Party.Pirates, kind, locations);
        var awesome = DraftCatalog.AllMechs.First(mech => mech.Tonnage == 80); var locust = DraftCatalog.AllMechs.First(mech => mech.Tonnage == 20);
        var raid = Offer(MissionKind.Raid, 0, new(awesome.Id, WarriorExperience.Captain), new(locust.Id, WarriorExperience.Corporal));
        check(MissionsPanel.OppositionLines(raid, 100) == "  Opposing force: close fought", "a raid's whole force is rated once, whatever its pilots' ranks");
        var patrol = Offer(MissionKind.Patrol, 3, new(awesome.Id, WarriorExperience.Sergeant, 0), new(locust.Id, WarriorExperience.Sergeant, 0), new(locust.Id, WarriorExperience.Sergeant, 1));
        check(MissionsPanel.OppositionLines(patrol, 100) == "  Group 1: close fought\n  Group 2: trivial", "each enemy group of a patrol is rated apart");
        var hold = Offer(MissionKind.TakeAndHold, 0, new(locust.Id, WarriorExperience.Sergeant, Wave: 0), new(locust.Id, WarriorExperience.Sergeant, Wave: 0),
            new(awesome.Id, WarriorExperience.Sergeant, Wave: 1), new(locust.Id, WarriorExperience.Sergeant, Wave: 2));
        check(MissionsPanel.OppositionLines(hold, 60) == "  Garrison: easy\n  Wave 1: long shot\n  Wave 2: trivial"
            && MissionsPanel.TakeAndHoldText(hold) == "A garrison · 2 reinforcement waves", "a Take and Hold's garrison and each wave are rated apart, uncounted");

        var roster = CampaignChecks.NewCompany().Roster!;
        var all = roster.LanceTonnage; var spare = roster.LanceMechs(0).First(); roster.SetLance(spare.Id, null);
        check(all == roster.Mechs.Sum(mech => mech.Spec.Tonnage) && roster.LanceTonnage == all - spare.Spec.Tonnage && roster.LanceTonnage > 0,
            "the company's tonnage counts its lances and not its reserves");
    }

    public static void Run(Action<bool, string> check)
    {
        var chart = StarChart.Instance;
        var campaign = CampaignChecks.NewCompany();
        var board = campaign.Missions;
        var nearby = chart.WithinJumps(chart.StartingSystemId, MissionTuning.LocationJumps);
        check(board.Current is null && board.Available.Count == MissionTuning.BoardSize && board.HasUnseenOffers
            && board.Available.All(item => item.Posted == campaign.Date), "new company has a full board of unseen offers posted today");
        check(board.Available.All(item => nearby.Contains(item.SystemId)) && nearby.Contains(chart.StartingSystemId),
            "starting offers lie within three jumps of Galatea");
        CheckOffers(board.Available, check);
        CheckSides(chart, check);
        CheckSettlement(check);
        CheckLances(check);
        CheckRelativeStrength(check);
        CheckChallenge(check);
        CheckPatrols(chart, check);
        CheckTakeAndHold(chart, check);
        CheckVehicleOpposition(check);
        NegotiationChecks.Run(check);

        var unseen = Campaign.Restore(campaign.Snapshot());
        check(unseen.Missions.HasUnseenOffers && Json(unseen) == Json(campaign), "offers and unseen state survive save restoration");
        board.MarkOffersSeen();
        check(!board.HasUnseenOffers && board.Current is null, "opening offer list marks offers seen without accepting");

        // Starting offers expire 7–21 days after the company could first reach them.
        var slacks = SampleOffers.Value.Select(item => item.Expires!.Value.DayNumber - item.Posted.DayNumber
            - chart.TravelDays(chart.StartingSystemId, item.SystemId)!.Value).ToArray();
        check(slacks.All(days => days is >= MissionTuning.MinExpirySlackDays and <= MissionTuning.MaxExpirySlackDays)
            && slacks.Contains(MissionTuning.MinExpirySlackDays) && slacks.Contains(MissionTuning.MaxExpirySlackDays),
            $"offers expire {MissionTuning.MinExpirySlackDays}–{MissionTuning.MaxExpirySlackDays} days after their location could be reached");

        // Each day each offer may be taken by another company, offers out of reach by their expiry leave, and the board refills to ten.
        var taken = 0; var expired = 0; var offerDays = 0;
        for (var day = 0; day < 200; day++)
        {
            var before = board.Available.ToArray();
            campaign.AdvanceOneDay();
            var after = board.Available;
            var removed = before.Where(item => after.All(other => other.Id != item.Id)).ToArray();
            var lapsed = removed.Count(item => campaign.Date.AddDays(campaign.TravelDaysTo(item.SystemId)!.Value) > item.Expires);
            expired += lapsed; taken += removed.Length - lapsed; offerDays += before.Length;
            if (after.Count != MissionTuning.BoardSize || after.Count(item => item.Posted == campaign.Date) != removed.Length
                || after.Any(item => campaign.DeadlineDays(item) is null)
                || after.Zip(after.Skip(1)).Any(pair => pair.Second.Posted < pair.First.Posted))
            { check(false, $"day {campaign.Date} keeps ten offers in reach, oldest first, replacing those removed"); break; }
            if (campaign.PaymentPending) campaign.PayNow();
        }
        check(taken > .03 * offerDays && taken < .07 * offerDays, $"about one offer in twenty is taken each day ({taken} of {offerDays})");
        check(expired > 0, $"offers leave once their location can no longer be reached by their expiry date ({expired})");
        check(board.HasUnseenOffers, "replacement offers arrive unseen");

        var twin = CampaignChecks.NewCompany(77); var other = CampaignChecks.NewCompany(77);
        for (var day = 0; day < 40; day++) { twin.AdvanceOneDay(); other.AdvanceOneDay(); }
        check(Json(twin) == Json(other), "the same seed generates the same offers and removals");
        var reloaded = Campaign.Restore(twin.Snapshot());
        for (var day = 0; day < 20; day++) { twin.AdvanceOneDay(); reloaded.AdvanceOneDay(); }
        check(Json(twin) == Json(reloaded), "a restored save repeats the rolls it would have made");

        // Acceptance takes the offer off the board until the next day, and keeps its expiry date as the deadline.
        var cash = campaign.Cash; var date = campaign.Date;
        var offer = board.Available[3];
        var deadlineDays = campaign.DeadlineDays(offer);
        campaign.AcceptMission(offer.Id);
        check(board.Current == offer && board.Available.Count == MissionTuning.BoardSize - 1 && !board.Available.Contains(offer),
            "accepted offer moves to current mission and leaves a gap on the board");
        check(board.Deadline == offer.Expires && deadlineDays == offer.Expires!.Value.DayNumber - date.DayNumber,
            "the offer's expiry date becomes the deadline");
        check(campaign.Cash == cash && campaign.Date == date && campaign.Snapshot().Events.Length == 0,
            "acceptance does not charge cash, advance time, or schedule an event");
        Reject(() => campaign.AcceptMission(board.Available[0].Id), check, "cannot accept while a mission is active");
        Reject(() => board.Accept(offer.Id), check, "the accepted mission is no longer on the board");
        var restored = Campaign.Restore(campaign.Snapshot());
        check(restored.Missions.Current?.Id == offer.Id && restored.Missions.Deadline == board.Deadline, "current mission and deadline survive restoration");
        campaign.AdvanceOneDay();
        check(board.Available.Count == MissionTuning.BoardSize && board.Current == offer, "the next day refills the board");
        for (var day = 0; day < 30; day++) campaign.AdvanceOneDay();
        check(board.Current == offer && board.Available.All(item => item.Id != offer.Id), "the daily roll never removes the accepted mission");
        board.Abandon();
        check(board.Current is null && board.Deadline is null && board.Find(offer.Id) is null && board.Available.Count == MissionTuning.BoardSize,
            "an abandoned mission is gone for good");
        check(campaign.Cash == cash, "abandonment has no financial effects");

        // Offers posted in transit lie around the destination of the current jump.
        var traveller = CampaignChecks.NewCompany();
        var target = chart.WithinJumps(chart.StartingSystemId, 1).First(id => id != chart.StartingSystemId && chart.JumpDays(chart.StartingSystemId, id) >= 3);
        traveller.PlotJourney(target); traveller.Embark();
        traveller.AcceptMission(traveller.Missions.Available[0].Id);
        traveller.AdvanceOneDay();
        var posted = traveller.Missions.Available.Where(item => item.Posted == traveller.Date).ToArray();
        check(!traveller.Travel.InOrbit && traveller.MissionOrigin == target && posted.Length >= 1
            && posted.All(item => chart.WithinJumps(target, MissionTuning.LocationJumps).Contains(item.SystemId)),
            "offers generated in transit are near the system being jumped to");
        check(traveller.TravelDaysTo(target) == traveller.Travel.DaysRemaining, "travel estimates finish the current jump first");
        check(posted.All(item => item.Expires!.Value.DayNumber - traveller.Date.DayNumber - traveller.TravelDaysTo(item.SystemId)
                is >= MissionTuning.MinExpirySlackDays and <= MissionTuning.MaxExpirySlackDays),
            "offers posted in transit expire 7–21 days after the company could reach them, finishing the current jump first");

        // Travelling away leaves offers behind once they can no longer be reached in time.
        var leaver = CampaignChecks.NewCompany(3);
        var far = chart.Systems.OrderByDescending(system => chart.Distance(chart.StartingSystemId, system.Id))
            .Select(system => system.Id).First(id => chart.Plot(chart.StartingSystemId, id) is not null);
        var behind = leaver.Missions.Available.ToArray();
        leaver.PlotJourney(far); leaver.Embark();
        for (var day = 0; day < 40 && leaver.Missions.Available.Any(item => behind.Contains(item)); day++)
        {
            leaver.AdvanceOneDay();
            if (leaver.PaymentPending) leaver.PayNow();
            if (leaver.Missions.Available.Any(item => leaver.DeadlineDays(item) is null))
            { check(false, $"on {leaver.Date} every offer on the board can still be reached in time"); break; }
        }
        check(leaver.Missions.Available.All(item => !behind.Contains(item)), "offers left behind leave the board");
        var lapsedOffer = leaver.Missions.Available[0] with { Expires = leaver.Date.AddDays(-1) };
        check(leaver.DeadlineDays(lapsedOffer) is null, "an offer past its expiry date cannot be reached in time");

        var good = campaign.Snapshot().Missions!;
        var first = good.Offers[0];
        Reject(() => MissionBoard.Restore(good with { Offers = [.. good.Offers, first with { Id = "offer-9999" }] }, campaign.Date), check, "more than ten offers are rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { SystemId = "nowhere" }, .. good.Offers[1..]] }, campaign.Date), check, "unknown locations are rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Opposition = [new("missing", WarriorExperience.Sergeant), .. first.Opposition[1..]] }, .. good.Offers[1..]] }, campaign.Date),
            check, "unknown enemy mechs are rejected");
        var formerRanks = System.Text.Json.JsonSerializer.Serialize(good, CampaignStore.JsonOptions).Replace("\"Rank\": \"Corporal\"", "\"Rank\": \"Green\"")
            .Replace("\"Rank\": \"Sergeant\"", "\"Rank\": \"Regular\"").Replace("\"Rank\": \"Lieutenant\"", "\"Rank\": \"Veteran\"").Replace("\"Rank\": \"Captain\"", "\"Rank\": \"Elite\"");
        check(formerRanks.Contains("\"Rank\": \"") && System.Text.Json.JsonSerializer.Deserialize<MissionSnapshot>(formerRanks, CampaignStore.JsonOptions)!.Offers
                .SelectMany(offer => offer.Opposition).Select(item => item.Rank).SequenceEqual(good.Offers.SelectMany(offer => offer.Opposition).Select(item => item.Rank)),
            "enemy ranks saved under their former names (Green, Regular, Veteran, Elite) load as Corporal, Sergeant, Lieutenant and Captain");
        var unrolled = good with { Offers = [first with { Opposition = [.. first.Opposition.Select(item => item with { Skills = null })] }, .. good.Offers[1..]] };
        var json = System.Text.Json.JsonSerializer.Serialize(unrolled, CampaignStore.JsonOptions);
        var unrolledBoard = MissionBoard.Restore(System.Text.Json.JsonSerializer.Deserialize<MissionSnapshot>(json, CampaignStore.JsonOptions)!, campaign.Date);
        check(!json.Contains("\"Skills\": null") && unrolledBoard.Available.Single(offer => offer.Id == first.Id).Opposition
                .All(item => item.Skills is null && item.PilotSkills == EnemySkills.Uniform(item.Rank)),
            "an offer saved before enemy skills were rolled loads, its pilots with their rank's uniform skills");
        var misranked = first.Opposition[0] with { Skills = new EnemySkills(2, 2, 2, 2) };
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Opposition = [misranked with { Rank = WarriorExperience.Corporal }, .. first.Opposition[1..]] },
            .. good.Offers[1..]] }, campaign.Date), check, "an enemy pilot whose rank does not match its skills is rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Opposition = [first.Opposition[0] with { Skills = new EnemySkills(1, 7, 7, 7) },
            .. first.Opposition[1..]] }, .. good.Offers[1..]] }, campaign.Date), check, "an enemy skill outside 2–7 is rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Opposition = [] }, .. good.Offers[1..]] }, campaign.Date), check, "an empty opposition is rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Kind = MissionKind.Patrol, PatrolLocations = 3, Opposition = [.. first.Opposition.Select(item => item with { Group = null, Wave = null })] },
            .. good.Offers[1..]] }, campaign.Date),
            check, "a patrol whose opposition is not grouped by leg is rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Kind = 0 }, .. good.Offers[1..]] }, campaign.Date), check, "an offer without a contract kind is rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Posted = campaign.Date.AddDays(1) }, .. good.Offers[1..]] }, campaign.Date), check, "future offers are rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Expires = first.Posted.AddDays(-1) }, .. good.Offers[1..]] }, campaign.Date), check,
            "an offer expiring before it was posted is rejected");
        var undated = campaign.Snapshot();
        undated = undated with { Missions = undated.Missions! with { Offers = [.. undated.Missions!.Offers.Select(item => item with { Expires = null })] } };
        var undatedJson = System.Text.Json.JsonSerializer.Serialize(undated, CampaignStore.JsonOptions);
        var dated = Campaign.Restore(System.Text.Json.JsonSerializer.Deserialize<CampaignSnapshot>(undatedJson, CampaignStore.JsonOptions)!);
        check(!undatedJson.Contains("\"Expires\"") && dated.Missions.Available.All(item => item.Expires == dated.Date.AddDays(dated.TravelDaysTo(item.SystemId)!.Value
                + MissionTuning.LegacyExpirySlackDays)),
            "offers saved before expiry dates expire fourteen days after their location can be reached");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Id = good.Offers[1].Id }, .. good.Offers[1..]] }, campaign.Date), check, "duplicate offer IDs are rejected");
        Reject(() => MissionBoard.Restore(good with { NextOfferNumber = 1 }, campaign.Date), check, "offer IDs must precede the next offer number");
        Reject(() => MissionBoard.Restore(good with { Deadline = campaign.Date }, campaign.Date), check, "a deadline needs a current mission");
        Reject(() => MissionBoard.Restore(good with { SeenMissionIds = ["missing"] }, campaign.Date), check, "unknown seen IDs are rejected");
        Reject(() => MissionBoard.Restore(good with { SeenMissionIds = [first.Id, first.Id] }, campaign.Date), check, "duplicate seen IDs are rejected");
        Reject(() => MissionBoard.Restore(good with { SeenMissionIds = null! }, campaign.Date), check, "null seen list is rejected");
        Reject(() => MissionBoard.Restore(good with { Offers = null! }, campaign.Date), check, "null offer list is rejected");
        Reject(() => Campaign.Restore(campaign.Snapshot() with { Missions = null }), check, "current saves require mission state");

        foreach (var version in new[] { 1, 2, 5 })
        {
            var legacy = version == 5 ? campaign.Snapshot() with { Version = 5, Missions = new(null!, null, null, null!, 0, 0) }
                : CampaignChecks.Legacy(campaign.Snapshot(), version) with { Missions = null };
            if (version == 1) legacy = legacy with { Roster = null };
            var migrated = Campaign.Restore(legacy);
            check(migrated.Missions.Current is null && migrated.Missions.HasUnseenOffers && migrated.Missions.Available.Count == MissionTuning.BoardSize
                && migrated.Cash == campaign.Cash, $"version {version} saves receive a fresh unseen board without changing finances");
        }

        campaign.AcceptMission(board.Available[0].Id);
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mech-missions-{Guid.NewGuid():N}.json");
        try
        {
            var store = new CampaignStore(path); store.Save(campaign);
            var loaded = store.Load();
            check(Json(loaded) == Json(campaign), "disk round trip preserves offers, selection, deadline and browsing history");
            loaded.Missions.Abandon(); store.Save(loaded);
            check(store.Load().Missions.Current is null, "disk round trip preserves abandonment");
        }
        finally { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
    }

    private static void CheckOffers(IEnumerable<MissionOffer> offers, Action<bool, string> check)
    {
        foreach (var offer in offers)
        {
            var low = MissionGenerator.Difficulty(offer.Opposition) * MissionTuning.CBillsPerDifficulty * (1 - MissionTuning.RewardVariation);
            var high = MissionGenerator.Difficulty(offer.Opposition) * MissionTuning.CBillsPerDifficulty * (1 + MissionTuning.RewardVariation);
            var objective = offer.Kind switch
            {
                MissionKind.Raid => MissionTuning.RaidObjective, MissionKind.Defense => MissionTuning.DefenseObjective,
                MissionKind.TakeAndHold => MissionTuning.TakeAndHoldObjective(offer.ReinforcementWaves), _ => MissionTuning.PatrolObjective,
            };
            var grouped = offer.Kind == MissionKind.Patrol
                ? offer.PatrolLocations is >= MissionTuning.MinPatrolLocations and <= MissionTuning.MaxPatrolLocations
                    && Enumerable.Range(0, offer.PatrolGroups).All(group => offer.Opposition.Any(item => item.Group == group))
                    && offer.Opposition.All(item => item.Group is { } group && group < offer.PatrolGroups && item.Wave is null)
                : offer.Kind == MissionKind.TakeAndHold
                ? offer.PatrolLocations == 0 && offer.ReinforcementWaves is >= MissionTuning.MinWaves and <= MissionTuning.MaxWaves
                    && Enumerable.Range(0, offer.ReinforcementWaves + 1).All(wave => offer.Opposition.Any(item => item.Wave == wave))
                    && offer.Opposition.All(item => item.Group is null && item.Wave is not null)
                : offer.PatrolLocations == 0 && offer.Opposition.All(item => item.Group is null && item.Wave is null);
            var valid = offer.Opposition.Length > 0 && grouped
                && offer.Objective == objective && !string.IsNullOrWhiteSpace(offer.Briefing)
                && offer.Payment >= low * MissionTuning.MinPaymentShare - MissionTuning.RewardRounding
                && offer.Payment + offer.InsuranceLimit <= high + 2 * MissionTuning.RewardRounding
                && offer.SalvagePicks is >= 0 and <= MissionTuning.MaxSalvagePicks && offer.InsuranceLimit >= 0
                && offer.Payment % MissionTuning.RewardRounding == 0 && offer.InsuranceLimit % MissionTuning.RewardRounding == 0;
            if (!valid) { check(false, $"{offer.Name} has an opposition suited to its kind and rewards scaled to its difficulty"); return; }
        }
        check(true, "offers have an opposition suited to their kind and rewards scaled to their difficulty");
    }

    private static void CheckLances(Action<bool, string> check)
    {
        var chart = StarChart.Instance;
        var single = MissionGenerator.Generate(new MissionRandom(77), 1, Campaign.StartDate, chart.StartingSystemId, chart);
        check(JsonSerializer.Serialize(single) == JsonSerializer.Serialize(MissionGenerator.Generate(new MissionRandom(77), 1, Campaign.StartDate, chart.StartingSystemId, chart, mechs: 4)),
            "an offer is generated for one full lance by default");
        double Tons(int mechs) => Enumerable.Range(0, 300).Select(i => MissionGenerator.Generate(new MissionRandom((ulong)i), 1, Campaign.StartDate, chart.StartingSystemId, chart, mechs: mechs))
            .Average(offer => offer.OppositionTonnage / offer.ChallengeShare);
        var offers = Enumerable.Range(0, 300).Select(i => MissionGenerator.Generate(new MissionRandom((ulong)i), 1, Campaign.StartDate, chart.StartingSystemId, chart, mechs: 12)).ToArray();
        var singleTons = Tons(4); var halfTons = Tons(2);
        var tripleTons = offers.Average(offer => offer.OppositionTonnage / offer.ChallengeShare);
        check(tripleTons / singleTons is > 2.7 and < 3.3, $"each full lance adds its own share of opposition tonnage ({singleTons:0} t for one lance, {tripleTons:0} t for three)");
        check(halfTons / singleTons is > .4 and < .6, $"a half-filled lance meets about half the opposition tonnage ({halfTons:0} t for two mechs, {singleTons:0} t for four)");
        var once = new MissionRandom(11); var empty = new MissionRandom(11);
        check(Math.Abs(MissionGenerator.ChallengeTonnage(empty, new Reputation(), 0) - MissionGenerator.ChallengeTonnage(once, new Reputation(), 1)) < 1e-9,
            "a company with no mechs in lances is offered work as if it had one");
        var starting = new Campaign(31);
        var draft = new InitialDraft(StartingScenario.StartingOut) { ForceName = "Two Lights" };
        foreach (var pool in draft.ActivePools) draft.Select(pool, 0);
        var state = starting.Missions.RandomState;
        starting.EstablishCompany(draft);
        var expected = MissionBoard.Create(state, starting.Date, starting.MissionOrigin, starting.Reputation, mechs: 2);
        check(starting.Roster!.LanceMechCount == 2 && JsonSerializer.Serialize(starting.Missions.Available) == JsonSerializer.Serialize(expected.Available),
            "a company starting out with two mechs has its first offers posted for two mechs");
        double Posted(int mechs)
        {
            var daily = MissionBoard.Create(9, Campaign.StartDate, chart.StartingSystemId, new Reputation());
            var first = daily.Available.Select(item => item.Id).ToHashSet();
            for (var day = 1; day <= 30; day++) daily.AdvanceDay(Campaign.StartDate.AddDays(day), chart.StartingSystemId, new Reputation(), mechs);
            return daily.Available.Where(item => !first.Contains(item.Id)).Average(item => item.OppositionTonnage / item.ChallengeShare);
        }
        var fullDaily = Posted(4); var lightDaily = Posted(1);
        check(lightDaily / fullDaily < .6, $"each day's new offers follow the mechs now in lances ({lightDaily:0} t for one mech, {fullDaily:0} t for four)");
        var board = MissionBoard.Create(5, Campaign.StartDate, chart.StartingSystemId, new Reputation(), lances: 2);
        var restored = MissionBoard.Restore(board.Snapshot(), Campaign.StartDate);
        check(board.Snapshot().Lances == 2 && restored.Lances == 2 && JsonSerializer.Serialize(restored.Snapshot()) == JsonSerializer.Serialize(board.Snapshot()),
            "a board for several lances keeps its lance count through a save");
        check(MissionBoard.Create(5, Campaign.StartDate, chart.StartingSystemId, new Reputation()).Snapshot().Lances is null, "a one-lance board saves as before");
        var mean = (double)offers.Average(offer => offer.Payment + offer.InsuranceLimit + offer.SalvagePicks * MissionTuning.CBillsPerSalvagePick);
        var singles = SampleOffers.Value.Take(300).ToArray();
        check(mean > 2 * singles.Average(offer => offer.Payment + offer.InsuranceLimit + offer.SalvagePicks * MissionTuning.CBillsPerSalvagePick),
            "rewards grow with the opposition of every lance");
    }

    private static void CheckChallenge(Action<bool, string> check)
    {
        var none = new Reputation();
        check(Math.Abs(MissionGenerator.DefaultTonnage(none) - MissionTuning.MinChallengeTons) < 1e-9, "no reputation sets the minimum default tonnage");
        var mixed = new Reputation();
        mixed.Adjust(Faction.Davion, 400); mixed.Adjust(Faction.Kurita, -300); mixed.Adjust(Faction.Steiner, 200);
        check(Math.Abs(MissionGenerator.DefaultTonnage(mixed) - 160) < 1e-9,
            "each faction counts from zero up: Davion +40, Kurita −30 and Steiner +20 sum to 60, a 160 t default");
        var hated = new Reputation();
        foreach (var faction in Enum.GetValues<Faction>()) hated.Adjust(faction, -1000);
        check(Math.Abs(MissionGenerator.DefaultTonnage(hated) - MissionTuning.MinChallengeTons) < 1e-9, "negative standing never lowers the default below the minimum");
        var honored = new Reputation();
        foreach (var faction in Enum.GetValues<Faction>()) honored.Adjust(faction, 1000);
        var capped = new Reputation();
        foreach (var faction in new[] { Faction.Davion, Faction.Kurita, Faction.Liao }) capped.Adjust(faction, 1000);
        check(Math.Abs(MissionGenerator.DefaultTonnage(honored) - MissionTuning.MaxChallengeTons) < 1e-9
            && Math.Abs(MissionGenerator.DefaultTonnage(capped) - MissionTuning.MaxChallengeTons) < 1e-9,
            "a summed standing of 300 or more sets the 400 t maximum");
        var random = new MissionRandom(11);
        var draws = Enumerable.Range(0, 4000).Select(_ => MissionGenerator.ChallengeTonnage(random, none, ForceRoster.LanceSize) / MissionTuning.MinChallengeTons).ToArray();
        var near = draws.Count(value => Math.Abs(value - 1) <= .15) / (double)draws.Length;
        check(near is > .45 and < .55 && draws.All(value => value >= MissionTuning.MinChallengeMultiplier - 1e-9 && value <= MissionTuning.MaxChallengeMultiplier + 1e-9),
            $"half of all challenge rolls lie within ±15% of the default ({near:P0}), clamped to 0.5–1.75×");
        var two = new MissionRandom(11); var one = new MissionRandom(11);
        check(Math.Abs(MissionGenerator.ChallengeTonnage(two, mixed, 2) - .5 * MissionGenerator.ChallengeTonnage(one, mixed, 4)) < 1e-9,
            "the challenge tonnage is a quarter of the per-lance default for each mech in lances");
        var fills = Enumerable.Range(0, 300).Select(i => (Target: 80.0 + i * 2, Mechs: MissionGenerator.Fill(new MissionRandom((ulong)i), 80 + i * 2, MissionTuning.WeightOdds))).ToArray();
        var worst = fills.Max(item => Math.Abs(item.Mechs.Sum(MissionTuning.ChallengeTons) - item.Target));
        check(fills.All(item => item.Mechs.Count > 0) && worst <= 20, $"an opposition is filled to within 20 t of its target (worst {worst:0} t)");
        CheckEnemyPilots(none, mixed, honored, check);
    }

    private static void CheckEnemyPilots(Reputation none, Reputation mixed, Reputation honored, Action<bool, string> check)
    {
        check(Math.Abs(MissionGenerator.EnemyPoints(none) - 12) < 1e-9 && Math.Abs(MissionGenerator.EnemyPoints(honored) - 40) < 1e-9
            && Math.Abs(MissionGenerator.EnemyPoints(mixed) - 17.6) < 1e-9,
            "enemy pilots aim for 12 skill points at no reputation and 40 at the cap, scaling with standing as tonnage does (60 standing: 17.6)");
        foreach (var (target, typical) in new[] { (12.0, WarriorExperience.Corporal), (40.0, WarriorExperience.Lieutenant) })
        {
            var random = new MissionRandom(7);
            var pilots = Enumerable.Range(0, 4000).Select(_ => MissionGenerator.EnemyPilotSkills(random, target)).ToArray();
            var mean = pilots.Average(item => item.Points);
            var share = pilots.Count(item => item.Rank == typical) / (double)pilots.Length;
            var ranks = pilots.Select(item => item.Rank).Distinct().Count();
            var mixedSkills = pilots.Count(item => new[] { item.Gunnery, item.Piloting, item.Sensors, item.Grit }.Distinct().Count() > 1) / (double)pilots.Length;
            check(Math.Abs(mean - target) < 1.5 && share > .7 && ranks >= 2 && mixedSkills > .9 && pilots.All(item => item.Valid),
                $"enemy pilots aiming for {target} points average {mean:0.0}, mostly {typical} ({share:P0}) across {ranks} ranks, "
                + $"with uneven skills ({mixedSkills:P0})");
        }
        var chart = StarChart.Instance;
        double MeanPoints(Reputation reputation) => Enumerable.Range(0, 200)
            .SelectMany(i => MissionGenerator.Generate(new MissionRandom((ulong)i), 1, Campaign.StartDate, chart.StartingSystemId, chart, reputation).Opposition)
            .Average(item => item.PilotSkills.Points);
        var offers = Enumerable.Range(0, 200).Select(i => MissionGenerator.Generate(new MissionRandom((ulong)i), 1, Campaign.StartDate, chart.StartingSystemId, chart, honored)).ToArray();
        check(offers.SelectMany(offer => offer.Opposition).All(item => item.Skills is { } skills && skills.Valid && skills.Rank == item.Rank),
            "every enemy pilot in an offer has rolled skills, and its rank is the one those skills make");
        var low = MeanPoints(none); var high = MeanPoints(honored);
        check(Math.Abs(low - 12) < 1.5 && Math.Abs(high - 40) < 1.5, $"offers' enemy pilots average {low:0.0} points at no reputation and {high:0.0} at the cap");
        var pilot = MissionTuning.EnemyPilot(EnemyMech.Piloted("locust", new EnemySkills(3, 5, 6, 7)), 2);
        check(pilot.Gunnery == 3 && pilot.Piloting == 5 && pilot.Sensors == 6 && pilot.Grit == 7 && pilot.Rank == WarriorExperience.Corporal
                && pilot.Callsign == "Corporal 2",
            "an enemy pilot fights with its rolled skills and is called by the rank they make");
        check(MissionTuning.EnemyPilot(WarriorExperience.PrivateFirstClass, 3).Callsign == "Private First Class 3"
                && Enum.GetValues<WarriorExperience>().All(rank => MissionTuning.EnemyPilot(rank, 1).Rank == rank),
            "a rank's uniform skills make that rank, Private to Captain");
        check(MissionTuning.RankMultiplier.SequenceEqual([.6, .7, .8, 1, 1.25, 1.5])
                && Math.Abs(MissionGenerator.Difficulty([new("locust", WarriorExperience.Private), new("locust", WarriorExperience.PrivateFirstClass)])
                    - DraftCatalog.Mech("locust").Tonnage * 1.3) < 1e-9,
            "difficulty weights Private 0.6 and Private First Class 0.7, below Corporal's 0.8");
    }

    /// <summary>Every enemy drawn is a combat vehicle or a BattleMech at even odds, and a vehicle counts half its tons.</summary>
    private static void CheckVehicleOpposition(Action<bool, string> check)
    {
        var units = SampleOffers.Value.SelectMany(offer => offer.Opposition).Select(item => UnitCatalog.Spec(item.MechId)).ToArray();
        var vehicles = units.Count(item => item.IsVehicle) / (double)units.Length;
        // About half the units drawn are vehicles (52% over these offers).
        check(vehicles is > .45 and < .62 && units.Where(item => item.IsVehicle).Select(item => item.Id).Distinct().Count() > 30,
            $"oppositions mix combat vehicles and BattleMechs, drawn at even odds ({vehicles:P0} vehicles)");
        check(SampleOffers.Value.Count(offer => offer.Opposition.Any(item => UnitCatalog.Spec(item.MechId).IsVehicle)
            && offer.Opposition.Any(item => !UnitCatalog.Spec(item.MechId).IsVehicle)) > SampleOffers.Value.Length / 2,
            "most oppositions hold both vehicles and mechs (84% over these offers)");
        var mixed = new[] { EnemyMech.Piloted("scorpion", EnemySkills.Uniform(WarriorExperience.Sergeant)), EnemyMech.Piloted("griffin", EnemySkills.Uniform(WarriorExperience.Sergeant)) };
        var offer = SampleOffers.Value.First(item => item.Kind == MissionKind.Raid) with { Opposition = mixed };
        check(Math.Abs(offer.OppositionTonnage - (12.5 + 55)) < 1e-9 && Math.Abs(MissionGenerator.Difficulty(mixed) - 67.5) < 1e-9
            && offer.OppositionParts.Single().Tonnage == 67.5,
            "a 25-ton Scorpion counts 12.5 t toward the challenge, the relative strength and the reward");
        check(RelativeStrength.Adjective(199.5, 400) == "trivial" && RelativeStrength.Adjective(200, 400) == "easy", "half tons rate like whole ones");
    }

    private static void CheckPatrols(StarChart chart, Action<bool, string> check)
    {
        var patrols = SampleOffers.Value
            .Where(offer => offer.Kind == MissionKind.Patrol).ToArray();
        var others = SampleOffers.Value
            .Where(offer => offer.Kind is MissionKind.Raid or MissionKind.Defense).ToArray();
        var ratio = patrols.Average(offer => offer.OppositionTonnage) / others.Average(offer => offer.OppositionTonnage);
        check(ratio is > 1.35 and < 1.65, $"patrols field half as much tonnage again as raids and defenses ({ratio:0.00}×)");
        var light = patrols.SelectMany(offer => offer.Opposition).Average(item => UnitCatalog.Spec(item.MechId).Tonnage);
        var usual = others.SelectMany(offer => offer.Opposition).Average(item => UnitCatalog.Spec(item.MechId).Tonnage);
        check(light < usual - 3, $"patrol units are lighter on average ({light:0} t against {usual:0} t)");
        var counts = patrols.GroupBy(offer => offer.PatrolLocations).ToDictionary(group => group.Key, group => group.Count() * 100.0 / patrols.Length);
        check(counts.Keys.Order().SequenceEqual([2, 3, 4]) && counts[2] is > 18 and < 32 && counts[3] is > 34 and < 56 && counts[4] is > 23 and < 37,
            $"patrols have 2, 3 or 4 locations about 25/45/30% of the time ({string.Join(", ", counts.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}: {pair.Value:0}%"))})");
        var unbalanced = patrols.Where(offer => offer.PatrolGroups > 1).Select(offer =>
        {
            var tons = Enumerable.Range(0, offer.PatrolGroups).Select(group => offer.Opposition.Where(item => item.Group == group)
                .Sum(item => MissionTuning.ChallengeTons(UnitCatalog.Spec(item.MechId)))).ToArray();
            return tons.Max() - tons.Min();
        }).Max();
        check(unbalanced <= 45, $"a patrol's groups carry similar tonnage (largest spread {unbalanced} t)");
        check(patrols.All(offer => offer.PatrolGroups == offer.PatrolLocations - 1 && offer.PatrolPoints == offer.PatrolLocations - 1
            && offer.Name.EndsWith(chart[offer.SystemId].Name) && offer.Briefing.Contains("patrolled")),
            "a patrol has one group per leg between locations and names its location");

        // An offer saved before contract kinds carried only a raid flag.
        var legacy = """{"Id":"offer-1","Name":"Defense of Galatea","Briefing":"B.","Objective":"O.","SystemId":"x","Posted":"3025-01-01","Opposition":[],"Payment":1,"SalvagePicks":0,"InsuranceLimit":0,"Employer":null,"Opponent":null,"Raid":false}""";
        var old = JsonSerializer.Deserialize<MissionOffer>(legacy, CampaignStore.JsonOptions)!.Upgraded();
        var raid = JsonSerializer.Deserialize<MissionOffer>(legacy.Replace("\"Raid\":false", "\"Raid\":true"), CampaignStore.JsonOptions)!.Upgraded();
        check(old.Kind == MissionKind.Defense && raid.Kind == MissionKind.Raid && old.LegacyRaid is null
            && !JsonSerializer.Serialize(old, CampaignStore.JsonOptions).Contains("\"Raid\""), "an offer saved with a raid flag loads as a raid or a defense");
    }

    private static void CheckTakeAndHold(StarChart chart, Action<bool, string> check)
    {
        var offers = SampleOffers.Value.ToArray();
        var holds = offers.Where(offer => offer.Kind == MissionKind.TakeAndHold).ToArray();
        var standard = offers.Where(offer => offer.Kind is MissionKind.Raid or MissionKind.Defense).Average(offer => offer.OppositionTonnage);
        var waves = holds.GroupBy(offer => offer.ReinforcementWaves).ToDictionary(group => group.Key, group => group.Count() * 100.0 / holds.Length);
        check(waves.Keys.Order().SequenceEqual([1, 2, 3]) && waves.Values.All(share => share is > 26 and < 40),
            $"a Take and Hold has 1, 2 or 3 reinforcement waves, about equally often ({string.Join(", ", waves.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}: {pair.Value:0}%"))})");
        double Share(int wave) => holds.Where(offer => offer.ReinforcementWaves >= wave)
            .Average(offer => offer.Opposition.Where(item => item.Wave == wave).Sum(item => MissionTuning.ChallengeTons(UnitCatalog.Spec(item.MechId)))) / standard;
        var shares = Enumerable.Range(0, MissionTuning.MaxWaves + 1).Select(Share).ToArray();
        check(shares.All(share => share is > .4 and < .62),
            $"the garrison and each wave carry about half of a raid's tonnage ({string.Join(", ", shares.Select(share => $"{share:0.00}×"))})");
        check(holds.All(offer => offer.Opposition.Select(item => item.Wave ?? -1).SequenceEqual(offer.Opposition.Select(item => item.Wave ?? -1).Order())
                && offer.Opposition.Any(item => item.Wave == 0) && Math.Abs(offer.ChallengeShare - .5 * (1 + offer.ReinforcementWaves)) < 1e-9),
            "a Take and Hold lists its garrison first, then each wave in order");
        var names = new[] { "Take and Hold at", "Seizure of", "Securing" };
        check(holds.All(offer => names.Any(name => offer.Name.StartsWith(name, StringComparison.Ordinal)) && offer.Name.EndsWith(chart[offer.SystemId].Name)
                && offer.Objective == MissionTuning.TakeAndHoldObjective(offer.ReinforcementWaves) && offer.Briefing.Contains("held against")),
            "a Take and Hold is named for its location and asks to take the objective, then hold it against its waves");
        check(MissionTuning.TakeAndHoldObjective(1) == "Take the objective, then hold it against 1 reinforcement wave."
            && MissionTuning.TakeAndHoldObjective(2) == "Take the objective, then hold it against 2 reinforcement waves.", "the objective counts its waves");
        var hold = holds[0];
        check(MissionsPanel.TakeAndHoldText(hold).StartsWith("A garrison · ", StringComparison.Ordinal)
            && hold.OppositionParts.Select(part => part.Name).SequenceEqual(Enumerable.Range(0, hold.ReinforcementWaves + 1).Select(wave => wave == 0 ? "Garrison" : $"Wave {wave}"))
            && MissionsPanel.ContractTerms(hold).Contains("CONTRACT  Take and Hold") && MissionsPanel.ContractTerms(hold).Contains("TAKE AND HOLD  A garrison · "),
            "the offer's terms give the garrison and its waves");
        var simulated = MissionGenerator.SimulatedTakeAndHold(new MissionRandom(3), new Reputation());
        check(simulated.Kind == MissionKind.TakeAndHold && simulated.ReinforcementWaves is >= 1 and <= 3 && simulated.Opposition.Any(item => item.Wave == 0),
            "a simulated Take and Hold rolls a garrison and waves");

        var campaign = CampaignChecks.NewCompany();
        var good = campaign.Snapshot().Missions!;
        var first = good.Offers[0];
        MissionBoard? Restore(MissionOffer offer)
        {
            try { return MissionBoard.Restore(good with { Offers = [offer, .. good.Offers[1..]] }, campaign.Date); } catch (ArgumentException) { return null; }
        }
        var garrisonOnly = hold.Opposition.Where(item => item.Wave == 0).ToArray();
        var plain = good.Offers.First(offer => offer.Kind != MissionKind.TakeAndHold);
        check(Restore(hold with { Id = first.Id, Posted = first.Posted }) is not null, "a saved Take and Hold loads");
        check(Restore(hold with { Id = first.Id, Posted = first.Posted, Opposition = garrisonOnly }) is null
            && Restore(hold with { Id = first.Id, Posted = first.Posted, Opposition = [.. hold.Opposition.Select(item => item with { Wave = null })] }) is null
            && Restore(plain with { Id = first.Id, Posted = first.Posted, Opposition = [.. plain.Opposition.Select(item => item with { Wave = 1 })] }) is null,
            "a Take and Hold without waves, or waves outside a Take and Hold, are rejected");
        check(!JsonSerializer.Serialize(plain.Opposition[0], CampaignStore.JsonOptions).Contains("Wave"), "an enemy outside a Take and Hold saves no wave");
    }

    private static void CheckSides(StarChart chart, Action<bool, string> check)
    {
        StarSystem Named(string name) => chart.Systems.Single(system => system.Name == name);
        bool IsHouse(Faction? faction) => faction is { } f && Factions.Spec(f).GreatHouse;
        bool Borders(string id, Faction house) => chart.WithinJumps(id, MissionTuning.BorderJumps).Any(near => chart[near].Faction == house);
        var random = new MissionRandom(2025);
        var offers = new List<MissionOffer>();
        foreach (var origin in new[] { "Galatea", "Luthien", "New Avalon", "Terra", "Sian", "Alpheratz" })
            for (var i = 0; i < 150; i++)
                offers.Add(MissionGenerator.Generate(random, i + 1, Campaign.StartDate, Named(origin).Id, chart));
        CheckOffers(offers, check);
        string Rule(MissionOffer offer)
        {
            var (employer, opponent, place) = (offer.Employer, offer.Opponent, chart[offer.SystemId]);
            if (employer.Kind == PartyKind.LocalForces) return "local forces never hire";
            var attacking = MissionGenerator.Attacking(offer.Kind);
            if (employer.Kind == PartyKind.Pirates)
                return !attacking ? "pirates only attack"
                    : opponent.Kind == PartyKind.Faction && opponent.Faction != place.Faction ? "pirates only fight the House holding the target"
                    : opponent.Kind == PartyKind.Pirates ? "pirates never fight pirates" : "";
            if (employer.Faction == Faction.ComStar)
                return place.Owner is null ? "ComStar works at held systems"
                    : opponent.Kind == PartyKind.Faction && !IsHouse(opponent.Faction) ? "ComStar fights Houses, pirates or local forces"
                    : opponent.Faction is { } house && house != place.Faction && !Borders(offer.SystemId, house) ? "ComStar fights the House holding or bordering the location" : "";
            var own = employer.Faction!.Value;
            return opponent.Kind switch
            {
                PartyKind.Pirates when attacking || place.Faction != own => "Houses guard their own worlds against pirates",
                PartyKind.LocalForces when !attacking || place.Faction == own => "Houses attack local forces away from their own worlds",
                PartyKind.Faction when opponent.Faction == Faction.ComStar && (!attacking || place.Faction != own) => "Houses remove ComStar from their own worlds",
                PartyKind.Faction when IsHouse(opponent.Faction) && attacking && (place.Faction != opponent.Faction || !Borders(offer.SystemId, own))
                    => "a House attack targets a bordering rival's world",
                PartyKind.Faction when IsHouse(opponent.Faction) && !attacking && (place.Faction != own || !Borders(offer.SystemId, opponent.Faction!.Value))
                    => "a House guards its own world against a bordering rival",
                PartyKind.Faction when opponent.Faction == own => "a House never fights itself",
                _ => "",
            };
        }
        var broken = offers.Select(offer => (offer, rule: Rule(offer))).FirstOrDefault(item => item.rule.Length > 0);
        check(broken.offer is null, broken.offer is null ? "employers and opponents follow the contract rules"
            : $"{broken.offer.Name}: {broken.offer.Employer.Name} vs {broken.offer.Opponent.Name}: {broken.rule}");
        var employers = offers.GroupBy(offer => offer.Employer.Kind == PartyKind.Pirates ? "pirates" : offer.Employer.Faction == Faction.ComStar ? "ComStar" : "House")
            .ToDictionary(group => group.Key, group => group.Count() * 100.0 / offers.Count);
        // Pirates attack only, so they hire for half the offers they would otherwise: about 82/11/7%.
        check(employers["House"] is > 75 and < 88 && employers["ComStar"] is > 7 and < 15 && employers["pirates"] is > 4 and < 11,
            $"Houses, ComStar and pirates hire about 82/11/7% of the time ({string.Join(", ", employers.Select(pair => $"{pair.Key} {pair.Value:0}%"))})");
        var kinds = Enum.GetValues<MissionKind>().ToDictionary(kind => kind, kind => offers.Count(offer => offer.Kind == kind) * 100.0 / offers.Count);
        check(kinds.Values.All(share => share is > 21 and < 29),
            $"raids, defenses, patrols and Take and Holds are each about a quarter of offers ({string.Join(", ", kinds.Select(pair => $"{pair.Key} {pair.Value:0}%"))})");
        check(offers.Any(offer => offer.Opponent.Kind == PartyKind.LocalForces) && offers.Any(offer => offer.Opponent.Faction == Faction.ComStar)
            && offers.Any(offer => offer.Kind == MissionKind.Raid && IsHouse(offer.Opponent.Faction) && IsHouse(offer.Employer.Faction))
            && offers.Any(offer => offer.Kind == MissionKind.Defense && IsHouse(offer.Opponent.Faction) && IsHouse(offer.Employer.Faction)),
            "offers include House raids and defenses, ComStar opponents and local forces");
        check(offers.Any(offer => offer.Kind == MissionKind.Patrol && offer.Employer.Faction == Faction.ComStar)
            && offers.Any(offer => offer.Kind == MissionKind.Patrol && IsHouse(offer.Employer.Faction))
            && offers.All(offer => offer.Kind != MissionKind.Patrol || offer.Employer.Kind == PartyKind.Faction),
            "Houses and ComStar post patrols, and pirates never do");
        check(offers.Any(offer => offer.Kind == MissionKind.TakeAndHold && offer.Employer.Kind == PartyKind.Pirates)
            && offers.Any(offer => offer.Kind == MissionKind.TakeAndHold && IsHouse(offer.Employer.Faction) && IsHouse(offer.Opponent.Faction)),
            "Houses and pirates post Take and Holds");
        check(offers.All(offer => offer.Name.EndsWith(chart[offer.SystemId].Name) && offer.Briefing.Contains(offer.Employer.Name)),
            "the offer names its location and the briefing its employer");

        var reputation = new Reputation();
        reputation.Adjust(Faction.Kurita, -600);
        reputation.Adjust(Faction.ComStar, -600);
        var hated = Enumerable.Range(1, 150).Select(i => MissionGenerator.Generate(random, i, Campaign.StartDate, Named("Luthien").Id, chart, reputation)).ToArray();
        check(hated.All(offer => offer.Employer.Faction is not (Faction.Kurita or Faction.ComStar)) && hated.Any(offer => offer.Opponent.Faction == Faction.Kurita),
            "a faction that hates the force posts no offers, but can still be fought");

        var campaign = CampaignChecks.NewCompany();
        var good = campaign.Snapshot().Missions!;
        var first = good.Offers[0];
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Employer = new(PartyKind.LocalForces, null, "Militia") }, .. good.Offers[1..]] }, campaign.Date),
            check, "local forces cannot hire");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Opponent = new(PartyKind.Faction, null, "Nobody") }, .. good.Offers[1..]] }, campaign.Date),
            check, "a faction party needs a tracked faction");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Opponent = first.Employer }, .. good.Offers[1..]] }, campaign.Date),
            check, "an employer cannot fight itself");
        Reject(() => MissionBoard.Restore(good with { Offers = [first with { Employer = null! }, .. good.Offers[1..]] }, campaign.Date), check, "an offer needs an employer");
        var legacy = Campaign.Restore(campaign.Snapshot() with { Version = 7 });
        check(legacy.Missions.Available.Count == MissionTuning.BoardSize && legacy.Missions.HasUnseenOffers && legacy.Missions.Current is null,
            "version 7 saves receive a fresh board of offers with employers");
    }

    /// <summary>A quick-launched mission settles its battle into the campaign once.</summary>
    private static void CheckSettlement(Action<bool, string> check)
    {
        var campaign = CampaignChecks.NewCompany(); var roster = campaign.Roster!;
        Throws(() => campaign.SettleMission(new(MissionOutcome.Success, [], 0)), check, "settling without a current mission is refused");
        var offer = campaign.Missions.Available.First(item => item.Kind is MissionKind.Raid or MissionKind.Defense); campaign.AcceptMission(offer.Id);
        var deployed = roster.Mechs.Take(2).ToArray(); var pilots = deployed.Select(mech => roster.Pilot(mech)!).ToArray();
        var sim = CombatSimulation.DeployMission(roster, deployed.Select(mech => mech.Id), offer, 5, 183);
        var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        friends[0].ApplyDamage(MechLocation.Head, 10000);
        friends[1].ApplyDamage(MechLocation.LeftArm, 20);
        // The first enemy's pilot dies: a mech's with its head, a vehicle's crew to a critical hit.
        var foe = sim.Units.First(unit => unit.Side == CombatSide.Enemy);
        if (foe.Spec.IsVehicle) foe.CrewKilled = true; else foe.ApplyDamage(MechLocation.Head, 10000);
        sim.End();
        var report = sim.MissionReport();
        check(report.Outcome == MissionOutcome.Failure && report.EnemyWarriorsSpared == offer.Opposition.Length - 1
            && report.Mechs.Select(item => item.MechId).SequenceEqual(deployed.Select(mech => mech.Id)) && report.Mechs[0].WarriorKilled && !report.Mechs[1].WarriorKilled,
            "withdrawing reports failure, the deployed mechs and the enemy MechWarriors who survived");
        var conduct = new MissionConduct(MissionOutcome.Failure, deployed.Select(mech => mech.Definition.Id).ToArray(), friends.Sum(unit => unit.ArmorLost), report.EnemyWarriorsSpared, 0, 0, 0);
        var expected = Reputation.MissionChanges(offer, conduct);
        var cash = campaign.Cash; var date = campaign.Date;
        var result = campaign.SettleMission(report);
        check(result.Payment == 0 && result.InsuranceClaim > 0 && result.Insurance == Math.Min(result.InsuranceClaim, offer.InsuranceLimit) && campaign.Cash == cash + result.Insurance && campaign.Date == date.AddDays(1) && result.Day.Advanced,
            "a failed mission pays no fee, only insurance for its damage, and takes a day");
        check(result.Reputation.OrderBy(pair => pair.Key).SequenceEqual(expected.OrderBy(pair => pair.Key))
            && Factions.All.All(faction => campaign.Reputation.Tenths(faction.Faction) == expected.GetValueOrDefault(faction.Faction)),
            "settlement applies the mission's reputation changes");
        check(campaign.Missions.Current is null && campaign.Missions.Find(offer.Id) is null, "a settled mission is finished");
        check(pilots[0].Health == WarriorHealth.Dead && deployed[0].WarriorId is null && result.Killed.SequenceEqual([pilots[0].Id])
            && pilots[1].Health == WarriorHealth.Healthy && deployed[1].WarriorId == pilots[1].Id, "a MechWarrior whose head was destroyed dies and leaves the cockpit");
        check(pilots.All(pilot => pilot.Deployments == 1 && pilot.Kills == 0) && roster.Warriors.Except(pilots).All(warrior => warrior.Deployments == 0),
            "settlement counts a deployment for each deployed pilot, the fallen included");
        check(!deployed[0].LocationIntact(MechLocation.Head) && deployed[1].Damaged
            && deployed[1].Locations.All(loc => friends[1].Locations[loc.Location] is var after
                && (loc.Armor, loc.RearArmor, loc.Structure) == (after.Armor, after.RearArmor, after.Structure))
            && deployed.All(mech => mech.Ammo.All(bin => bin.Shots == mech.Spec.Ammo.Single(stock => stock.Id == bin.Id).Shots))
            && roster.Mechs.Skip(2).All(mech => !mech.Damaged), "deployed mechs keep their damage and refill ammunition; others are untouched");
        Throws(() => campaign.SettleMission(report), check, "a mission settles only once");
        var restored = Campaign.Restore(campaign.Snapshot());
        check(Json(restored) == Json(campaign), "a settled campaign survives restoration");

        var winner = CampaignChecks.NewCompany(); var won = winner.Missions.Available[1]; winner.AcceptMission(won.Id);
        var mech = winner.Roster!.Mechs[0];
        cash = winner.Cash;
        var success = winner.SettleMission(new(MissionOutcome.Success, [new(mech.Id, mech.Locations.ToArray(), mech.Equipment.ToArray(), false, 0, 2)], won.Opposition.Length));
        var victor = winner.Roster.Pilot(mech)!;
        check(victor.Deployments == 1 && victor.Kills == 2, "settlement adds the reported kills to the pilot's record");
        var learner = CampaignChecks.NewCompany(); learner.AcceptMission(learner.Missions.Available[1].Id);
        var trained = learner.Roster!.Mechs[0]; var student = learner.Roster.Pilot(trained)!; var before = student.Spec;
        var growing = SkillGrowth.Skills.Where(skill => !SkillGrowth.Maxed(SkillGrowth.Rating(before, skill))).ToArray();
        DeployedMechReport Learned(WarriorSkill[] gains) => new(trained.Id, trained.Locations.ToArray(), trained.Equipment.ToArray(), false, 0, SkillGains: gains);
        Reject(() => learner.SettleMission(new(MissionOutcome.Failure, [Learned([growing[0], growing[0]])], 0)), check, "a skill gains at most once in a mission");
        if (SkillGrowth.Skills.FirstOrDefault(skill => SkillGrowth.Maxed(SkillGrowth.Rating(before, skill))) is var maxed && SkillGrowth.Maxed(SkillGrowth.Rating(before, maxed)))
            Reject(() => learner.SettleMission(new(MissionOutcome.Failure, [Learned([maxed])], 0)), check, "a Legendary skill cannot gain");
        learner.SettleMission(new(MissionOutcome.Failure, [Learned(growing)], 0));
        check(student.Spec == before && growing.All(skill => student.Progress[skill] == 1),
            "settlement banks each reported skill gain on the pilot, even after a failed mission");
        check(Campaign.Restore(learner.Snapshot()).Roster!.Warriors.Single(item => item.Id == student.Id).Progress == student.Progress, "banked skill gains are saved");
        check(success.Payment == won.Payment && winner.Cash == cash + won.Payment && success.Killed.Length == 0
            && (won.Employer.Faction is not { } employer || winner.Reputation.Tenths(employer) > 0), "a successful mission pays and pleases the employer");
        var hurt = CampaignChecks.NewCompany(); var raid = hurt.Missions.Available[0]; hurt.AcceptMission(raid.Id);
        var struck = hurt.Roster!.Mechs[0]; var today = hurt.Date;
        var cockpit = struck.Spec.Components.Single(item => item.Kind == ComponentKind.Cockpit).Id;
        var equipment = struck.Equipment.Select(item => item.Id == cockpit ? new EquipmentCondition(item.Id, ComponentCondition.Damaged, 1) : item).ToArray();
        hurt.SettleMission(new(MissionOutcome.Failure, [new(struck.Id, struck.Locations.ToArray(), equipment, false, 0, 0, 17)], 0));
        var patient = hurt.Roster.Pilot(struck)!;
        check(patient.Health == WarriorHealth.Injured && patient.RecoveryDate == today.AddDays(17), "an injured MechWarrior recovers after the reported injury days");
        check(!struck.Operational && struck.ConditionText(cockpit) == "Critically damaged" && struck.SystemsDamaged,
            "a struck cockpit keeps its mech out of action until repaired");
        var broke = CampaignChecks.NewCompany(); broke.AcceptMission(broke.Missions.Available[0].Id);
        broke = Campaign.Restore(broke.Snapshot() with { Date = broke.NextQuarter.AddDays(-1) }); broke.AdvanceOneDay();
        Throws(() => broke.SettleMission(new(MissionOutcome.Success, [new(mech.Id, mech.Locations.ToArray(), mech.Equipment.ToArray(), false, 0)], 0)), check,
            "a mission cannot settle while the quarterly payment is pending");
    }

    private static void Throws(Action action, Action<bool, string> check, string message)
    {
        var thrown = false;
        try { action(); } catch (InvalidOperationException) { thrown = true; }
        check(thrown, message);
    }

    private static string Json(Campaign campaign) => JsonSerializer.Serialize(campaign.Snapshot());

    private static void Reject(Action action, Action<bool, string> check, string message)
    {
        var rejected = false;
        try { action(); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException) { rejected = true; }
        check(rejected, message);
    }
}
