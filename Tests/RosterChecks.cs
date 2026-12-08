namespace Mech.Tests;

internal static partial class RosterChecks
{
    public static void Run(Action<bool, string> check)
    {
        void Reject(Action action, string name)
        {
            var rejected = false;
            try { action(); } catch (Exception error) when (error is ArgumentException or InvalidOperationException) { rejected = true; }
            check(rejected, name);
        }
        check(DraftCatalog.AllMechs.Length == 49 && DraftCatalog.Mech("atlas") is { Variant: "AS7-D", Tonnage: 100 }, "all 49 chassis are catalogued");
        check(DraftCatalog.Mech("atlas").Weapons.Count(weapon => weapon.Rear && weapon.Location == MechLocation.CenterTorso) == 2, "Atlas retains both stock rear-facing lasers");
        CheckGeneration(check, Reject);
        CheckSkillGrowth(check, Reject);
        var seeded = InitialDraft.CreateRandom(new Random(3025));
        var replay = InitialDraft.CreateRandom(new Random(3025));
        check(seeded.ForceName == replay.ForceName && Enumerable.Range(0, 8).All(pool => seeded.Choice(pool) == replay.Choice(pool))
            && Enumerable.Range(0, 4).All(p => Enumerable.Range(0, 3).All(c => seeded.MechCandidate(p,c).Id == replay.MechCandidate(p,c).Id && seeded.WarriorCandidate(p+4,c).Id == replay.WarriorCandidate(p+4,c).Id)),
            "random draft can be reproduced with a seeded source");
        var seenMechs = new HashSet<string>(); var seenWarriors = new HashSet<string>();
        var generatedNames = new HashSet<string>();
        var generatedChoices = Enumerable.Range(0, 8).Select(_ => new HashSet<int>()).ToArray();
        for (var seed = 0; seed < 48; seed++)
        {
            var generated = InitialDraft.CreateRandom(new Random(seed));
            check(generated.Complete && generated.SelectedCount == 8 && InitialDraft.ValidName(generated.ForceName),
                "random draft has eight selections and a valid company name");
            var generatedRoster = generated.Establish();
            check(generatedRoster.Mechs.Select(item => item.Spec.Id).SequenceEqual(Enumerable.Range(0, 4)
                    .Select(pool => generated.MechCandidate(pool, generated.Choice(pool)).Id))
                && generatedRoster.Warriors.Select(item => item.Spec.Id).SequenceEqual(Enumerable.Range(4, 4)
                    .Select(pool => generated.WarriorCandidate(pool, generated.Choice(pool)).Id))
                && generatedRoster.ForceName == generated.ForceName
                && generatedRoster.Mechs.Zip(generatedRoster.Warriors).All(pair => pair.First.WarriorId == pair.Second.Id),
                "random draft establishes its selected candidates with pilots assigned by column");
            var candidates = Enumerable.Range(0,4).SelectMany(p => Enumerable.Range(0,3).Select(c => generated.MechCandidate(p,c))).ToArray();
            var pilots = Enumerable.Range(4,4).SelectMany(p => Enumerable.Range(0,3).Select(c => generated.WarriorCandidate(p,c))).ToArray();
            check(candidates.Select(m => m.Id).Distinct().Count() == 12 && pilots.Select(w => w.Id).Distinct().Count() == 12
                && pilots.Select(w => w.Portrait).Distinct().Count() == 12 && pilots.Select(w => w.Callsign).Distinct().Count() == 12
                && Enumerable.Range(0,4).All(p => Enumerable.Range(0,3).All(c => { var t = generated.MechCandidate(p,c).Tonnage; return p == (t <= 35 ? 0 : t <= 55 ? 1 : t <= 75 ? 2 : 3); }))
                && pilots.Take(9).All(w => InPool(w, WarriorExperience.Corporal)) && pilots.Skip(9).All(w => InPool(w, WarriorExperience.Sergeant)),
                "draft candidates are distinct and generated for their intended pools");
            foreach (var candidate in candidates) seenMechs.Add(candidate.Id);
            foreach (var pilot in pilots) seenWarriors.Add(pilot.Id);
            generatedNames.Add(generated.ForceName);
            for (var pool = 0; pool < 8; pool++) generatedChoices[pool].Add(generated.Choice(pool));
        }
        check(generatedNames.Count > 1 && generatedChoices.All(choices => choices.SetEquals([0, 1, 2])),
            "seeded samples vary company names and reach every candidate in every pool");
        check(DraftCatalog.AllMechs.All(mech => Scenarios.MechPools(StartingScenario.Established).Contains(mech.WeightClass)) && seenWarriors.Count == 48 * 12,
            "all catalogued mechs can appear in the established draft, and every draft generates MechWarriors of its own");
        CheckStartingOut(check);
        CheckLances(check, Reject);
        CheckVoices(check, Reject);
        var fresh = new Campaign();
        check(fresh.RequiresDraft && !fresh.CanAdvance && !fresh.AdvanceOneDay().Advanced, "undrafted campaign cannot advance");
        Reject(() => fresh.EstablishCompany(new InitialDraft()), "incomplete draft cannot establish a force");
        var draft = new InitialDraft { ForceName = "  Iron Lanterns  " };
        for (var p = 0; p < 8; p++) draft.Select(p, 0);
        draft.Select(0, 2); fresh.EstablishCompany(draft);
        var roster = fresh.Roster!;
        check(roster.ForceName == "Iron Lanterns" && roster.Mechs[0].Spec.Id == "panther", "draft commits revised choices and company identity");
        check(roster.ReadyWarriors == 4 && roster.Mechs.Zip(roster.Warriors).All(pair => pair.First.Operational && pair.First.WarriorId == pair.Second.Id),
            "draft starts with intact mechs and healthy pilots assigned by column");
        Reject(() => fresh.EstablishCompany(draft), "completed draft cannot reopen");
        var a = roster.Mechs[0]; var b = roster.Mechs[1]; var first = roster.Warriors[0]; var second = roster.Warriors[1];
        roster.Assign(a.Id, first.Id); roster.Assign(b.Id, second.Id);
        check(roster.ReadyWarriors == 4, "assigned healthy warriors remain counted as ready");
        Reject(() => roster.Assign(b.Id, first.Id), "occupied assignments require confirmation");
        check(a.WarriorId == first.Id && b.WarriorId == second.Id, "failed swap is atomic");
        roster.Assign(b.Id, first.Id, true);
        check(a.WarriorId == second.Id && b.WarriorId == first.Id, "swap exchanges both pilots");
        roster.Assign(a.Id, null); roster.Assign(a.Id, first.Id, true);
        check(a.WarriorId == first.Id && b.WarriorId is null, "transfer to empty mech clears former assignment");
        roster.SetHealth(first.Id, WarriorHealth.Injured, fresh.Date.AddDays(2), fresh.Date);
        check(a.WarriorId == first.Id && roster.ReadyWarriors == 3, "injury retains assignment and reduces ready count");
        first.Deployments = 3; first.Kills = 5;
        var restored = Campaign.Restore(fresh.Snapshot());
        check(restored.Roster!.Warriors[0].Deployments == 3 && restored.Roster.Warriors[0].Kills == 5, "save restores deployments and kills");
        var careerless = fresh.Snapshot(); careerless = careerless with { Roster = careerless.Roster! with { Warriors = careerless.Roster.Warriors.Select(w => new WarriorSnapshot(w.Spec, w.Health, w.RecoveryDate)).ToArray() } };
        check(Campaign.Restore(careerless).Roster!.Warriors.All(w => w.Deployments == 0 && w.Kills == 0), "saves without a career record load with none");
        check(restored.Roster!.Mechs[1].WarriorId is null, "loading an established company preserves deliberately empty assignments");
        check(restored.Roster!.Warriors.Zip(fresh.Roster!.Warriors).All(pair => pair.First.Spec == pair.Second.Spec),
            "saves keep each MechWarrior's portrait, name, callsign and skills");
        var badSkill = fresh.Snapshot(); badSkill = badSkill with { Roster = badSkill.Roster! with { Warriors = [.. badSkill.Roster.Warriors.Select((w, i) => i == 0 ? w with { Spec = w.Spec with { Grit = 1 } } : w)] } };
        Reject(() => Campaign.Restore(badSkill), "a saved MechWarrior's skills must be 2 to 7");
        var twin = fresh.Snapshot(); twin = twin with { Roster = twin.Roster! with { Warriors = [.. twin.Roster.Warriors.Select((w, i) => i == 1 ? w with { Spec = twin.Roster.Warriors[0].Spec } : w)] } };
        Reject(() => Campaign.Restore(twin), "two saved MechWarriors cannot share an id");
        check(restored.Roster!.Mechs[0].WarriorId == first.Id && restored.Roster.Warriors[0].Health == WarriorHealth.Injured, "save restores injury, recovery and assignments");
        restored.AdvanceOneDay(); restored.AdvanceOneDay();
        check(restored.Roster.ReadyWarriors == 4 && restored.Roster.Warriors[0].RecoveryDate is null, "injury recovers on the recorded campaign date");
        roster.SetHealth(first.Id, WarriorHealth.Dead, null, fresh.Date);
        check(a.WarriorId is null && roster.Warriors.Count == 4 && roster.ReadyWarriors == 3, "death clears assignment and preserves memorial");
        Reject(() => roster.Assign(a.Id, first.Id), "dead warriors cannot be assigned");
        Reject(() => roster.SetHealth(first.Id, WarriorHealth.Healthy, null, fresh.Date), "dead warriors cannot recover");
        var snapshot = fresh.Snapshot(); var savedRoster = snapshot.Roster!;
        Reject(() => Campaign.Restore(snapshot with { Roster = savedRoster with { Mechs = [savedRoster.Mechs[0], savedRoster.Mechs[0]] } }), "duplicate mech IDs rejected");
        Reject(() => Campaign.Restore(snapshot with { Roster = savedRoster with { Warriors = [savedRoster.Warriors[0], savedRoster.Warriors[0]] } }), "duplicate warrior IDs rejected");
        var corruptMech = savedRoster.Mechs[0] with { Locations = savedRoster.Mechs[0].Locations.Select(item => item with { Armor = 999 }).ToArray() };
        Reject(() => Campaign.Restore(snapshot with { Roster = savedRoster with { Mechs = [corruptMech] } }), "impossible location armor rejected");
        corruptMech = savedRoster.Mechs[0] with { Equipment = savedRoster.Mechs[0].Equipment.Select(item => item with { Id = "unknown" }).ToArray() };
        Reject(() => Campaign.Restore(snapshot with { Roster = savedRoster with { Mechs = [corruptMech] } }), "unknown equipment state rejected");
        corruptMech = savedRoster.Mechs[0] with { WarriorId = first.Id };
        Reject(() => Campaign.Restore(snapshot with { Roster = savedRoster with { Mechs = [corruptMech] } }), "dead pilot assignment rejected on load");
        Reject(() => Campaign.Restore(snapshot with { Roster = null }), "current save must contain an established roster");
        var legacy = Campaign.Restore(snapshot with { Version = 1, Roster = null, Missions = null, Cash = 1_234_567, Date = new DateOnly(3025, 2, 10) });
        check(legacy.RequiresDraft && legacy.Cash == 1_234_567 && legacy.Date == new DateOnly(3025, 2, 10), "legacy save preserves money and date before drafting");
        legacy.EstablishCompany(draft);
        check(legacy.Cash == 1_234_567 && legacy.Roster!.ForceName == "Iron Lanterns", "legacy draft preserves finances");
        var pendingLegacy = Campaign.Restore(snapshot with
        {
            Version = 1, Roster = null, Missions = null, Date = new DateOnly(3025, 4, 1), NextQuarter = new DateOnly(3025, 7, 1), PaymentDue = Campaign.QuarterlyCharge
        });
        check(pendingLegacy.PaymentPending && !pendingLegacy.CanPay && !pendingLegacy.CanDefer, "legacy payment operations wait for draft completion");
        pendingLegacy.EstablishCompany(draft);
        check(pendingLegacy.PaymentPending && pendingLegacy.CanPay && pendingLegacy.PaymentDue == Campaign.QuarterlyCharge, "draft retains a legacy quarterly obligation");
        // Damage lives in owned state and must neither corrupt the catalog nor lose classic rear armor.
        var damaged = savedRoster.Mechs[0] with { Locations = savedRoster.Mechs[0].Locations.Select(item => item.Location == MechLocation.LeftLeg ? item with { Structure = 0 } : item).ToArray() };
        var damagedRoster = ForceRoster.Restore(savedRoster with { Mechs = [damaged] }, fresh.Date);
        check(!damagedRoster.Mechs[0].Operational && DraftCatalog.Mech(damaged.DefinitionId).Locations.Single(item => item.Location == MechLocation.LeftLeg).Structure > 0, "destroyed mobility blocks readiness without changing stock values");
        var storePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mech-draft-{Guid.NewGuid():N}.json");
        try
        {
            var store = new CampaignStore(storePath);
            Reject(() => store.Save(new Campaign()), "partial draft cannot be saved");
            check(!store.Exists, "rejected partial draft leaves no file");
            store.Save(fresh); var loaded = store.Load();
            check(loaded.Roster!.ForceName == roster.ForceName && loaded.Roster.Warriors[0].Health == WarriorHealth.Dead, "disk round trip retains roster and memorials");
        }
        finally { if (System.IO.File.Exists(storePath)) System.IO.File.Delete(storePath); }
    }

