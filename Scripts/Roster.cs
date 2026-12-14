using System.Collections.ObjectModel;
using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Mech;

public static class WarriorSkills
{
    /// <summary>Skills run from Untrained (7), where every MechWarrior starts, to Legendary (Expert, 2). Novice (Green, 6) is the
    /// rating detection and similar combat rules count from.</summary>
    public const int Expert = 2, Novice = 6, Untrained = 7;
    /// <summary>What raising a skill one level from this rating costs: 1 to Green, 2 to Regular and so on up to 5 to Legendary.</summary>
    public static int RaiseCost(int rating) => rating is > Expert and <= Untrained ? Untrained - rating + 1
        : throw new ArgumentOutOfRangeException(nameof(rating), "Only skills rated 3 to 7 can be raised.");
    /// <summary>The points spent to reach a rating: Untrained 0, Green 1, Regular 3, Veteran 6, Elite 10, Legendary 15. Ratings
    /// outside 2–7 (test-only units) count as the nearest.</summary>
    public static int Spent(int rating) { var levels = Untrained - Math.Clamp(rating, Expert, Untrained); return levels * (levels + 1) / 2; }
    /// <summary>The skill points spent on all four skills that make each rank: about the points of four skills at a level, with the
    /// lowest bracket split at 3 points.</summary>
    public static (int Min, int Max) Bracket(WarriorExperience rank) => rank switch
    {
        WarriorExperience.Private => (0, 3), WarriorExperience.PrivateFirstClass => (4, 7), WarriorExperience.Corporal => (8, 17),
        WarriorExperience.Sergeant => (18, 31), WarriorExperience.Lieutenant => (32, 49), WarriorExperience.Captain => (50, 4 * Spent(Expert)),
        _ => throw new ArgumentOutOfRangeException(nameof(rank)),
    };
    public static WarriorExperience RankFor(int points) => points switch
    {
        <= 3 => WarriorExperience.Private, <= 7 => WarriorExperience.PrivateFirstClass, <= 17 => WarriorExperience.Corporal,
        <= 31 => WarriorExperience.Sergeant, <= 49 => WarriorExperience.Lieutenant, _ => WarriorExperience.Captain,
    };
    /// <summary>A rank as shown: "Private First Class" rather than its enum name.</summary>
    public static string RankName(WarriorExperience rank) => rank == WarriorExperience.PrivateFirstClass ? "Private First Class" : rank.ToString();
    /// <summary>The word shown for a skill rating: 7 Untrained, 6 Green through 2 Legendary. Ratings outside 2–7 (test-only units) take the nearest word.</summary>
    public static string Descriptor(int rating) => Math.Clamp(rating, Expert, Untrained) switch
    {
        7 => "Untrained", 6 => "Green", 5 => "Regular", 4 => "Veteran", 3 => "Elite", _ => "Legendary",
    };
}

public static class DraftCatalog
{
    private static readonly GameCatalog Catalog = LoadMechs();
    internal static CatalogMetadata Metadata => Catalog.Metadata;
    public static readonly ImmutableArray<MechSpec> AllMechs = Catalog.Mechs;
    // The initial draft is an explicit, stable subset of the complete catalog.
    public static readonly ImmutableArray<MechSpec> Mechs = new[]
    {
        "firestarter", "jenner", "panther", "griffin", "shadow-hawk", "wolverine",
        "catapult", "crusader", "thunderbolt", "awesome", "victor", "zeus"
    }.Select(id => AllMechs.Single(mech => mech.Id == id)).ToImmutableArray();
    public static readonly ImmutableArray<string> PoolNames = ["Light", "Medium", "Heavy", "Assault",
        "MechWarriors · I", "MechWarriors · II", "MechWarriors · III", "MechWarriors · Sergeants"];

    private static GameCatalog LoadMechs()
    {
        using var stream = typeof(DraftCatalog).Assembly.GetManifestResourceStream("Mech.Data.mech-catalog.json")
            ?? throw new InvalidOperationException("The stock BattleMech catalog is missing.");
        return CatalogLoader.Read(stream);
    }
    public static MechSpec Mech(string id) => AllMechs.SingleOrDefault(item => item.Id == id)
        ?? throw new ArgumentException("Unknown BattleMech variant.");
    public static string LocationName(MechLocation location) => location switch
    {
        MechLocation.CenterTorso => "Center torso", MechLocation.LeftTorso => "Left torso", MechLocation.RightTorso => "Right torso",
        MechLocation.LeftArm => "Left arm", MechLocation.RightArm => "Right arm", MechLocation.LeftLeg => "Left leg", MechLocation.RightLeg => "Right leg",
        MechLocation.Front => "Front", MechLocation.LeftSide => "Left side", MechLocation.RightSide => "Right side", MechLocation.Rear => "Rear",
        MechLocation.Turret => "Turret", _ => "Head"
    };
    public static string Abbreviation(MechLocation location) => location switch
    {
        MechLocation.CenterTorso => "CT", MechLocation.LeftTorso => "LT", MechLocation.RightTorso => "RT",
        MechLocation.LeftArm => "LA", MechLocation.RightArm => "RA", MechLocation.LeftLeg => "LL", MechLocation.RightLeg => "RL",
        MechLocation.Front => "FR", MechLocation.LeftSide => "LS", MechLocation.RightSide => "RS", MechLocation.Rear => "RR",
        MechLocation.Turret => "TU", _ => "HD"
    };
}

/// <summary>How a new company begins: the full established draft, or two light mechs and two junior MechWarriors on little money.</summary>
public enum StartingScenario { Established, StartingOut }

public static class Scenarios
{
    public static readonly StartingScenario[] All = [StartingScenario.StartingOut, StartingScenario.Established];
    public static string Name(StartingScenario scenario) => scenario == StartingScenario.StartingOut ? "Just starting out" : "Established";
    public static string Description(StartingScenario scenario) => scenario == StartingScenario.StartingOut
        ? "Two light BattleMechs, a Corporal and a Private First Class MechWarrior, and ₡ 500,000."
        : "One BattleMech of each weight class, three Corporal MechWarriors and a Sergeant, and ₡ 2,500,000.";
    public static long StartingCash(StartingScenario scenario) => scenario == StartingScenario.StartingOut ? 500_000 : Campaign.StartingCash;
    /// <summary>The weight class of each mech pool, in column order.</summary>
    public static MechWeightClass[] MechPools(StartingScenario scenario) => scenario == StartingScenario.StartingOut
        ? [MechWeightClass.Light, MechWeightClass.Light] : [MechWeightClass.Light, MechWeightClass.Medium, MechWeightClass.Heavy, MechWeightClass.Assault];
    /// <summary>The rank of each MechWarrior pool, in column order; the warrior in a column pilots that column's mech.</summary>
    public static WarriorExperience[] WarriorPools(StartingScenario scenario) => scenario == StartingScenario.StartingOut
        ? [WarriorExperience.Corporal, WarriorExperience.PrivateFirstClass]
        : [WarriorExperience.Corporal, WarriorExperience.Corporal, WarriorExperience.Corporal, WarriorExperience.Sergeant];
}

/// <summary>A draft as sent to the player who makes it: candidate ids pool by pool (active pools only), the current choices, whether
/// this draft names the company, and the scenario it drafts for.</summary>
public sealed record DraftOffer(string[] Mechs, WarriorSpec[] Warriors, int[] Choices, string ForceName, bool NamesCompany,
    StartingScenario Scenario = StartingScenario.Established);