    /// <summary>The Just Starting Out draft: two light mechs over a Corporal and a Private First Class MechWarrior, on 500,000 C-bills.</summary>
    /// <summary>A draft candidate's points are capped at the top of its pool's bracket and start at its bottom, so it is the pool's
    /// rank or, when buying stopped short, lower.</summary>
    private static bool InPool(WarriorSpec warrior, WarriorExperience pool) =>
        warrior.SkillPoints <= WarriorSkills.Bracket(pool).Max && warrior.Rank <= pool && PilotGenerator.Valid(warrior);

    private static void CheckGeneration(Action<bool, string> check, Action<Action, string> reject)
    {
        check(new[] { 7, 6, 5, 4, 3, 2 }.Select(WarriorSkills.Spent).SequenceEqual([0, 1, 3, 6, 10, 15])
            && new[] { 7, 6, 5, 4, 3 }.Select(WarriorSkills.RaiseCost).SequenceEqual([1, 2, 3, 4, 5]), "each skill level costs one more point than the last");
        reject(() => WarriorSkills.RaiseCost(2), "a Legendary skill cannot be raised");
        reject(() => WarriorSkills.RaiseCost(8), "ratings worse than Untrained cannot be raised");
        check(WarriorSkills.Descriptor(7) == "Untrained" && WarriorSkills.Descriptor(9) == "Untrained" && WarriorSkills.Descriptor(6) == "Green", "skills read as words");
        check(new[] { 0, 3, 4, 7, 8, 17, 18, 31, 32, 49, 50, 60 }.Select(WarriorSkills.RankFor).SequenceEqual([WarriorExperience.Private, WarriorExperience.Private,
            WarriorExperience.PrivateFirstClass, WarriorExperience.PrivateFirstClass, WarriorExperience.Corporal, WarriorExperience.Corporal,
            WarriorExperience.Sergeant, WarriorExperience.Sergeant, WarriorExperience.Lieutenant, WarriorExperience.Lieutenant,
            WarriorExperience.Captain, WarriorExperience.Captain]), "rank follows the skill points spent");
        check(Enum.GetValues<WarriorExperience>().Select(WarriorSkills.RankName).SequenceEqual(["Private", "Private First Class", "Corporal", "Sergeant",
            "Lieutenant", "Captain"]), "pilot ranks have names of their own, apart from the skill words");
        check(Enum.GetValues<WarriorExperience>().All(rank => WarriorSkills.RankFor(WarriorSkills.Bracket(rank).Min) == rank && WarriorSkills.RankFor(WarriorSkills.Bracket(rank).Max) == rank),
            "each rank's bracket matches its rank");
        check(PilotTuning.Salary(1) == 2_000 && PilotTuning.Salary(2) == 4_400 && PilotTuning.Salary(4) == 10_400 && PilotTuning.Salary(12) == 50_400
            && PilotTuning.Salary(24) == 158_400 && PilotTuning.Salary(0) == 0, "each skill point adds 400 C-bills a quarter more than the last");
        check(TestPilots.Warrior("mara-vale").Salary == PilotTuning.Salary(24) && TestPilots.Warrior("mara-vale").Rank == WarriorExperience.Sergeant,
            "a MechWarrior's salary and rank come from their skills");

        var data = PilotData.Instance;
        check(data.Portraits.Length == 120 && new[] { data.MaleNames, data.FemaleNames, data.Surnames, data.Callsigns }.All(list => list.Length == 1000),
            "pilot data has 120 portraits and 1,000 male names, female names, surnames and callsigns");
        check(data.Portraits.Count(item => item.Gender == PortraitGender.Either) == 3 && data.Portraits.All(item => item.Gender != PortraitGender.Either || item.Id is "wren-hollis" or "remy-stroud" or "rowan-ashby"),
            "three androgynous portraits suit names of either gender");

        // Points: start at 3, 0.83 for each extra point, capped at 40.
        var random = new Random(3025);
        var rolls = Enumerable.Range(0, 2_000).Select(_ => PilotGenerator.RollPoints(random, PilotTuning.StartingPoints, PilotTuning.PointCap)).ToArray();
        check(rolls.Min() == 3 && rolls.Max() <= 40 && Math.Abs(rolls.Average() - (3 + .83 / .17)) < .3, $"skill points start at 3 and average about 7.9 (mean {rolls.Average():0.00})");
        check(PilotGenerator.RollPoints(new AlwaysRandom(0), 3, 40) == 40 && PilotGenerator.RollPoints(new AlwaysRandom(.99), 3, 40) == 3, "rolling stops at the first failure or at 40 points");
        check(PilotGenerator.BuySkills(new AlwaysRandom(0), 4).SequenceEqual([5, 7, 7, 7]) && PilotGenerator.BuySkills(new AlwaysRandom(0), 6).SequenceEqual([4, 7, 7, 7]), "buying stops when the picked skill costs more than the points left");
        check(PilotGenerator.BuySkills(random, 60).All(rating => rating == 2) && PilotGenerator.BuySkills(random, 200).All(rating => rating == 2),
            "a skill at 2 is no longer picked, and buying stops when every skill is Legendary");
        check(PilotGenerator.BuySkills(random, 0).All(rating => rating == 7), "a MechWarrior with no points is Untrained at everything");

        // Generated hires: about 64% Privates and Privates First Class, 31% Corporals, 5% Sergeants and a few Lieutenants.
        var inUse = new PilotsInUse();
        var hires = Enumerable.Range(0, 1050).Select(_ => PilotGenerator.Generate(random, inUse)).ToArray();
        var ranks = rolls.Select(points => WarriorSkills.RankFor(PilotGenerator.BuySkills(random, points).Sum(WarriorSkills.Spent))).ToArray();
        double Share(WarriorExperience rank) => ranks.Count(item => item == rank) / (double)ranks.Length;
        var junior = Share(WarriorExperience.Private) + Share(WarriorExperience.PrivateFirstClass);
        check(Math.Abs(junior - .64) < .03 && Math.Abs(Share(WarriorExperience.Corporal) - .31) < .03
            && Math.Abs(Share(WarriorExperience.Sergeant) - .05) < .015 && Share(WarriorExperience.Lieutenant) < .015,
            $"generated ranks are about 64% Private or Private First Class, 31% Corporal and 5% Sergeant ({junior:P1}, {Share(WarriorExperience.Corporal):P1}, {Share(WarriorExperience.Sergeant):P1})");
        check(Math.Abs(Share(WarriorExperience.Private) - .22) < .03, $"about a fifth of generated MechWarriors are Privates ({Share(WarriorExperience.Private):P1})");
        check(hires.All(item => PilotGenerator.Valid(item) && item.SkillPoints <= PilotTuning.PointCap) && hires.Select(item => item.Id).Distinct().Count() == hires.Length,
            "generated MechWarriors are valid, with ids of their own");
        check(hires.Any(item => new[] { item.Gunnery, item.Piloting, item.Sensors, item.Grit }.Contains(WarriorSkills.Untrained) && item.Rank == WarriorExperience.Corporal),
            "any rank can have an Untrained skill");
        var skilled = hires.Where(item => item.SkillPoints >= 18).ToArray();
        check(skilled.Count(item => new[] { item.Gunnery, item.Piloting, item.Sensors, item.Grit }.All(rating => rating <= 5)) > skilled.Length / 2,
            "each raise makes a skill less likely to be picked again, so skilled MechWarriors are rounded");
        check(hires.Take(120).Select(item => item.Portrait).Distinct().Count() == 120 && hires.Select(item => item.Portrait).Distinct().Count() == 120,
            "portraits are not repeated while unused ones are left; after that they may be");
        check(hires.Take(1000).Select(item => item.Callsign).Distinct().Count() == 1000 && hires.Take(1000).Select(item => item.Name).Distinct().Count() == 1000,
            "names and callsigns in use are avoided");
        var maleNames = data.MaleNames.ToHashSet(); var femaleNames = data.FemaleNames.ToHashSet();
        var gender = data.Portraits.ToDictionary(item => item.Id, item => item.Gender);
        check(hires.All(item => (item.Gender == WarriorGender.Man ? maleNames : femaleNames).Contains(item.Name.Split(' ')[0])
                && gender[item.Portrait] switch
                {
                    PortraitGender.Man => item.Gender == WarriorGender.Man,
                    PortraitGender.Woman => item.Gender == WarriorGender.Woman,
                    _ => true,
                }), "a MechWarrior's gender matches their portrait, and their first name matches their gender");
        check(hires.Where(item => gender[item.Portrait] == PortraitGender.Either).Select(item => item.Gender).Distinct().Count() == 2,
            "a portrait that could be anyone's goes to men and women");
        check(hires.All(item => PilotVoices.Find(item.Voice)?.Gender == item.Gender) && PilotVoices.All.All(voice => hires.Any(item => item.Voice == voice.Id)),
            "each MechWarrior is given a random voice of their gender, and every voice is used");
        var taken = new PilotsInUse(TestPilots.Warriors.Take(119));
        var last = PilotGenerator.Generate(random, taken);
        check(last.Portrait == TestPilots.Warriors[119].Portrait, "a MechWarrior takes the one portrait not in use");

        // Draft pools: from the bottom of the bracket, capped at its top; buying may stop short.
        foreach (var rank in new[] { WarriorExperience.PrivateFirstClass, WarriorExperience.Corporal, WarriorExperience.Sergeant })
        {
            var pool = Enumerable.Range(0, 500).Select(_ => PilotGenerator.Generate(random, new PilotsInUse(), rank)).ToArray();
            var exact = pool.Count(item => item.Rank == rank) / (double)pool.Length;
            check(pool.All(item => InPool(item, rank)) && exact > .8 && pool.All(item => item.Rank >= rank - 1),
                $"{rank} candidates are generated within the {rank} bracket, and some come out one rank lower ({exact:P0} {rank})");
        }
    }