/// <summary>A reversible selection; nothing reaches the campaign until every pool and its name are confirmed. Pools 0–3 hold mechs and
/// 4–7 MechWarriors; a scenario with fewer columns leaves the rest of each row unused.</summary>
public sealed class InitialDraft
{
    private const int Candidates = 3, Pools = 8, PlaceholderSeed = 3025;
    private static readonly string[] NamePrefixes = ["Iron", "Ashen", "Crimson", "Silver", "Steel", "Ember", "Storm", "Obsidian"];
    private static readonly string[] NameSuffixes = ["Jackals", "Lancers", "Falcons", "Wolves", "Sentinels", "Dragoons", "Marauders", "Wardens"];
    private readonly int[] _choices = Enumerable.Repeat(-1, Pools).ToArray();
    private readonly MechSpec?[,] _mechs = new MechSpec?[4, Candidates];
    private readonly WarriorSpec?[,] _warriors = new WarriorSpec?[4, Candidates];

    public InitialDraft(StartingScenario scenario = StartingScenario.Established) : this(scenario, true) { }
    private InitialDraft(StartingScenario scenario, bool placeholders)
    {
        Scenario = scenario;
        if (!placeholders) return;
        // Fixed placeholder candidates: mechs in catalog order, and MechWarriors generated from a fixed seed.
        var mechs = Scenarios.MechPools(scenario).Distinct().ToDictionary(weight => weight,
            weight => new Queue<MechSpec>(scenario == StartingScenario.Established ? DraftCatalog.Mechs.Where(m => m.WeightClass == weight) : DraftCatalog.AllMechs.Where(m => m.WeightClass == weight)));
        for (var p = 0; p < Columns; p++) for (var c = 0; c < Candidates; c++) _mechs[p, c] = mechs[MechClass(p)].Dequeue();
        GenerateWarriors(new Random(PlaceholderSeed), new PilotsInUse());
    }
    public StartingScenario Scenario { get; }
    /// <summary>Columns of the draft: one mech pool over one MechWarrior pool each.</summary>
    public int Columns => Scenarios.MechPools(Scenario).Length;
    public bool Active(int pool) => pool is >= 0 and < Pools && pool % 4 < Columns;
    public IEnumerable<int> ActivePools => Enumerable.Range(0, Pools).Where(Active);
    public MechWeightClass MechClass(int pool) => Scenarios.MechPools(Scenario)[pool];
    public WarriorExperience WarriorRank(int pool) => Scenarios.WarriorPools(Scenario)[pool - 4];
    public string PoolName(int pool) => Scenario == StartingScenario.Established ? DraftCatalog.PoolNames[pool]
        : pool < 4 ? $"{MechClass(pool)} · {(pool == 0 ? "I" : "II")}" : $"MechWarriors · {WarriorSkills.RankName(WarriorRank(pool))}";
    public MechSpec MechCandidate(int pool, int choice) => _mechs[pool, choice] ?? throw new ArgumentOutOfRangeException(nameof(pool), "That pool is not in this draft.");
    public WarriorSpec WarriorCandidate(int pool, int choice) => _warriors[pool - 4, choice] ?? throw new ArgumentOutOfRangeException(nameof(pool), "That pool is not in this draft.");
    private static T[] Shuffle<T>(IEnumerable<T> source, Random random)
    {
        var values = source.ToArray();
        for (var i = values.Length - 1; i > 0; i--) { var j = random.Next(i + 1); (values[i], values[j]) = (values[j], values[i]); }
        return values;
    }

    /// <summary>The most players a company can have. Generated MechWarriors never run out.</summary>
    public static int MaxPlayers(StartingScenario scenario = StartingScenario.Established) => ForceRoster.MaxLances;
    /// <summary>Why a company of this many players cannot be drafted, or null when it can.</summary>
    public static string? CompanyProblem(int players, StartingScenario scenario = StartingScenario.Established) =>
        players is < 1 or > ForceRoster.MaxLances ? "A company has one to eight players." : null;

    /// <summary>Generates every MechWarrior candidate, each within the bracket of its pool's rank, recording them in
    /// <paramref name="inUse"/>.</summary>
    private void GenerateWarriors(Random random, PilotsInUse inUse)
    {
        for (var p = 0; p < Columns; p++) for (var c = 0; c < Candidates; c++) _warriors[p, c] = PilotGenerator.Generate(random, inUse, WarriorRank(p + 4));
    }

    /// <summary>One draft per player slot. Mech candidates are drawn for each player separately; MechWarrior candidates are generated
    /// for the whole company together, so they share no portrait, name or callsign while any are left. Only the leader's draft names
    /// the company.</summary>
    public static IReadOnlyList<InitialDraft> CreateCompany(int players, Random? random = null, StartingScenario scenario = StartingScenario.Established)
    {
        if (CompanyProblem(players, scenario) is { } problem) throw new ArgumentOutOfRangeException(nameof(players), problem);
        random ??= Random.Shared;
        var inUse = new PilotsInUse();
        return Enumerable.Range(0, players).Select(slot =>
        {
            var draft = CreateRandom(random, scenario, inUse);
            if (slot > 0) { draft.NamesCompany = false; draft.ForceName = ""; }
            return draft;
        }).ToArray();
    }

    /// <summary>Whether this draft names the company: the leader's does; the other players' drafts only choose their lances.</summary>
    public bool NamesCompany { get; private set; } = true;
    public DraftOffer Offer() => new(Enumerable.Range(0, Columns).SelectMany(p => Enumerable.Range(0, Candidates).Select(c => MechCandidate(p, c).Id)).ToArray(),
        Enumerable.Range(0, Columns).SelectMany(p => Enumerable.Range(0, Candidates).Select(c => WarriorCandidate(p + 4, c))).ToArray(), [.. _choices], ForceName, NamesCompany, Scenario);
    public static InitialDraft FromOffer(DraftOffer offer)
    {
        if (offer is null || !Enum.IsDefined(offer.Scenario)) throw new ArgumentException("Invalid draft.");
        var draft = new InitialDraft(offer.Scenario) { NamesCompany = offer.NamesCompany, ForceName = offer.ForceName ?? "" };
        var columns = draft.Columns;
        if (offer.Mechs is null || offer.Mechs.Length != columns * Candidates || offer.Warriors is null || offer.Warriors.Length != columns * Candidates
            || offer.Choices is not { Length: Pools }) throw new ArgumentException("Invalid draft.");
        for (var p = 0; p < columns; p++) for (var c = 0; c < Candidates; c++)
        {
            draft._mechs[p, c] = DraftCatalog.Mech(offer.Mechs[p * Candidates + c]);
            var warrior = offer.Warriors[p * Candidates + c];
            if (draft._mechs[p, c]!.WeightClass != draft.MechClass(p) || !PilotGenerator.Valid(warrior)) throw new ArgumentException("Invalid draft.");
            draft._warriors[p, c] = warrior;
        }
        foreach (var pool in draft.ActivePools) if (offer.Choices[pool] >= 0) draft.Select(pool, offer.Choices[pool]);
        return draft;
    }
    /// <summary>Takes a player's confirmed choices, and the company name if this draft names it. Pools outside the draft are ignored.</summary>
    public void Accept(int[] choices, string? forceName)
    {
        if (choices is not { Length: Pools } || ActivePools.Any(pool => choices[pool] is < 0 or >= Candidates)) throw new ArgumentException("Select one candidate from each pool.");
        foreach (var pool in ActivePools) Select(pool, choices[pool]);
        if (NamesCompany) ForceName = forceName ?? "";
        if (!Complete) throw new ArgumentException("Name the company and select one candidate from each pool.");
    }

    private IEnumerable<MechSpec> ChosenMechs => Enumerable.Range(0, Columns).Select(pool => MechCandidate(pool, _choices[pool]));
    private IEnumerable<WarriorSpec> ChosenWarriors => Enumerable.Range(4, Columns).Select(pool => WarriorCandidate(pool, _choices[pool]));