    /// <summary>A random source whose every roll is the same number.</summary>
    private sealed class AlwaysRandom(double value) : Random
    {
        public override double NextDouble() => value;
        protected override double Sample() => value;
        public override int Next(int maxValue) => (int)(value * maxValue);
    }

    private static void CheckStartingOut(Action<bool, string> check)
    {
        for (var seed = 0; seed < 64; seed++)
        {
            var draft = InitialDraft.CreateRandom(new Random(seed), StartingScenario.StartingOut);
            var mechs = Enumerable.Range(0, 2).SelectMany(p => Enumerable.Range(0, 3).Select(c => draft.MechCandidate(p, c))).ToArray();
            check(draft.Complete && draft.Columns == 2 && draft.SelectedCount == 4 && draft.ActivePools.SequenceEqual([0, 1, 4, 5])
                && mechs.All(m => m.WeightClass == MechWeightClass.Light) && mechs.Select(m => m.Id).Distinct().Count() == 6
                && Enumerable.Range(0, 3).All(c => InPool(draft.WarriorCandidate(4, c), WarriorExperience.Corporal) && InPool(draft.WarriorCandidate(5, c), WarriorExperience.PrivateFirstClass)),
                "a starting-out draft offers six different light mechs, three Corporals and three Privates First Class");
            var roster = draft.Establish();
            check(roster.Mechs.Count == 2 && roster.Warriors.Count == 2 && roster.Mechs.All(m => m.Lance == 0)
                && roster.Mechs.Zip(roster.Warriors).All(pair => pair.First.WarriorId == pair.Second.Id)
                && roster.Warriors[1].Spec.Rank <= WarriorExperience.PrivateFirstClass, "a starting-out company has two piloted light mechs in one lance");
            var offered = InitialDraft.FromOffer(draft.Offer());
            check(offered.Scenario == StartingScenario.StartingOut && offered.ActivePools.All(pool => offered.Choice(pool) == draft.Choice(pool))
                && offered.MechCandidate(1, 2).Id == draft.MechCandidate(1, 2).Id && offered.WarriorCandidate(5, 2) == draft.WarriorCandidate(5, 2),
                "a starting-out draft, with its generated MechWarriors, survives being sent to another player");
        }
        var fixedDraft = new InitialDraft(StartingScenario.StartingOut) { ForceName = "Fresh Start" };
        var rejected = false;
        try { fixedDraft.Select(2, 0); } catch (ArgumentOutOfRangeException) { rejected = true; }
        check(rejected, "a starting-out draft has no Heavy pool");
        foreach (var pool in fixedDraft.ActivePools) fixedDraft.Select(pool, 0);
        var campaign = new Campaign(); campaign.EstablishCompany(fixedDraft);
        check(campaign.Cash == 500_000 && campaign.Roster!.Mechs.Count == 2, "starting out begins with 500,000 C-bills");
        var bad = fixedDraft.Offer() with { Mechs = [.. fixedDraft.Offer().Mechs.Take(5), "atlas"] };
        rejected = false;
        try { InitialDraft.FromOffer(bad); } catch (ArgumentException) { rejected = true; }
        check(rejected, "a starting-out offer with an assault mech is refused");
        var company = InitialDraft.CreateCompany(3, new Random(5), StartingScenario.StartingOut);
        var formed = InitialDraft.EstablishCompany(company);
        check(formed.LanceCount == 3 && formed.Mechs.Select(m => m.Lance).SequenceEqual(new int?[] { 0, 0, 1, 1, 2, 2 })
            && formed.Warriors.Select(w => w.Id).Distinct().Count() == 6, "a three-player starting-out company has two mechs in each player's lance");
    }