    /// <summary>Forms a company of one lance per draft, in slot order, each mech piloted by the MechWarrior drafted in its column.</summary>
    public static ForceRoster EstablishCompany(IReadOnlyList<InitialDraft> drafts)
    {
        if (drafts.Count is < 1 or > ForceRoster.MaxLances || drafts.Any(draft => !draft.Complete) || !drafts[0].NamesCompany
            || drafts.Any(draft => draft.Scenario != drafts[0].Scenario))
            throw new InvalidOperationException("Every player must complete their draft, and the leader must name the company.");
        var mechs = drafts.SelectMany(draft => draft.ChosenMechs).ToArray();
        var warriors = drafts.SelectMany(draft => draft.ChosenWarriors).ToArray();
        if (warriors.Select(item => item.Id).Distinct().Count() != warriors.Length) throw new InvalidOperationException("Two lances drafted the same MechWarrior.");
        var lances = drafts.SelectMany((draft, slot) => Enumerable.Repeat<int?>(slot, draft.Columns)).ToArray();
        var roster = ForceRoster.Create(drafts[0].ForceName.Trim(), mechs, warriors, drafts.Count, lances);
        for (var i = 0; i < mechs.Length; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        return roster;
    }

    /// <summary>A draft with random mech candidates, generated MechWarriors (sharing nothing with <paramref name="inUse"/> while
    /// portraits, names and callsigns are left), a random company name and a random choice in every pool.</summary>
    public static InitialDraft CreateRandom(Random? random = null, StartingScenario scenario = StartingScenario.Established, PilotsInUse? inUse = null)
    {
        random ??= Random.Shared;
        var draft = new InitialDraft(scenario, false)
        {
            ForceName = $"{NamePrefixes[random.Next(NamePrefixes.Length)]} {NameSuffixes[random.Next(NameSuffixes.Length)]}"
        };
        // Pools of the same weight class share one shuffle, so their candidates are all different.
        var mechs = Scenarios.MechPools(scenario).Distinct().ToDictionary(weight => weight,
            weight => new Queue<MechSpec>(Shuffle(DraftCatalog.AllMechs.Where(m => m.WeightClass == weight), random)));
        for (var p = 0; p < draft.Columns; p++) for (var c = 0; c < Candidates; c++) draft._mechs[p, c] = mechs[draft.MechClass(p)].Dequeue();
        draft.GenerateWarriors(random, inUse ?? new PilotsInUse());
        foreach (var pool in draft.ActivePools) draft.Select(pool, random.Next(Candidates));
        return draft;
    }

    public string ForceName { get; set; } = "";
    public int SelectedCount => ActivePools.Count(pool => _choices[pool] >= 0);
    public int PoolCount => ActivePools.Count();
    public bool Complete => (!NamesCompany || ValidName(ForceName)) && SelectedCount == PoolCount;
    public int Choice(int pool) => _choices[pool];
    public void Select(int pool, int choice)
    {
        if (!Active(pool) || choice is < 0 or >= Candidates) throw new ArgumentOutOfRangeException(nameof(choice));
        _choices[pool] = choice;
    }
    public static bool ValidName(string? name) => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 40
        && !name.Any(char.IsControl);
    public ForceRoster Establish()
    {
        if (!Complete) throw new InvalidOperationException("Name the company and select one candidate from each pool.");
        var roster = ForceRoster.Create(ForceName.Trim(), ChosenMechs, ChosenWarriors);
        for (var column = 0; column < Columns; column++)
            roster.Assign(roster.Mechs[column].Id, roster.Warriors[column].Id);
        return roster;
    }
}

public sealed record LocationCondition(MechLocation Location, int Armor, int RearArmor, int Structure);
/// <summary>Hits counts damage levels taken by a damaged item; null for working or destroyed items, and for saves from before hits
/// were counted (one hit).</summary>
public sealed record EquipmentCondition(string Id, ComponentCondition Condition, int? Hits = null);
public sealed record AmmoCondition(string Id, int Shots);
/// <summary>Removed lists the stock items taken out in the hangar, Installed the storage items put in, in installation order, and
/// Armor the locations whose installed armor differs from stock; each is null when empty.</summary>
/// <summary>Lance is the zero-based lance the mech belongs to, or null in the reserves. Repair is its repair order, if any.</summary>
public sealed record MechSnapshot(string Id, string DefinitionId, string? WarriorId, LocationCondition[] Locations,
    EquipmentCondition[] Equipment, AmmoCondition[] Ammo, string[]? Removed = null, InstalledItem[]? Installed = null, ArmorFit[]? Armor = null,
    int? Lance = null, RepairOrder? Repair = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool ReclamationDue = false);
/// <summary>Deployments and Kills are the warrior's career record; saves from before it have none. Progress is the skill gain checks
/// banked toward each skill's next level, none in saves from before skill growth. History is the service history, oldest first, and
/// RecordsSince the date it began for a MechWarrior from a save made before histories, which has none. LastMech and LastLance are the
/// owned mech and lance of their previous deployment.</summary>
public sealed record WarriorSnapshot(WarriorSpec Spec, WarriorHealth Health, DateOnly? RecoveryDate, int Deployments = 0, int Kills = 0,
    SkillProgress? Progress = null, ServiceEvent[]? History = null, DateOnly? RecordsSince = null, string? LastMech = null, int? LastLance = null);
/// <summary>Lances is the company's lance count; saves from before lances have none. NextMech numbers the next mech to join, so a
/// sold mech's id is never reused; saves from before mech sales have none and number on from the highest id in use.</summary>
public sealed record RosterSnapshot(string ForceName, MechSnapshot[] Mechs, WarriorSnapshot[] Warriors, StorageEntry[]? Storage = null, int? Lances = null,
    int? NextMech = null, Officer[]? Officers = null);

public sealed class OwnedMech
{
    public string Id { get; }
    /// <summary>The stock catalog design.</summary>
    public MechSpec Definition { get; }
    /// <summary>The installed loadout: the stock design less the removed items, plus the installed ones.</summary>
    public MechSpec Spec { get; private set; }
    /// <summary>Stock weapons, bins, heat sinks and jump jets taken out in the hangar.</summary>
    public ImmutableHashSet<string> Removed { get; private set; }
    /// <summary>Spares from storage put in in the hangar, in installation order.</summary>
    public ImmutableArray<InstalledItem> Installed { get; private set; }
    /// <summary>Locations whose installed armor was changed from stock in the hangar.</summary>
    public ImmutableArray<ArmorFit> Armor { get; private set; }
    public LoadoutPlan Plan => new(Removed, Installed) { Armor = Armor };
    public string? WarriorId { get; internal set; }
    /// <summary>The zero-based lance the mech belongs to, or null in the reserves.</summary>
    public int? Lance { get; internal set; }
    public IReadOnlyList<LocationCondition> Locations { get; private set; }
    public IReadOnlyList<EquipmentCondition> Equipment { get; private set; }
    public IReadOnlyList<AmmoCondition> Ammo { get; private set; }
    /// <summary>The mech's repair order, queued or in a repair bay; the mech cannot deploy or change its loadout meanwhile.</summary>
    public RepairOrder? Repair { get; internal set; }
    public bool UnderRepair => Repair?.Started is not null;
    /// <summary>Only destroyed enemy mechs claimed whole owe this fee, until their first paid full repair.</summary>
    internal bool ReclamationDue { get; set; }
    internal OwnedMech(MechSnapshot save) : this(save, DraftCatalog.Mech(save.DefinitionId)) { }
    internal OwnedMech(MechSnapshot save, MechSpec definition)
    {
        if (definition.Id != save.DefinitionId) throw new ArgumentException("Definition identity does not match owned state.");
        Id = save.Id; Definition = definition; WarriorId = save.WarriorId; Lance = save.Lance; Repair = save.Repair; ReclamationDue = save.ReclamationDue;
        Removed = (save.Removed ?? []).ToImmutableHashSet(StringComparer.Ordinal); Installed = [.. save.Installed ?? []]; Armor = [.. save.Armor ?? []];
        Spec = Loadout.Build(definition, Removed, Installed, Armor);
        Locations = Array.AsReadOnly(save.Locations.ToArray()); Equipment = Array.AsReadOnly(save.Equipment.ToArray()); Ammo = Array.AsReadOnly(save.Ammo.ToArray());
    }
    /// <summary>The loadout's mass, whatever its damage or spent ammunition.</summary>
    public float Tons => Definition.Tonnage + Spec.ExtraTons;
    /// <summary>Too heavy to refit to: more than 20% over the rated tonnage.</summary>
    public bool OverTonnageLimit => Tons > EquipmentRules.MaxTons(Definition.Tonnage);
    /// <summary>A detached copy with this loadout, for previewing pending hangar changes.</summary>
    public OwnedMech WithLoadout(LoadoutPlan plan)
    {
        var copy = new OwnedMech(Snapshot(), Definition); copy.Change(plan); return copy;
    }
    /// <summary>What changing to this loadout does to storage: +1 for each item taken out (destroyed items are scrapped) and
    /// −1 for each spare newly installed.</summary>
    public IEnumerable<(string Id, int Count)> StorageChange(LoadoutPlan plan)
    {
        var kept = plan.Installed.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var installed = Installed.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in plan.Removed.Except(Removed).Order(StringComparer.Ordinal).Where(id => Condition(id) != ComponentCondition.Destroyed))
            yield return (Loadout.StorageId(Definition, id), 1);
        foreach (var item in Installed.Where(item => !kept.Contains(item.Id) && Condition(item.Id) != ComponentCondition.Destroyed))
            yield return (item.StorageId, 1);
        foreach (var item in plan.Installed.Where(item => !installed.Contains(item.Id))) yield return (item.StorageId, -1);
    }
    /// <summary>The spares a refit to this loadout takes from storage, in install order. Items bought for it are always taken; any other
    /// newly installed item is taken only beyond those of its kind the same refit takes out, which can go straight back in elsewhere.</summary>
    public string[] SparesNeeded(LoadoutPlan plan, IEnumerable<string> bought)
    {
        var changes = StorageChange(plan).ToArray();
        static Dictionary<string, int> Tally(IEnumerable<string> ids) =>
            ids.GroupBy(id => id, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        var purchased = Tally(bought);
        var freed = Tally(changes.Where(change => change.Count > 0).Select(change => change.Id));
        var needed = new List<string>();
        foreach (var (id, _) in changes.Where(change => change.Count < 0))
            if (purchased.GetValueOrDefault(id) > 0) { purchased[id]--; needed.Add(id); }
            else if (freed.GetValueOrDefault(id) > 0) freed[id]--;
            else needed.Add(id);
        return [.. needed];
    }
    /// <summary>Changes to this loadout. Removed stock items stay removed; items already installed keep their place; new items
    /// arrive operational, bins full. Armor added arrives intact; armor taken off comes off what is left, so damage is kept.</summary>
    internal void Change(LoadoutPlan plan)
    {
        if (!Removed.IsSubsetOf(plan.Removed) || plan.Removed.Any(id => !Loadout.Removable(Definition, id)))
            throw new ArgumentException("Only installed weapons, ammunition, heat sinks and jump jets can be removed.");
        var current = Installed.ToDictionary(item => item.Id, StringComparer.Ordinal);
        var next = Loadout.NextId(Installed);
        var added = plan.Installed.Where(item => !current.ContainsKey(item.Id)).ToArray();
        if (plan.Installed.Any(item => current.TryGetValue(item.Id, out var kept) && kept != item)
            || added.Any(item => Loadout.InstallOrder(item.Id) < Loadout.InstallOrder(next) || StorageCatalog.Describe(item.StorageId) is null
                || !Enum.IsDefined(item.Location))
            || plan.Installed.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != plan.Installed.Length)
            throw new ArgumentException("Invalid installed equipment.");
        if (Loadout.ArmorProblem(Definition, plan.Armor) is not null) throw new ArgumentException("Invalid armor.");
        var before = Spec.Locations;
        var gone = Installed.Select(item => item.Id).Except(plan.Installed.Select(item => item.Id)).Concat(plan.Removed).ToHashSet(StringComparer.Ordinal);
        Removed = plan.Removed; Installed = plan.Installed; Armor = plan.Armor; Spec = Loadout.Build(Definition, Removed, Installed, Armor);
        Locations = Array.AsReadOnly(Locations.Select(state =>
        {
            var old = before.Single(item => item.Location == state.Location); var now = Spec.Locations.Single(item => item.Location == state.Location);
            return state with
            {
                Armor = Fitted(state.Armor, old.Armor, now.Armor), RearArmor = Fitted(state.RearArmor, old.RearArmor, now.RearArmor)
            };
        }).ToArray());
        // Added armor arrives intact; armor taken off leaves what remains, at most the new installed amount.
        static int Fitted(int current, int before, int after) => after > before ? current + after - before : Math.Min(current, after);
        Equipment = Array.AsReadOnly(Equipment.Where(item => !gone.Contains(item.Id))
            .Concat(added.Select(item => new EquipmentCondition(item.Id, ComponentCondition.Operational))).ToArray());
        Ammo = Array.AsReadOnly(Ammo.Where(item => !gone.Contains(item.Id))
            .Concat(Spec.Ammo.Where(bin => added.Any(item => item.Id == bin.Id)).Select(bin => new AmmoCondition(bin.Id, bin.Shots))).ToArray());
    }
    /// <summary>Keeps a battle's damage. Every installed bin refills for free afterwards.</summary>
    internal void ApplyBattle(IEnumerable<LocationCondition> locations, IEnumerable<EquipmentCondition> equipment)
    {
        var after = locations.ToArray(); var items = equipment.ToArray();
        if (!after.Select(item => item.Location).Order().SequenceEqual(Locations.Select(item => item.Location).Order())
            || !items.Select(item => item.Id).Order(StringComparer.Ordinal).SequenceEqual(Equipment.Select(item => item.Id).Order(StringComparer.Ordinal)))
            throw new ArgumentException("Battle damage does not match the BattleMech.");
        Locations = Array.AsReadOnly(Locations.Select(state => after.Single(item => item.Location == state.Location)).ToArray());
        Equipment = Array.AsReadOnly(Equipment.Select(state => items.Single(item => item.Id == state.Id)).ToArray());
        Ammo = Array.AsReadOnly(Spec.Ammo.Select(bin => new AmmoCondition(bin.Id, bin.Shots)).ToArray());
    }
    /// <summary>Completes a repair: armor (on intact locations, for an armor repair) returns to the installed amount; a full
    /// repair also rebuilds structure, returns every component, weapon and bin to working order and refills the bins.</summary>
    internal void Repaired(RepairScope scope, IReadOnlyCollection<string>? missing = null)
    {
        var all = scope == RepairScope.All;
        Locations = Array.AsReadOnly(Locations.Select(state =>
        {
            if (!all && state.Structure <= 0) return state;
            var full = Spec.Locations.Single(item => item.Location == state.Location);
            return state with { Armor = full.Armor, RearArmor = full.RearArmor, Structure = all ? full.Structure : state.Structure };
        }).ToArray());
        if (!all) return;
        // Destroyed items with no spare stay as they were.
        Equipment = Array.AsReadOnly(Equipment.Select(item => missing?.Contains(item.Id) == true ? item
            : item with { Condition = ComponentCondition.Operational, Hits = null }).ToArray());
        Ammo = Array.AsReadOnly(Spec.Ammo.Select(bin => new AmmoCondition(bin.Id, bin.Shots)).ToArray());
    }
    public ComponentCondition Condition(string id) => Equipment.Single(item => item.Id == id).Condition;
    /// <summary>"Damaged", "Critically damaged" and the like; with <paramref name="levels"/> a critical system's level count follows.</summary>
    public string ConditionText(string id, bool levels = false) => CriticalText.Condition(Spec, Equipment.Single(item => item.Id == id), levels);
    public bool LocationIntact(MechLocation location) => Locations.Single(item => item.Location == location).Structure > 0;
    private bool Functional(ComponentKind kind) => Spec.Components.Where(item => item.Kind == kind)
        .All(item => Condition(item.Id) != ComponentCondition.Destroyed && LocationIntact(item.Location));
    /// <summary>Heat sinks still working: the stock count less grouped sinks destroyed or in a lost location, as in combat.</summary>
    public int EffectiveHeatSinks => Math.Max(0, Spec.HeatSinks - Spec.Components
        .Where(item => item.Kind == ComponentKind.HeatSink && (!LocationIntact(item.Location) || Condition(item.Id) == ComponentCondition.Destroyed))
        .Sum(item => item.HeatSinkCount));
    public bool WeaponUsable(WeaponSpec weapon) => Condition(weapon.Id) != ComponentCondition.Destroyed && LocationIntact(weapon.Location)
        && (weapon.AmmoKind is null || Spec.Ammo.Any(bin => bin.AmmoKind == weapon.AmmoKind && LocationIntact(bin.Location)
            && Condition(bin.Id) != ComponentCondition.Destroyed && Ammo.Single(item => item.Id == bin.Id).Shots > 0));
    // A struck cockpit kills its MechWarrior, so the mech stays out of action until it is repaired.
    public bool Operational => Functional(ComponentKind.Cockpit)
        && Spec.Components.Where(item => item.Kind == ComponentKind.Cockpit).All(item => Condition(item.Id) == ComponentCondition.Operational)
        && Functional(ComponentKind.FusionEngine) && Functional(ComponentKind.Gyro)
        && Functional(ComponentKind.Hip) && Functional(ComponentKind.UpperLegActuator) && Functional(ComponentKind.LowerLegActuator)
        && LocationIntact(MechLocation.LeftLeg) && LocationIntact(MechLocation.RightLeg) && Spec.Weapons.Any(WeaponUsable);
    private LocationSpec LocationSpec(MechLocation location) => Spec.Locations.Single(loc => loc.Location == location);
    /// <summary>Front or rear armor below the installed amount somewhere.</summary>
    public bool ArmorDamaged => Locations.Any(item => item.Armor < LocationSpec(item.Location).Armor || item.RearArmor < LocationSpec(item.Location).RearArmor);
    /// <summary>Internal structure below stock somewhere.</summary>
    public bool InternalsDamaged => Locations.Any(item => item.Structure < LocationSpec(item.Location).Structure);
    /// <summary>A component, weapon or ammunition bin damaged or destroyed. Spent ammunition is not damage.</summary>
    public bool SystemsDamaged => Equipment.Any(item => item.Condition != ComponentCondition.Operational);
    public bool Damaged => ArmorDamaged || InternalsDamaged || SystemsDamaged;
    public string Status => !Operational ? "Not operational" : Damaged ? "Operational · damaged" : "Operational";
    internal MechSnapshot Snapshot() => new(Id, Definition.Id, WarriorId, Locations.ToArray(), Equipment.ToArray(), Ammo.ToArray(),
        Removed.Count == 0 ? null : Removed.Order(StringComparer.Ordinal).ToArray(), Installed.IsEmpty ? null : Installed.ToArray(),
        Armor.IsEmpty ? null : Armor.OrderBy(item => item.Location).ToArray(), Lance, Repair, ReclamationDue);
}

public sealed class RosterWarrior
{
    /// <summary>The MechWarrior as they stand now: skills rise as they <see cref="SkillGrowth">grow</see>.</summary>
    public WarriorSpec Spec { get; private set; }
    public string Id => Spec.Id;
    /// <summary>Successful skill gain checks toward each skill's next level.</summary>
    public SkillProgress Progress { get; private set; }
    public WarriorHealth Health { get; internal set; }
    public DateOnly? RecoveryDate { get; internal set; }
    /// <summary>Settled missions this warrior fought in, won or lost.</summary>
    public int Deployments { get; internal set; }
    /// <summary>Enemy BattleMechs this warrior disabled or destroyed.</summary>
    public int Kills { get; internal set; }
    /// <summary>The service history, oldest first; the rolodex shows it newest first.</summary>
    public IReadOnlyList<ServiceEvent> History => _history.AsReadOnly();
    private readonly List<ServiceEvent> _history;
    /// <summary>When the history began for a MechWarrior from a save made before histories; null when it is complete.</summary>
    public DateOnly? RecordsSince { get; }
    /// <summary>The owned mech and lance of the previous deployment, which a deployment's history entry is compared against.</summary>
    internal string? LastMech { get; set; }
    internal int? LastLance { get; set; }
    internal RosterWarrior(WarriorSnapshot save)
    {
        Spec = save.Spec; Health = save.Health; RecoveryDate = save.RecoveryDate; Progress = save.Progress ?? SkillProgress.None;
        Deployments = Math.Max(0, save.Deployments); Kills = Math.Max(0, save.Kills);
        _history = [.. save.History ?? []]; RecordsSince = save.RecordsSince; LastMech = save.LastMech; LastLance = save.LastLance;
    }
    internal void Record(ServiceEvent item) => _history.Add(item);
    /// <summary>Banks a successful skill gain check; returns whether the skill rose a level.</summary>
    internal bool GainSkill(WarriorSkill skill)
    {
        var (spec, progress, advanced) = SkillGrowth.Gain(Spec, Progress, skill);
        Spec = spec; Progress = progress; return advanced;
    }
    internal void SetVoice(string voice) => Spec = Spec with { Voice = voice };
    public bool Ready => Health == WarriorHealth.Healthy;
    public string Status => Health switch { WarriorHealth.Healthy => "Healthy · ready for deployment", WarriorHealth.Injured => $"Injured · recovers {RecoveryDate:dd MMM yyyy}", _ => "In memoriam" };
    internal WarriorSnapshot Snapshot() => new(Spec, Health, RecoveryDate, Deployments, Kills, Progress == SkillProgress.None ? null : Progress,
        [.. _history], RecordsSince, LastMech, LastLance);
}

/// <summary>Owned assets and personnel; assignments are independent of any future mission deployment.</summary>
public sealed class ForceRoster
{
    public string ForceName { get; }
    public IReadOnlyList<OwnedMech> Mechs { get; }
    private readonly List<OwnedMech> _mechs;
    public IReadOnlyList<RosterWarrior> Warriors => _warriors.AsReadOnly();
    private readonly List<RosterWarrior> _warriors;
    private readonly List<Officer> _officers;
    public IReadOnlyList<Officer> Officers => _officers.AsReadOnly();
    internal Specialty Benefits
    {
        get
        {
            var result = Specialty.None;
            foreach (var officer in _officers)
                foreach (var skill in officer.Expertise) result |= Officer.Benefit(skill);
            return result;
        }
    }
    internal bool Has(Specialty skill) => (Benefits & skill) != 0;
    /// <summary>Spare equipment, stocked once when the company forms (or when an older save first loads).</summary>
    public IReadOnlyList<StorageEntry> Storage => _storage.AsReadOnly();
    private readonly List<StorageEntry> _storage;
    public int ReadyWarriors => Warriors.Count(item => item.Ready);
    public const int LanceSize = 4, MaxLances = 8;
    /// <summary>One lance per player slot, fixed when the company forms.</summary>
    public int LanceCount { get; }
    private ForceRoster(string name, IEnumerable<OwnedMech> mechs, IEnumerable<RosterWarrior> warriors, IEnumerable<StorageEntry>? storage = null, int lances = 1,
        int? nextMech = null, IEnumerable<Officer>? officers = null)
    {
        _officers = [.. officers ?? []];
        ForceName = name; _mechs = mechs.ToList(); Mechs = _mechs.AsReadOnly(); _warriors = warriors.ToList();
        _storage = (storage ?? StorageCatalog.Stock(Mechs.Select(item => item.Definition))).ToList();
        LanceCount = lances;
        _nextMech = Math.Max(nextMech ?? 1, HighestMechNumber(_mechs.Select(item => item.Id).Concat(_warriors.Select(item => item.LastMech))) + 1);
    }
    /// <summary>The number of the next mech to join: mech ids are never reused, so a MechWarrior's last mech is never mistaken for another.</summary>
    private int _nextMech;
    /// <summary>The highest number among "mech-N" ids, or 0.</summary>
    private static int HighestMechNumber(IEnumerable<string?> ids) => ids
        .Select(id => id is not null && id.StartsWith("mech-", StringComparison.Ordinal) && int.TryParse(id.AsSpan(5), out var number) ? number : 0)
        .DefaultIfEmpty(0).Max();
    private string NextMechId() => $"mech-{_nextMech++}";
    /// <summary>A new company: its mechs fill the lances in order, four to a lance, and any beyond them start in the reserves;
    /// <paramref name="lanceOf"/>, when given, names each mech's lance instead.</summary>
    internal static ForceRoster Create(string name, IEnumerable<MechSpec> mechs, IEnumerable<WarriorSpec> warriors, int lances = 1, int?[]? lanceOf = null)
    {
        if (lances is < 1 or > MaxLances) throw new ArgumentOutOfRangeException(nameof(lances));
        if (lanceOf?.Any(lance => lance is { } value && (value < 0 || value >= lances)) == true
            || lanceOf?.Where(lance => lance is not null).GroupBy(lance => lance).Any(group => group.Count() > LanceSize) == true)
            throw new ArgumentOutOfRangeException(nameof(lanceOf));
        var units = mechs.Select((spec, i) => new OwnedMech(new($"mech-{i + 1}", spec.Id, null,
            spec.Locations.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure)).ToArray(),
            spec.Weapons.Select(item => item.Id).Concat(spec.Components.Select(item => item.Id)).Concat(spec.Ammo.Select(item => item.Id))
                .Select(id => new EquipmentCondition(id, ComponentCondition.Operational)).ToArray(),
            spec.Ammo.Select(item => new AmmoCondition(item.Id, item.Shots)).ToArray(),
            Lance: lanceOf is not null ? (i < lanceOf.Length ? lanceOf[i] : null) : i < lances * LanceSize ? i / LanceSize : null)));
        return new(name, units, warriors.Select(spec => new RosterWarrior(new(spec, WarriorHealth.Healthy, null))), lances: lances);
    }
    public static string LanceName(int lance) => $"Lance {lance + 1}";
    public IEnumerable<OwnedMech> LanceMechs(int lance) => Mechs.Where(item => item.Lance == lance);
    /// <summary>The tonnage of every mech in a lance, whatever its condition and whether or not it has a MechWarrior.</summary>
    public int LanceTonnage => Mechs.Where(item => item.Lance is not null).Sum(item => item.Spec.Tonnage);
    /// <summary>The mechs in lances, which mission offers are scaled to.</summary>
    public int LanceMechCount => Mechs.Count(item => item.Lance is not null);
    public IEnumerable<OwnedMech> Reserves => Mechs.Where(item => item.Lance is null);
    /// <summary>Whether a player slot may act on a mech: one in the slot's own lance or in the reserves, never another player's lance.
    /// Its MechWarrior goes with it.</summary>
    public bool Controls(int slot, OwnedMech mech) => mech.Lance is null || mech.Lance == slot;
    /// <summary>Moves a mech into a lance with room, or into the reserves (null). Its pilot assignment is kept.</summary>
    public void SetLance(string mechId, int? lance)
    {
        var mech = Mechs.SingleOrDefault(item => item.Id == mechId) ?? throw new ArgumentException("Unknown owned BattleMech.");
        if (lance == mech.Lance) return;
        if (lance is { } target && (target < 0 || target >= LanceCount)) throw new ArgumentOutOfRangeException(nameof(lance), "The company has no such lance.");
        if (lance is { } full && LanceMechs(full).Count() >= LanceSize) throw new InvalidOperationException($"A lance holds at most {LanceSize} BattleMechs.");
        mech.Lance = lance;
    }
    /// <summary>A hired MechWarrior joins the company healthy and unassigned.</summary>
    internal RosterWarrior Hire(WarriorSpec spec)
    {
        if (Warriors.Any(item => item.Id == spec.Id)) throw new InvalidOperationException("That MechWarrior is already in the company.");
        var warrior = new RosterWarrior(new(spec, WarriorHealth.Healthy, null));
        _warriors.Add(warrior);
        return warrior;
    }
    /// <summary>A dismissed MechWarrior leaves the company, and their mech, for good. The deceased stay in memoriam.</summary>
    internal void Dismiss(string warriorId)
    {
        var warrior = Warriors.SingleOrDefault(item => item.Id == warriorId) ?? throw new ArgumentException("Unknown owned MechWarrior.");
        if (warrior.Health == WarriorHealth.Dead) throw new InvalidOperationException("A deceased MechWarrior cannot be dismissed.");
        if (Assignment(warriorId) is { } mech) mech.WarriorId = null;
        _warriors.Remove(warrior);
    }
    /// <summary>Gives a living MechWarrior in the company another of the <see cref="PilotVoices">voices</see> that suit their gender.</summary>
    public void SetVoice(string warriorId, string voice)
    {
        var warrior = Warriors.SingleOrDefault(item => item.Id == warriorId) ?? throw new ArgumentException("Unknown owned MechWarrior.");
        if (warrior.Health == WarriorHealth.Dead) throw new InvalidOperationException("A deceased MechWarrior's voice cannot be changed.");
        var chosen = PilotVoices.Find(voice) ?? throw new ArgumentException("Unknown voice.");
        if (chosen.Gender != warrior.Spec.Gender) throw new ArgumentException("That voice does not suit this MechWarrior.");
        warrior.SetVoice(chosen.Id);
    }
    public Officer? Incumbent(OfficerPost post) => _officers.SingleOrDefault(item => item.Post == post);
    internal void Appoint(Officer officer)
    {
        if (Incumbent(officer.Post) is not null) throw new InvalidOperationException("That post is occupied.");
        _officers.Add(officer);
    }
    internal void DismissOfficer(string id)
    {
        if (_officers.RemoveAll(item => item.Id == id) == 0) throw new InvalidOperationException("That officer is no longer in the company.");
    }

    /// <summary>Quarterly pay for living MechWarriors and the officers in post.</summary>
    public long Salaries => Warriors.Where(item => item.Health != WarriorHealth.Dead).Sum(item => item.Spec.Salary) + _officers.Sum(item => item.Salary);
    public int SalariedWarriors => Warriors.Count(item => item.Health != WarriorHealth.Dead);
    public OwnedMech? Assignment(string warriorId) => Mechs.SingleOrDefault(item => item.WarriorId == warriorId);
    public RosterWarrior? Pilot(OwnedMech mech) => Warriors.SingleOrDefault(item => item.Id == mech.WarriorId);
    public void Assign(string mechId, string? warriorId, bool confirmSwap = false)
    {
        var target = Mechs.SingleOrDefault(item => item.Id == mechId) ?? throw new ArgumentException("Unknown owned BattleMech.");
        if (warriorId == target.WarriorId) return;
        if (warriorId is null) { target.WarriorId = null; return; }
        var warrior = Warriors.SingleOrDefault(item => item.Id == warriorId) ?? throw new ArgumentException("Unknown owned MechWarrior.");
        if (warrior.Health == WarriorHealth.Dead) throw new InvalidOperationException("A deceased MechWarrior cannot be assigned.");
        var previous = Assignment(warriorId);
        if (previous is not null && !confirmSwap) throw new InvalidOperationException("Confirm the transfer or swap before changing an occupied assignment.");
        if (previous is not null) previous.WarriorId = target.WarriorId;
        target.WarriorId = warriorId;
    }
    /// <summary>A detached copy with these mechs' loadouts replaced, for a simulated deployment of pending hangar changes.</summary>
    public ForceRoster WithLoadouts(IReadOnlyDictionary<string, LoadoutPlan> plans) =>
        new(ForceName, Mechs.Select(mech => plans.TryGetValue(mech.Id, out var plan) ? mech.WithLoadout(plan) : new OwnedMech(mech.Snapshot(), mech.Definition)),
            Warriors.Select(warrior => new RosterWarrior(warrior.Snapshot())), _storage, LanceCount, _nextMech, Officers);
    /// <summary>Commits a mech's loadout: items taken out join storage, except destroyed ones, which are scrapped, and newly
    /// installed items leave it. Bought items join storage first, so they install like spares. A loadout more than 20% over tonnage, or one
    /// needing spares storage lacks, is refused.</summary>
    public void ApplyLoadout(string mechId, LoadoutPlan plan, IEnumerable<string>? bought = null)
    {
        var mech = Mechs.SingleOrDefault(item => item.Id == mechId) ?? throw new ArgumentException("Unknown owned BattleMech.");
        if (bought?.Any(id => StorageCatalog.Describe(id) is null) == true) throw new ArgumentException("Unknown equipment.");
        var changes = mech.StorageChange(plan).Concat((bought ?? []).Select(id => (Id: id, Count: 1))).GroupBy(item => item.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Count), StringComparer.Ordinal);
        if (changes.Any(pair => (_storage.SingleOrDefault(item => item.Id == pair.Key)?.Count ?? 0) + pair.Value < 0))
            throw new ArgumentException("Storage lacks the spares this loadout installs.");
        if (mech.WithLoadout(plan).OverTonnageLimit) throw new ArgumentException("The loadout is more than 20% over tonnage.");
        mech.Change(plan);
        foreach (var (id, count) in changes) Store(id, count);
    }
    /// <summary>Adds spares to storage, or takes them out with a negative count; storage never goes below zero.</summary>
    internal void Store(string storageId, int count)
    {
        if (StorageCatalog.Describe(storageId) is null) throw new ArgumentException("Unknown equipment.");
        var index = _storage.FindIndex(item => item.Id == storageId);
        if ((index >= 0 ? _storage[index].Count : 0) + count < 0) throw new InvalidOperationException("Storage lacks those spares.");
        if (index >= 0) _storage[index] = _storage[index] with { Count = _storage[index].Count + count };
        else _storage.Add(new(storageId, count));
        _storage.RemoveAll(item => item.Count == 0);
        _storage.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
    }
    /// <summary>A stock mech taken as salvage joins the reserves with no pilot, in the condition it was taken, its bins full.
    /// It takes the next free mech id.</summary>
    internal OwnedMech AddSalvagedMech(MechSpec stock, LocationCondition[] locations, EquipmentCondition[] equipment, bool reclaimed = false)
    {
        var mech = new OwnedMech(new(NextMechId(), stock.Id, null,
            stock.Locations.Select(loc => locations.Single(item => item.Location == loc.Location)).ToArray(),
            stock.Weapons.Select(item => item.Id).Concat(stock.Components.Select(item => item.Id)).Concat(stock.Ammo.Select(item => item.Id))
                .Select(id => equipment.Single(item => item.Id == id)).ToArray(),
            stock.Ammo.Select(item => new AmmoCondition(item.Id, item.Shots)).ToArray(), ReclamationDue: reclaimed), stock);
        _mechs.Add(mech);
        return mech;
    }
    /// <summary>A bought mech joins a lance (or the reserves, null) new: intact, its stock loadout, bins full and no pilot. It adds no
    /// spares to storage. It takes the next mech id.</summary>
    internal OwnedMech AddBoughtMech(MechSpec stock, int? lance)
    {
        if (lance is { } target && (target < 0 || target >= LanceCount || LanceMechs(target).Count() >= LanceSize))
            throw new InvalidOperationException("That lance has no room.");
        var mech = new OwnedMech(new(NextMechId(), stock.Id, null,
            stock.Locations.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure)).ToArray(),
            stock.Weapons.Select(item => item.Id).Concat(stock.Components.Select(item => item.Id)).Concat(stock.Ammo.Select(item => item.Id))
                .Select(id => new EquipmentCondition(id, ComponentCondition.Operational)).ToArray(),
            stock.Ammo.Select(item => new AmmoCondition(item.Id, item.Shots)).ToArray(), Lance: lance), stock);
        _mechs.Add(mech);
        return mech;
    }
    /// <summary>A sold mech leaves the company, with everything installed on it; its MechWarrior stays, unassigned.</summary>
    internal void RemoveMech(string mechId)
    {
        var mech = Mechs.SingleOrDefault(item => item.Id == mechId) ?? throw new ArgumentException("Unknown owned BattleMech.");
        _mechs.Remove(mech);
    }
    public int Stored(string storageId) => _storage.SingleOrDefault(item => item.Id == storageId)?.Count ?? 0;
    public void SetHealth(string warriorId, WarriorHealth health, DateOnly? recoveryDate, DateOnly today)
    {
        var warrior = Warriors.SingleOrDefault(item => item.Id == warriorId) ?? throw new ArgumentException("Unknown owned MechWarrior.");
        if (!Enum.IsDefined(health) || (health == WarriorHealth.Injured ? recoveryDate is null || recoveryDate <= today : recoveryDate is not null))
            throw new ArgumentException("An injury needs a future recovery date; other health states cannot have one.");
        if (warrior.Health == WarriorHealth.Dead && health != WarriorHealth.Dead) throw new InvalidOperationException("Death is permanent.");
        warrior.Health = health; warrior.RecoveryDate = recoveryDate;
        if (health == WarriorHealth.Dead && Assignment(warriorId) is { } mech) mech.WarriorId = null;
    }
    /// <summary>Injured MechWarriors whose recovery date has come are healthy again; returns them.</summary>
    internal RosterWarrior[] Recover(DateOnly today)
    {
        var healed = Warriors.Where(item => item.Health == WarriorHealth.Injured && item.RecoveryDate <= today).ToArray();
        foreach (var warrior in healed) { warrior.Health = WarriorHealth.Healthy; warrior.RecoveryDate = null; }
        return healed;
    }
    public RosterSnapshot Snapshot() => new(ForceName, Mechs.Select(item => item.Snapshot()).ToArray(), Warriors.Select(item => item.Snapshot()).ToArray(), Storage.ToArray(), LanceCount,
        _nextMech, [.. Officers]);
    /// <summary>Multiplies saved armor and structure, leaving malformed entries for Restore to reject.</summary>
    internal static RosterSnapshot Rescale(RosterSnapshot save, int factor)
    {
        int Scale(int value) => value >= 0 && value <= int.MaxValue / factor ? value * factor : -1;
        return save with
        {
            Mechs = save.Mechs?.Select(mech => mech is null ? null! : mech with
            {
                Locations = mech.Locations?.Select(loc => loc is null ? null! : loc with
                    { Armor = Scale(loc.Armor), RearArmor = Scale(loc.RearArmor), Structure = Scale(loc.Structure) }).ToArray()!
            }).ToArray()!
        };
    }
    public static ForceRoster Restore(RosterSnapshot save, DateOnly date)
    {
        if (!InitialDraft.ValidName(save.ForceName) || save.ForceName != save.ForceName.Trim() || save.Mechs is null || save.Warriors is null
            || save.Lances is < 1 or > MaxLances || save.NextMech < 1)
            throw new ArgumentException("Invalid roster.");
        // Saves from before lances form one lance from the first four mechs; the rest join the reserves.
        var lances = save.Lances ?? 1;
        if (save.Lances is null) save = save with { Mechs = save.Mechs.Select((mech, i) => mech is null ? null! : mech with { Lance = i < LanceSize ? 0 : null }).ToArray() };
        if (save.Mechs.Any(mech => mech?.Lance is { } lance && (lance < 0 || lance >= lances))
            || save.Mechs.Where(mech => mech?.Lance is not null).GroupBy(mech => mech.Lance).Any(group => group.Count() > LanceSize))
            throw new ArgumentException("Invalid lance.");
        var warriorIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var warrior in save.Warriors)
        {
            if (warrior is null || !PilotGenerator.Valid(warrior.Spec) || !warriorIds.Add(warrior.Spec.Id) || !Enum.IsDefined(warrior.Health)
                || (warrior.Progress is { } progress && !SkillGrowth.ValidProgress(warrior.Spec, progress))
                || (warrior.Health == WarriorHealth.Injured ? warrior.RecoveryDate is null || warrior.RecoveryDate <= date : warrior.RecoveryDate is not null)
                || warrior.History?.Any(item => !ServiceRecord.Valid(item, date)) == true || warrior.RecordsSince > date
                || warrior.LastLance is < 0 or >= MaxLances)
                throw new ArgumentException("Invalid MechWarrior state.");
        }
        var posts = new HashSet<OfficerPost>();
        var officerIds = new HashSet<string>(StringComparer.Ordinal);
        var officers = (save.Officers ?? []).Select(Officer.Restore).ToArray();
        foreach (var officer in officers)
            if (!posts.Add(officer.Post) || !officerIds.Add(officer.Id) || warriorIds.Contains(officer.Id))
                throw new ArgumentException("Invalid company officers.");
        var mechIds = new HashSet<string>(StringComparer.Ordinal); var assigned = new HashSet<string>(StringComparer.Ordinal);
        var mechs = new List<MechSnapshot>();
        foreach (var saved in save.Mechs)
        {
            if (saved is null || string.IsNullOrWhiteSpace(saved.Id) || !mechIds.Add(saved.Id)) throw new ArgumentException("Invalid BattleMech identity.");
            var stock = DraftCatalog.Mech(saved.DefinitionId);
            var mech = Migrate(saved, stock); mechs.Add(mech);
            if (mech.Removed is { } removed && (removed.Length == 0 || removed.Any(id => id is null || !Loadout.Removable(stock, id))
                || removed.Distinct(StringComparer.Ordinal).Count() != removed.Length)) throw new ArgumentException("Invalid loadout.");
            if (mech.Installed is { } installed && (installed.Length == 0 || installed.Any(item => item is null || Loadout.InstallOrder(item.Id) <= 0
                || StorageCatalog.Describe(item.StorageId) is null || !Enum.IsDefined(item.Location)
                || item.Mount is { } mount && (!MountLayout.Classes.Contains(mount) || item.StorageId.StartsWith("weapon:", StringComparison.Ordinal)))
                || installed.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != installed.Length)) throw new ArgumentException("Invalid loadout.");
            if (mech.Armor is { } armor && (armor.Length == 0 || Loadout.ArmorProblem(stock, armor) is not null)) throw new ArgumentException("Invalid loadout.");
            var spec = Loadout.Build(stock, (mech.Removed ?? []).ToHashSet(StringComparer.Ordinal), mech.Installed ?? [], mech.Armor);
            var layout = CriticalLayout.For(spec);
            if ((mech.Installed ?? []).Any(item => CriticalLayout.Used(layout[item.Location]) > EquipmentRules.Capacity(item.Location)))
                throw new ArgumentException("Invalid loadout.");
            if (mech.WarriorId is { } pilot && (!warriorIds.Contains(pilot) || !assigned.Add(pilot)
                || save.Warriors.Single(item => item.Spec.Id == pilot).Health == WarriorHealth.Dead)) throw new ArgumentException("Invalid pilot assignment.");
            if (mech.Locations is null || mech.Locations.Length != spec.Locations.Length || mech.Locations.Any(item => item is null)
                || mech.Locations.Select(item => item.Location).Distinct().Count() != spec.Locations.Length) throw new ArgumentException("Invalid location condition.");
            foreach (var loc in mech.Locations)
            {
                var maximum = spec.Locations.SingleOrDefault(item => item.Location == loc.Location) ?? throw new ArgumentException("Unknown location.");
                if (loc.Armor < 0 || loc.Armor > maximum.Armor || loc.RearArmor < 0 || loc.RearArmor > maximum.RearArmor
                    || loc.Structure < 0 || loc.Structure > maximum.Structure) throw new ArgumentException("Invalid armor or structure.");
            }
            var equipmentIds = spec.Weapons.Select(item => item.Id).Concat(spec.Components.Select(item => item.Id)).Concat(spec.Ammo.Select(item => item.Id)).ToHashSet();
            if (mech.Equipment is null || mech.Equipment.Length != equipmentIds.Count || mech.Equipment.Any(item => item is null || !Enum.IsDefined(item.Condition)
                || item.Hits is { } hits && (item.Condition != ComponentCondition.Damaged || hits < 1))
                || !equipmentIds.SetEquals(mech.Equipment.Select(item => item.Id)) || mech.Equipment.Select(item => item.Id).Distinct().Count() != equipmentIds.Count)
                throw new ArgumentException("Invalid component condition.");
            if (mech.Ammo is null || mech.Ammo.Any(item => item is null) || mech.Ammo.Length != spec.Ammo.Length
                || !mech.Ammo.Select(item => item.Id).ToHashSet().SetEquals(spec.Ammo.Select(item => item.Id))
                || mech.Ammo.Select(item => item.Id).Distinct().Count() != spec.Ammo.Length) throw new ArgumentException("Invalid ammunition bins.");
            foreach (var bin in mech.Ammo)
                if (bin.Shots < 0 || bin.Shots > spec.Ammo.Single(item => item.Id == bin.Id).Shots) throw new ArgumentException("Invalid ammunition quantity.");
            if (mech.Repair is { } order && (!Enum.IsDefined(order.Scope) || order.Days < 1 || order.Cost < 0 || order.Sequence < 0
                || (order.Refit ? order.Plan is null || order.Cost != 0 || order.Missing is not null || !ValidRefit(mech, order.Plan) : order.Plan is not null)
                || order.Started is { } started && (started > date || order.Completes <= date)
                || order.Parts?.Any(id => id is null || StorageCatalog.Describe(id) is null) == true
                || order.Missing?.Any(id => id is null || !equipmentIds.Contains(id)) == true))
                throw new ArgumentException("Invalid repair order.");
        }
        var orders = mechs.Select(item => item.Repair).OfType<RepairOrder>().ToArray();
        if (orders.Count(item => item.Started is not null) > RepairTuning.Bays || orders.Select(item => item.Sequence).Distinct().Count() != orders.Length)
            throw new ArgumentException("Invalid repair order.");
        if (save.Storage is { } storage && (storage.Any(item => item is null || item.Count <= 0 || item.Id is null || StorageCatalog.Describe(item.Id) is null)
            || storage.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != storage.Length))
            throw new ArgumentException("Invalid equipment storage.");
        // MechWarriors from saves made before service histories start theirs on the day the save loads.
        return new(save.ForceName, mechs.Select(item => new OwnedMech(item)),
            save.Warriors.Select(item => new RosterWarrior(item.History is null ? item with { History = [], RecordsSince = date } : item)), save.Storage, lances,
            save.NextMech, officers);
    }
    /// <summary>A saved refit's plan must be a loadout the mech can change to.</summary>
    private static bool ValidRefit(MechSnapshot mech, LoadoutPlan plan)
    {
        try { return !new OwnedMech(mech).WithLoadout(plan).OverTonnageLimit; }
        catch (ArgumentException) { return false; }
    }
    /// <summary>Saves from before heat sinks and jump jets were individual items record one condition per group; each item inherits it.</summary>
    private static MechSnapshot Migrate(MechSnapshot mech, MechSpec stock)
    {
        if (mech.Equipment is null) return mech;
        var ids = stock.Weapons.Select(item => item.Id).Concat(stock.Components.Select(item => item.Id)).Concat(stock.Ammo.Select(item => item.Id)).ToHashSet();
        return mech with
        {
            Equipment = mech.Equipment.SelectMany(item =>
            {
                if (item is null || ids.Contains(item.Id)) return [item!];
                var parts = stock.Components.Where(c => c.Id.StartsWith(item.Id + ".", StringComparison.Ordinal)).ToArray();
                return parts.Length == 0 ? [item] : parts.Select(c => item with { Id = c.Id });
            }).ToArray()
        };
    }
}