    private static void CheckLances(Action<bool, string> check, Action<Action, string> reject)
    {
        var roster = ForceRoster.Create("Lance checks", Enumerable.Repeat(DraftCatalog.Mech("jenner"), 6), TestPilots.Warriors.Take(6));
        check(roster.LanceCount == 1 && roster.LanceMechs(0).Count() == 4 && roster.Reserves.Select(mech => mech.Id).SequenceEqual(["mech-5", "mech-6"]),
            "a new company fills its lance with its first four mechs; the rest start in the reserves");
        reject(() => roster.SetLance("mech-5", 0), "a full lance takes no fifth mech");
        reject(() => roster.SetLance("mech-1", 1), "a mech cannot join a lance the company does not have");
        roster.SetLance("mech-1", null); roster.SetLance("mech-5", 0);
        check(roster.Mechs[0].Lance is null && roster.Mechs[4].Lance == 0, "mechs move between the lance and the reserves");
        var save = roster.Snapshot();
        check(save.Lances == 1 && ForceRoster.Restore(save, Campaign.StartDate).Mechs.Select(mech => mech.Lance).SequenceEqual(roster.Mechs.Select(mech => mech.Lance)),
            "lance membership survives a save round trip");
        var legacy = ForceRoster.Restore(save with { Lances = null, Mechs = save.Mechs.Select(mech => mech with { Lance = null }).ToArray() }, Campaign.StartDate);
        check(legacy.LanceCount == 1 && legacy.LanceMechs(0).Select(mech => mech.Id).SequenceEqual(["mech-1", "mech-2", "mech-3", "mech-4"]) && legacy.Reserves.Count() == 2,
            "saves from before lances form one lance from their first four mechs");
        reject(() => ForceRoster.Restore(save with { Mechs = save.Mechs.Select(mech => mech with { Lance = 0 }).ToArray() }, Campaign.StartDate),
            "a saved lance of more than four mechs is rejected");
        reject(() => ForceRoster.Restore(save with { Mechs = save.Mechs.Select((mech, i) => i == 0 ? mech with { Lance = 1 } : mech).ToArray() }, Campaign.StartDate),
            "a saved mech in a lance the company does not have is rejected");
        reject(() => ForceRoster.Restore(save with { Lances = ForceRoster.MaxLances + 1 }, Campaign.StartDate), "a company has at most eight lances");
        var three = ForceRoster.Create("Company", Enumerable.Repeat(DraftCatalog.Mech("jenner"), 12), TestPilots.Warriors.Take(12), lances: 3);
        check(three.LanceCount == 3 && Enumerable.Range(0, 3).All(lance => three.LanceMechs(lance).Count() == 4) && !three.Reserves.Any()
            && three.Controls(1, three.Mechs[4]) && !three.Controls(1, three.Mechs[0]), "each player controls their own lance and no other");
    }

    private static void CheckVoices(Action<bool, string> check, Action<Action, string> reject)
    {
        check(PilotVoices.All.Length == 18 && PilotVoices.For(WarriorGender.Woman).Length == 10 && PilotVoices.For(WarriorGender.Man).Length == 8
            && PilotVoices.All.Select(voice => voice.Id).Distinct().Count() == 18 && PilotVoices.All.All(voice => voice.Id[..3] is "af_" or "am_"),
            "MechWarriors speak in the ten American women's and eight American men's voices");
        check(PilotVoices.Find("af_kore") is { Name: "Kore", Gender: WarriorGender.Woman } && PilotVoices.Find("am_michael") is { Name: "Michael", Gender: WarriorGender.Man }
            && new PilotVoice("bf_isabella").Name == "Isabella" && PilotVoices.Find("bf_isabella") is null,
            "a voice's name drops its prefix and is capitalised, and its gender comes from the prefix");
        check(PilotVoices.Find("af_kore")!.Clip(PilotVoices.ReportingForDuty) == "res://Assets/Audio/voice/reporting-for-duty/af_kore_calm.ogg"
            && PilotVoices.Find("am_onyx")!.Clip("heavy-mech-spotted", PilotVoices.Stressed) == "res://Assets/Audio/voice/heavy-mech-spotted/am_onyx_stressed.ogg",
            "a voice's clips are found by line and stress level");
        var mara = TestPilots.Warrior("mara-vale");
        check(PilotGenerator.Valid(mara) && !PilotGenerator.Valid(mara with { Voice = "bf_isabella" }) && !PilotGenerator.Valid(mara with { Voice = null! })
            && !PilotGenerator.Valid(mara with { Gender = (WarriorGender)7 }) && !PilotGenerator.Valid(mara with { Voice = "am_onyx" }),
            "a MechWarrior needs a gender and a known voice that suits it");

        var roster = ForceRoster.Create("Voices", Enumerable.Repeat(DraftCatalog.Mech("jenner"), 2), TestPilots.Warriors.Take(2));
        var warrior = roster.Warriors[0];
        roster.SetVoice(warrior.Id, "af_kore");
        check(warrior.Spec.Voice == "af_kore", "a MechWarrior can be given another voice");
        reject(() => roster.SetVoice(warrior.Id, "am_onyx"), "a MechWarrior can only be given a voice that suits their gender");
        var save = roster.Snapshot();
        check(ForceRoster.Restore(save, Campaign.StartDate).Warriors[0].Spec is { Voice: "af_kore", Gender: WarriorGender.Woman }, "gender and voice are saved");
        reject(() => ForceRoster.Restore(save with { Warriors = [.. save.Warriors.Select(item => item with { Spec = item.Spec with { Voice = "nobody" } })] }, Campaign.StartDate),
            "a saved MechWarrior with an unknown voice is rejected");
        reject(() => roster.SetVoice(warrior.Id, "bf_isabella"), "only voices with rendered clips can be chosen");
        reject(() => roster.SetVoice("nobody", "af_kore"), "only the company's MechWarriors can be given a voice");
        roster.SetHealth(warrior.Id, WarriorHealth.Dead, null, Campaign.StartDate);
        reject(() => roster.SetVoice(warrior.Id, "af_kore"), "a deceased MechWarrior's voice cannot be changed");
    }
}
