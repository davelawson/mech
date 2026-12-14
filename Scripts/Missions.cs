using System.Text.Json.Serialization;

namespace Mech;

/// <summary>An enemy pilot's Gunnery, Piloting, Sensors and Grit, 2–7 like a MechWarrior's.</summary>
public sealed record EnemySkills(int Gunnery, int Piloting, int Sensors, int Grit)
{
    [JsonIgnore] public int Points => WarriorSkills.Spent(Gunnery) + WarriorSkills.Spent(Piloting) + WarriorSkills.Spent(Sensors) + WarriorSkills.Spent(Grit);
    [JsonIgnore] public WarriorExperience Rank => WarriorSkills.RankFor(Points);
    [JsonIgnore] public bool Valid => new[] { Gunnery, Piloting, Sensors, Grit }.All(rating => rating is >= WarriorSkills.Expert and <= WarriorSkills.Untrained);
    /// <summary>Every skill at the rating a rank stands for (see <see cref="MissionTuning.EnemySkill"/>).</summary>
    public static EnemySkills Uniform(WarriorExperience rank) { var skill = MissionTuning.EnemySkill[(int)rank]; return new(skill, skill, skill, skill); }
}

/// <summary>One BattleMech or combat vehicle of a mission's opposition (MechId names either, see <see cref="UnitCatalog"/>) and its
/// unnamed pilot or crew: the pilot's rank, and the skills that make it. Offers
/// saved before enemy skills were rolled (December 6, 2026) have no skills, and their pilots take their rank's uniform skills. On a
/// patrol, Group is the patrol leg it guards: group 0 stands between the first and second locations. On a Take and Hold, Wave is 0
/// for the garrison and 1 to 3 for the reinforcement wave it arrives with.</summary>
public sealed record EnemyMech(string MechId, [property: JsonConverter(typeof(EnemyRankConverter))] WarriorExperience Rank, int? Group = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Wave = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] EnemySkills? Skills = null)
{
    /// <summary>The pilot's skills: those rolled for it, or its rank's uniform skills.</summary>
    [JsonIgnore] public EnemySkills PilotSkills => Skills ?? EnemySkills.Uniform(Rank);
    /// <summary>A mech whose pilot has these rolled skills, ranked by the points they hold.</summary>
    public static EnemyMech Piloted(string mechId, EnemySkills skills, int? group = null, int? wave = null) => new(mechId, skills.Rank, group, wave, skills);
}

/// <summary>Reads enemy ranks by name, including the names saves used before November 24, 2026 (Green, Regular, Veteran, Elite,
/// which were Corporal to Captain).</summary>
public sealed class EnemyRankConverter : JsonConverter<WarriorExperience>
{
    private static readonly string[] Former = ["Green", "Regular", "Veteran", "Elite"];
    public override WarriorExperience Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
    {
        var name = reader.TokenType == System.Text.Json.JsonTokenType.String ? reader.GetString() : throw new System.Text.Json.JsonException("An enemy rank must be a name.");
        if (Enum.TryParse<WarriorExperience>(name, out var rank) && Enum.IsDefined(rank) && !int.TryParse(name, out _)) return rank;
        var former = Array.IndexOf(Former, name);
        return former >= 0 ? WarriorExperience.Corporal + former : throw new System.Text.Json.JsonException($"Unknown enemy rank \"{name}\".");
    }
    public override void Write(System.Text.Json.Utf8JsonWriter writer, WarriorExperience value, System.Text.Json.JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}

/// <summary>A contract kind. Zero is left undefined so an offer saved before kinds existed can be recognised.</summary>
public enum MissionKind { Raid = 1, Defense, Patrol, TakeAndHold }

public enum PartyKind { Faction, Pirates, LocalForces }

/// <summary>A side in a contract: a tracked faction, a pirate band, or local forces. Only tracked factions hold a reputation.</summary>
public sealed record Party(PartyKind Kind, Faction? Faction, string Name)
{
    public static Party Of(Faction faction) => new(PartyKind.Faction, faction, Factions.Name(faction));
    public static Party Pirates { get; } = new(PartyKind.Pirates, null, "Pirates");
    [JsonIgnore] public string ShortName => Faction is { } faction ? Factions.Spec(faction).ShortName : Name;
    /// <summary>How a briefing refers to the party mid-sentence.</summary>
    [JsonIgnore] public string Description => Kind == PartyKind.Pirates ? "a pirate band" : Name;
    [JsonIgnore] public bool Valid => !string.IsNullOrWhiteSpace(Name) && Enum.IsDefined(Kind) && (Kind == PartyKind.Faction) == (Faction is not null)
        && (Faction is not { } faction || Enum.IsDefined(faction) && Name == Factions.Name(faction)) && (Kind != PartyKind.Pirates || Name == "Pirates");
}

/// <summary>Generated briefing terms. The opposition is exactly the force that will be fielded; rewards are fixed.
/// On a raid the employer attacks the opponent; on a defense the force holds the location for the employer; on a patrol it visits
/// PatrolLocations locations on the battlefield in order, the last being the extraction zone; on a Take and Hold it takes the
/// objective settlement from its garrison, then holds it against the reinforcement waves. Expires is the last day the mission can be
/// undertaken: the offer leaves the board once the company can no longer reach its location by then, and an accepted contract
/// keeps it as its deadline. Offers saved before expiry dates (December 8, 2026) are given one on loading.</summary>
public sealed record MissionOffer(string Id, string Name, string Briefing, string Objective, string SystemId, DateOnly Posted,
    EnemyMech[] Opposition, long Payment, int SalvagePicks, long InsuranceLimit, Party Employer, Party Opponent, MissionKind Kind,
    int PatrolLocations = 0)
{
    /// <summary>Saves before contract kinds stored only whether an offer was a raid.</summary>
    [JsonPropertyName("Raid"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? LegacyRaid { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? Expires { get; init; }
    /// <summary>Patrol points before the extraction zone.</summary>
    [JsonIgnore] public int PatrolPoints => Kind == MissionKind.Patrol ? PatrolLocations - 1 : 0;
    /// <summary>Enemy groups on a patrol, one on each leg between consecutive locations.</summary>
    [JsonIgnore] public int PatrolGroups => Kind == MissionKind.Patrol ? PatrolLocations - 1 : 0;
    /// <summary>The opposition's tonnage as challenge ratings count it: a vehicle counts half its tons (see <see cref="MissionTuning.ChallengeTons"/>).</summary>
    [JsonIgnore] public double OppositionTonnage => Opposition.Sum(item => MissionTuning.ChallengeTons(UnitCatalog.Spec(item.MechId)));
    /// <summary>Reinforcement waves on a Take and Hold, after its garrison.</summary>
    [JsonIgnore] public int ReinforcementWaves => Kind == MissionKind.TakeAndHold && Opposition.Length > 0 ? Opposition.Max(item => item.Wave ?? 0) : 0;
    /// <summary>What a briefing tells of the opposition: each part that fights apart, in order, and its tonnage. A patrol's parts are
    /// its enemy groups, a Take and Hold's its garrison and each wave, and a raid or a defense has one. Vehicles count half their tons.</summary>
    internal IEnumerable<IGrouping<string, EnemyMech>> OppositionGroups() => Opposition
        .GroupBy(item => item.Group is { } group ? $"Group {group + 1}" : item.Wave is 0 ? "Garrison" : item.Wave is { } wave ? $"Wave {wave}" : "Opposing force");
    [JsonIgnore] public IReadOnlyList<(string Name, double Tonnage)> OppositionParts => OppositionGroups()
        .Select(part => (part.Key, part.Sum(item => MissionTuning.ChallengeTons(UnitCatalog.Spec(item.MechId))))).ToArray();
    /// <summary>The opposition's tonnage as a multiple of the offer's challenge rating: half as much again on a patrol, half for the
    /// garrison and half for each wave on a Take and Hold.</summary>
    [JsonIgnore] public double ChallengeShare => Kind switch
    {
        MissionKind.Patrol => MissionTuning.PatrolTonnageMultiplier,
        MissionKind.TakeAndHold => MissionTuning.GarrisonShare + MissionTuning.WaveShare * ReinforcementWaves,
        _ => 1,
    };
    [JsonIgnore] public string KindText => Kind switch
    {
        MissionKind.Raid => "Raid", MissionKind.Defense => "Defense", MissionKind.TakeAndHold => "Take and Hold", _ => "Patrol",
    };
    /// <summary>An offer from an older save, given the kind its raid flag implied.</summary>
    internal MissionOffer Upgraded() => Kind != 0 || LegacyRaid is not { } raid ? this
        : this with { Kind = raid ? MissionKind.Raid : MissionKind.Defense, LegacyRaid = null };
}

/// <summary>How a briefing words part of an opposition's tonnage against the company's tonnage in lances.</summary>
public static class RelativeStrength
{
    // Each adjective covers the shares below its percentage and no lower one; Beyond covers the rest.
    private static readonly (int BelowPercent, string Adjective)[] Scale =
        [(50, "trivial"), (75, "easy"), (90, "manageable"), (110, "close fought"), (125, "challenging"), (150, "long shot")];
    private const string Beyond = "overwhelming";

    /// <summary>With nothing in lances, anything is overwhelming.</summary>
    public static string Adjective(double tonnage, int companyTonnage)
    {
        foreach (var (percent, adjective) in Scale)
            if (tonnage * 100 < percent * (double)companyTonnage - 1e-9) return adjective;
        return Beyond;
    }
}

/// <summary>Numbers for mission generation, recorded in docs/campaign/missions.md.</summary>
public static class MissionTuning
{
    public const int BoardSize = 10;
    /// <summary>Each day, each offer on the board is taken by another mercenary company at this chance.</summary>
    public const double DailyTakenChance = .05;
    public const int LocationJumps = 3;
    /// <summary>An offer expires this many days, rolled evenly, after the company could first reach its location.</summary>
    public const int MinExpirySlackDays = 7, MaxExpirySlackDays = 21;
    /// <summary>The spare days given to an offer saved before offers had expiry dates.</summary>
    public const int LegacyExpirySlackDays = 14;
    // Odds by MechWeightClass order.
    public static readonly int[] WeightOdds = [40, 35, 18, 7];
    /// <summary>Patrols meet lighter mechs.</summary>
    public static readonly int[] PatrolWeightOdds = [55, 30, 12, 3];
    /// <summary>Each enemy drawn for an opposition is a land combat vehicle at this chance, otherwise a BattleMech; the weight odds
    /// pick its class either way.</summary>
    public const double VehicleChance = .5;
    /// <summary>A vehicle's tons count this much toward challenge ratings, relative strength and the reward: per ton it fights at
    /// about half a BattleMech's strength.</summary>
    public const double VehicleTonnageShare = .5;
    /// <summary>A unit's tons as challenge ratings count them.</summary>
    public static double ChallengeTons(MechSpec spec) => spec.IsVehicle ? spec.Tonnage * VehicleTonnageShare : spec.Tonnage;
    /// <summary>Default opposition tonnage per full company lance at no reputation and at the reputation cap.</summary>
    public const double MinChallengeTons = 100, MaxChallengeTons = 400;
    /// <summary>The summed positive reputation, in whole points, at which the default reaches its maximum.</summary>
    public const int ChallengeReputationCap = 300;
    /// <summary>Each offer's tonnage is the default times a normal draw: σ 0.2224 puts half of all offers within ±15%.</summary>
    public const double ChallengeSpread = .2224, MinChallengeMultiplier = .5, MaxChallengeMultiplier = 1.75;
    public const double PatrolTonnageMultiplier = 1.5;
    /// <summary>Patrol locations, extraction included, for 2, 3 and 4 locations.</summary>
    public static readonly int[] PatrolLocationOdds = [25, 45, 30];
    public const int MinPatrolLocations = 2, MaxPatrolLocations = 4;
    /// <summary>A Take and Hold's garrison, and each of its reinforcement waves, is filled to this share of the challenge rating.</summary>
    public const double GarrisonShare = .5, WaveShare = .5;
    /// <summary>A Take and Hold has 1 to 3 reinforcement waves, each count equally likely.</summary>
    public const int MinWaves = 1, MaxWaves = 3;
    /// <summary>How much an enemy mech's tonnage counts toward an offer's difficulty, by its pilot's WarriorExperience order.</summary>
    public static readonly double[] RankMultiplier = [.6, .7, .8, 1, 1.25, 1.5];
    /// <summary>The rating in every skill that a rank stands for, by WarriorExperience order: what a pilot in an offer saved before
    /// enemy skills were rolled gets, and test pilots built from a rank.</summary>
    public static readonly int[] EnemySkill = [7, 6, 5, 4, 3, 2];
    /// <summary>The skill points an enemy pilot holds on average at no reputation and at the challenge reputation cap: about
    /// all-Regular (Corporal) and all-Elite (Lieutenant).</summary>
    public const double MinEnemyPoints = 12, MaxEnemyPoints = 40;
    /// <summary>An enemy pilot's points roll starts this far below the average it aims for: the extra points the roll adds, less
    /// those buying leaves unspent, come to about this many.</summary>
    public const int EnemyPointHeadStart = 4;
    public const long CBillsPerDifficulty = 4_000;
    public const double RewardVariation = .2;
    public const double MinPaymentShare = .4;
    public const long CBillsPerSalvagePick = 50_000;
    public const int MaxSalvagePicks = 12;
    public const long RewardRounding = 1_000;
    public const string RaidObjective = "Defeat the defending force.";
    public const string DefenseObjective = "Defeat the attacking force.";
    public const string PatrolObjective = "Visit each patrol point in order, then reach the extraction zone.";
    public static string TakeAndHoldObjective(int waves) =>
        $"Take the objective, then hold it against {waves} reinforcement {(waves == 1 ? "wave" : "waves")}.";
    // Employer odds: Great House, ComStar, pirates. Pirates never guard a world, so a guarding offer draws between the first two.
    public static readonly int[] EmployerOdds = [75, 10, 15];
    // Opponent odds for a Great House employer attacking (a raid or a Take and Hold): another House, local forces, ComStar.
    public static readonly int[] HouseAttackOpponentOdds = [50, 20, 10];
    // Opponent odds for a Great House employer guarding its own world (a defense or a patrol): another House, pirates.
    public static readonly int[] HouseGuardOpponentOdds = [50, 20];
    // Opponent odds for ComStar: pirates, local forces, a Great House.
    public static readonly int[] ComStarOpponentOdds = [40, 30, 30];
    // Opponent odds for pirates: local forces, the system's Great House.
    public static readonly int[] PirateOpponentOdds = [60, 40];
    /// <summary>Two Houses border each other at a location when the other holds a system this many jumps from it.</summary>
    public const int BorderJumps = 2;

    /// <summary>The unnamed pilot of the numbered enemy mech, called by rank, with a voice that follows from the number.</summary>
    public static WarriorSpec EnemyPilot(EnemyMech mech, int number) => EnemyPilot(mech.Rank, number, mech.PilotSkills);
    /// <summary>An unnamed enemy pilot of this rank: with these skills, or every skill at the rating the rank stands for.</summary>
    public static WarriorSpec EnemyPilot(WarriorExperience rank, int number, EnemySkills? skills = null)
    {
        var (gunnery, piloting, sensors, grit) = skills ?? EnemySkills.Uniform(rank);
        var voice = PilotVoices.All[Math.Abs(number) % PilotVoices.All.Length];
        var name = WarriorSkills.RankName(rank);
        return new($"enemy-pilot-{number}", $"{name} pilot", $"{name} {number}", "", voice.Gender, voice.Id, gunnery, piloting, sensors, grit);
    }
}

/// <summary>SplitMix64: its whole state is one number, so a save reproduces every later roll.</summary>
public sealed class MissionRandom(ulong state)
{
    public ulong State { get; private set; } = state;
    public ulong NextULong()
    {
        var z = State += 0x9E3779B97F4A7C15;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }
    public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));
    public int Next(int max) => (int)(NextDouble() * max);
    public int Pick(IReadOnlyList<int> odds)
    {
        var roll = Next(odds.Sum());
        for (var i = 0; i < odds.Count; i++) { if (roll < odds[i]) return i; roll -= odds[i]; }
        return odds.Count - 1;
    }
}

public static class MissionGenerator
{
    private static readonly string[] RaidKinds = ["Raid on", "Strike at", "Assault on", "Sweep of", "Ambush at", "Recon in force at"];
    private static readonly string[] DefenseKinds = ["Defense of", "Relief of", "Holding action at", "Garrison duty at", "Counterattack at"];
    private static readonly string[] PatrolKinds = ["Patrol of", "Perimeter patrol at", "Security sweep of", "Border watch at", "Picket duty at"];
    private static readonly string[] TakeAndHoldKinds = ["Take and Hold at", "Seizure of", "Securing"];
    private static readonly string[] LocalForceNames = ["{0} Planetary Guard", "{0} Militia", "Governor {1}'s Household Troops", "Duke {1}'s Retainers", "The {1} Family Guard"];
    private static readonly string[] Surnames = ["Halloran", "Vasquez", "Okonkwo", "Brandt", "Szabo", "Takeda", "Moreau", "Ivanova", "Castellan", "Whitlock"];

    /// <summary>An offer for a company with this many mechs in its lances. Its opposition is filled to a challenge tonnage set by
    /// the company's reputation and lance mechs, and the reward follows the whole opposition's difficulty. It is placed around the
    /// origin, which the company reaches after <paramref name="transitDays"/>, and expires some spare days after the company could
    /// first reach its location.</summary>
    public static MissionOffer Generate(MissionRandom random, int number, DateOnly date, string originSystemId, StarChart chart, Reputation? reputation = null,
        int mechs = ForceRoster.LanceSize, int transitDays = 0, bool backChannels = false)
    {
        reputation ??= new();
        var area = chart.WithinJumps(originSystemId, MissionTuning.LocationJumps);
        // Every contract kind is equally likely; the sides are then chosen to suit it.
        var drawn = (MissionKind)(1 + random.Next(Enum.GetValues<MissionKind>().Length));
        var (systemId, employer, opponent, kind) = new Sides(random, chart, area, reputation, backChannels && random.Next(4) == 0).Choose(drawn);
        var system = chart[systemId];
        var locations = kind == MissionKind.Patrol ? MissionTuning.MinPatrolLocations + random.Pick(MissionTuning.PatrolLocationOdds) : 0;
        var waves = kind == MissionKind.TakeAndHold ? MissionTuning.MinWaves + random.Next(MissionTuning.MaxWaves - MissionTuning.MinWaves + 1) : 0;
        var opposition = Opposition(random, kind, ChallengeTonnage(random, reputation, mechs), EnemyPoints(reputation), locations, waves);
        var budget = Difficulty(opposition) * MissionTuning.CBillsPerDifficulty
            * (1 - MissionTuning.RewardVariation + 2 * MissionTuning.RewardVariation * random.NextDouble());
        var paymentShare = MissionTuning.MinPaymentShare + (1 - MissionTuning.MinPaymentShare) * random.NextDouble();
        var salvageShare = (1 - paymentShare) * random.NextDouble();
        var insuranceShare = 1 - paymentShare - salvageShare;
        var salvagePicks = Math.Clamp((int)Math.Round(budget * salvageShare / MissionTuning.CBillsPerSalvagePick), 0, MissionTuning.MaxSalvagePicks);
        var kinds = kind switch { MissionKind.Raid => RaidKinds, MissionKind.Defense => DefenseKinds, MissionKind.TakeAndHold => TakeAndHoldKinds, _ => PatrolKinds };
        var briefing = kind switch
        {
            MissionKind.Raid => $"Placeholder briefing. {employer.Name} is hiring a force to strike {opponent.Description} on {system.Name}.",
            MissionKind.Defense => $"Placeholder briefing. {employer.Name} needs {system.Name} held against {opponent.Description}.",
            MissionKind.TakeAndHold => $"Placeholder briefing. {employer.Name} needs a settlement on {system.Name} taken from {opponent.Description}"
                + " and held against their reinforcements.",
            _ => $"Placeholder briefing. {employer.Name} needs {system.Name} patrolled: {opponent.Description} has been sighted in the area.",
        };
        var objective = kind switch
        {
            MissionKind.Raid => MissionTuning.RaidObjective, MissionKind.Defense => MissionTuning.DefenseObjective,
            MissionKind.TakeAndHold => MissionTuning.TakeAndHoldObjective(waves), _ => MissionTuning.PatrolObjective,
        };
        var name = $"{kinds[random.Next(kinds.Length)]} {system.Name}";
        // Every location lies within reach of the origin, so it always has a route.
        var travel = transitDays + chart.TravelDays(originSystemId, system.Id)!.Value;
        var slack = MissionTuning.MinExpirySlackDays + random.Next(MissionTuning.MaxExpirySlackDays - MissionTuning.MinExpirySlackDays + 1);
        return new($"offer-{number}", name, briefing + " Further details will follow.",
            objective, system.Id, date, opposition, Round(budget * paymentShare), salvagePicks, Round(budget * insuranceShare), employer, opponent,
            kind, locations) { Expires = date.AddDays(travel + slack) };
    }

    /// <summary>A patrol for a simulated deployment, rolled from the company's reputation as an offer would be.</summary>
    public static MissionOffer SimulatedPatrol(MissionRandom random, Reputation reputation, int mechs = ForceRoster.LanceSize)
    {
        var locations = MissionTuning.MinPatrolLocations + random.Pick(MissionTuning.PatrolLocationOdds);
        var opposition = Opposition(random, MissionKind.Patrol, ChallengeTonnage(random, reputation, mechs), EnemyPoints(reputation), locations, 0);
        return new("offer-1", "Simulated patrol", "A simulated patrol.", MissionTuning.PatrolObjective, StarChart.Instance.StartingSystemId,
            Campaign.StartDate, opposition, 1, 0, 0, Party.Pirates, Party.Pirates, MissionKind.Patrol, locations);
    }

    /// <summary>A Take and Hold for a simulated deployment, its garrison and waves rolled from the company's reputation as an offer's would be.</summary>
    public static MissionOffer SimulatedTakeAndHold(MissionRandom random, Reputation reputation, int mechs = ForceRoster.LanceSize)
    {
        var waves = MissionTuning.MinWaves + random.Next(MissionTuning.MaxWaves - MissionTuning.MinWaves + 1);
        var opposition = Opposition(random, MissionKind.TakeAndHold, ChallengeTonnage(random, reputation, mechs), EnemyPoints(reputation), 0, waves);
        return new("offer-1", "Simulated Take and Hold", "A simulated Take and Hold.", MissionTuning.TakeAndHoldObjective(waves),
            StarChart.Instance.StartingSystemId, Campaign.StartDate, opposition, 1, 0, 0, Party.Pirates, Party.Pirates, MissionKind.TakeAndHold);
    }

    /// <summary>A raid or a Take and Hold attacks the opponent's ground; a defense or a patrol guards the employer's.</summary>
    public static bool Attacking(MissionKind kind) => kind is MissionKind.Raid or MissionKind.TakeAndHold;

    /// <summary>Default opposition tonnage per full lance: each faction's standing counts from zero up, summed, then scaled linearly
    /// from the minimum at none to the maximum at the cap.</summary>
    public static double DefaultTonnage(Reputation reputation) =>
        MissionTuning.MinChallengeTons + (MissionTuning.MaxChallengeTons - MissionTuning.MinChallengeTons) * ChallengeLevel(reputation);

    /// <summary>How far the company's reputation has carried its challenge, 0 at none to 1 at the cap: each faction's standing
    /// counts from zero up, summed.</summary>
    public static double ChallengeLevel(Reputation reputation)
    {
        var standing = Enum.GetValues<Faction>().Sum(faction => Math.Max(0, reputation.Value(faction)));
        return Math.Min(1, standing / (double)MissionTuning.ChallengeReputationCap);
    }

    /// <summary>The skill points enemy pilots hold on average, rising with reputation as the default tonnage does.</summary>
    public static double EnemyPoints(Reputation reputation) =>
        MissionTuning.MinEnemyPoints + (MissionTuning.MaxEnemyPoints - MissionTuning.MinEnemyPoints) * ChallengeLevel(reputation);

    /// <summary>An enemy pilot's skills, made as a new MechWarrior's are: points rolled from a start <see
    /// cref="MissionTuning.EnemyPointHeadStart"/> below the average, capped at four Legendary skills, then spent on skills.</summary>
    public static EnemySkills EnemyPilotSkills(MissionRandom random, double points)
    {
        var start = Math.Max(0, (int)Math.Round(points) - MissionTuning.EnemyPointHeadStart);
        var ratings = PilotGenerator.BuySkills(random.NextDouble, PilotGenerator.RollPoints(random.NextDouble, start, 4 * WarriorSkills.Spent(WarriorSkills.Expert)));
        return new(ratings[0], ratings[1], ratings[2], ratings[3]);
    }

    /// <summary>The default for the company's mechs in lances, each a quarter of a full lance and at least one counted, times a
    /// clamped normal draw.</summary>
    public static double ChallengeTonnage(MissionRandom random, Reputation reputation, int mechs)
    {
        // Box–Muller from two uniform draws; 1 − u keeps the logarithm finite.
        var normal = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
        var multiplier = Math.Clamp(1 + normal * MissionTuning.ChallengeSpread, MissionTuning.MinChallengeMultiplier, MissionTuning.MaxChallengeMultiplier);
        return DefaultTonnage(reputation) * Math.Max(1, mechs) / ForceRoster.LanceSize * multiplier;
    }

    /// <summary>Raids and defenses fill one force to the target. A patrol takes half as much again, split evenly between its groups,
    /// each filled to its share from lighter odds. A Take and Hold fills its garrison, then each wave, to half the target. Pilot ranks
    /// roll separately.</summary>
    private static EnemyMech[] Opposition(MissionRandom random, MissionKind kind, double target, double points, int locations, int waves)
    {
        if (kind == MissionKind.TakeAndHold)
            return Enumerable.Range(0, waves + 1).SelectMany(wave => Fill(random, target * (wave == 0 ? MissionTuning.GarrisonShare : MissionTuning.WaveShare),
                MissionTuning.WeightOdds).Select(mech => EnemyMech.Piloted(mech.Id, EnemyPilotSkills(random, points), wave: wave)).ToArray()).ToArray();
        if (kind != MissionKind.Patrol)
            return Fill(random, target, MissionTuning.WeightOdds).Select(mech => EnemyMech.Piloted(mech.Id, EnemyPilotSkills(random, points))).ToArray();
        var groups = locations - 1; var share = target * MissionTuning.PatrolTonnageMultiplier / groups;
        return Enumerable.Range(0, groups).SelectMany(group => Fill(random, share, MissionTuning.PatrolWeightOdds)
            .Select(mech => EnemyMech.Piloted(mech.Id, EnemyPilotSkills(random, points), group)).ToArray()).ToArray();
    }

    /// <summary>Draws units while they fit under the target, each a combat vehicle at <see cref="MissionTuning.VehicleChance"/> and
    /// otherwise a BattleMech, of a weight class drawn by the odds; vehicles count <see cref="MissionTuning.ChallengeTons"/>. The force
    /// then ends with the unit of the kind drawn next that lands closest to the target, when that is closer than stopping short. A force
    /// always has at least one unit.</summary>
    internal static List<MechSpec> Fill(MissionRandom random, double target, IReadOnlyList<int> odds)
    {
        var units = new List<MechSpec>(); var total = 0d;
        while (true)
        {
            var pool = random.NextDouble() < MissionTuning.VehicleChance ? VehicleCatalog.All : DraftCatalog.AllMechs;
            var weight = (MechWeightClass)random.Pick(odds);
            var candidates = pool.Where(unit => unit.WeightClass == weight).ToArray();
            var drawn = candidates[random.Next(candidates.Length)];
            if (total + MissionTuning.ChallengeTons(drawn) <= target + 1e-9) { units.Add(drawn); total += MissionTuning.ChallengeTons(drawn); continue; }
            var miss = pool.Min(unit => Math.Abs(total + MissionTuning.ChallengeTons(unit) - target));
            if (units.Count == 0 || miss < target - total)
            {
                var closest = pool.Where(unit => Math.Abs(Math.Abs(total + MissionTuning.ChallengeTons(unit) - target) - miss) < 1e-9).ToArray();
                units.Add(closest[random.Next(closest.Length)]);
            }
            return units;
        }
    }

    /// <summary>Chooses who hires the force, who it fights and where, among the systems within reach.
    /// A faction that hates the force never hires it.</summary>
    private sealed class Sides(MissionRandom random, StarChart chart, IReadOnlyList<string> area, Reputation reputation, bool backChannels = false)
    {
        private bool Hires(Faction faction) => backChannels || !reputation.Hates(faction);
        private Faction? House(string id) => chart[id].Faction is { } faction && Factions.Spec(faction).GreatHouse ? faction : null;
        private IEnumerable<string> HeldBy(Faction faction) => area.Where(id => chart[id].Faction == faction);
        /// <summary>Great Houses other than the given one holding a system within the border distance of a location.</summary>
        private Faction[] Neighbors(string id, Faction except) => chart.WithinJumps(id, MissionTuning.BorderJumps)
            .Select(House).OfType<Faction>().Where(house => house != except).Distinct().Order().ToArray();
        private T Pick<T>(IReadOnlyList<T> items) => items[random.Next(items.Count)];
        private static MissionKind Counterpart(MissionKind kind) => kind switch
        {
            MissionKind.Raid => MissionKind.Defense, MissionKind.Defense => MissionKind.Raid,
            MissionKind.TakeAndHold => MissionKind.Patrol, _ => MissionKind.TakeAndHold,
        };

        /// <summary>Sides that suit the drawn kind. When no employer can offer an attack, or a guard, within reach, the other kind of
        /// job is offered instead: Raid and Defense stand in for each other, as do Take and Hold and Patrol.</summary>
        public (string SystemId, Party Employer, Party Opponent, MissionKind Kind) Choose(MissionKind kind)
        {
            var attacking = Attacking(kind);
            var found = Employ(attacking) is { } own ? (own, attacking) : Employ(!attacking) is { } other ? (other, !attacking) : Fallback();
            var (sides, attack) = found;
            return (sides.SystemId, sides.Employer, sides.Opponent, attack == attacking ? kind : Counterpart(kind));
        }

        /// <summary>An employer drawn by the employer odds; pirates never guard a world.</summary>
        private (string SystemId, Party Employer, Party Opponent)? Employ(bool attacking) =>
            random.Pick(attacking ? MissionTuning.EmployerOdds : MissionTuning.EmployerOdds[..2]) switch
            {
                0 => ForHouse(attacking),
                1 => ForComStar(),
                _ => ForPirates(),
            };

        private (string, Party, Party)? ForHouse(bool attacking)
        {
            var houses = Factions.GreatHouses.Where(house => Hires(house) && HeldBy(house).Any()).ToArray();
            if (houses.Length == 0) return null;
            var employer = Pick(houses);
            var home = HeldBy(employer).ToArray();
            if (attacking)
            {
                // A rival's bordering world, local forces away from home, or failing those a ComStar presence on a home world.
                var opponent = random.Pick(MissionTuning.HouseAttackOpponentOdds);
                if (opponent == 0)
                {
                    var targets = area.Where(id => House(id) is { } owner && owner != employer
                        && chart.WithinJumps(id, MissionTuning.BorderJumps).Any(near => chart[near].Faction == employer)).ToArray();
                    if (targets.Length > 0) { var target = Pick(targets); return (target, Party.Of(employer), Party.Of(House(target)!.Value)); }
                }
                if (opponent <= 1)
                {
                    var foreign = area.Where(id => chart[id].Faction != employer).ToArray();
                    if (foreign.Length > 0) { var place = Pick(foreign); return (place, Party.Of(employer), LocalForces(place)); }
                }
                return (Pick(home), Party.Of(employer), Party.Of(Faction.ComStar));
            }
            if (random.Pick(MissionTuning.HouseGuardOpponentOdds) == 0)
            {
                var fronts = home.Where(id => Neighbors(id, employer).Length > 0).ToArray();
                if (fronts.Length > 0) { var front = Pick(fronts); return (front, Party.Of(employer), Party.Of(Pick(Neighbors(front, employer)))); }
            }
            return (Pick(home), Party.Of(employer), Party.Pirates);
        }

        /// <summary>ComStar attacks and guards with the same sides.</summary>
        private (string, Party, Party)? ForComStar()
        {
            if (!Hires(Faction.ComStar)) return null;
            var held = area.Where(id => chart[id].Owner is not null).ToArray();
            if (held.Length == 0) return null;
            var place = Pick(held);
            switch (random.Pick(MissionTuning.ComStarOpponentOdds))
            {
                case 1: return (place, Party.Of(Faction.ComStar), LocalForces(place));
                case 2:
                    var houses = House(place) is { } owner ? new[] { owner } : Neighbors(place, Faction.ComStar);
                    if (houses.Length > 0) return (place, Party.Of(Faction.ComStar), Party.Of(Pick(houses)));
                    break;
            }
            return (place, Party.Of(Faction.ComStar), Party.Pirates);
        }

        private (string, Party, Party)? ForPirates()
        {
            var targets = area.Where(id => House(id) is not null).ToArray();
            if (targets.Length == 0) return null;
            var target = Pick(targets);
            return (target, Party.Pirates, random.Pick(MissionTuning.PirateOpponentOdds) == 0 ? LocalForces(target) : Party.Of(House(target)!.Value));
        }

        /// <summary>Nothing suitable within reach: the location's owner guards it against pirates, or pirates attack local forces.</summary>
        private ((string SystemId, Party Employer, Party Opponent), bool Attacking) Fallback()
        {
            var place = Pick(area);
            return chart[place].Faction is { } owner && Hires(owner) ? ((place, Party.Of(owner), Party.Pirates), false)
                : ((place, Party.Pirates, LocalForces(place)), true);
        }

        private Party LocalForces(string id) =>
            new(PartyKind.LocalForces, null, string.Format(Pick(LocalForceNames), chart[id].Name, Pick(Surnames)));
    }

    /// <summary>Enemy tonnage, vehicles at half their tons, each unit weighted by its pilot's rank.</summary>
    public static double Difficulty(IEnumerable<EnemyMech> opposition) =>
        opposition.Sum(item => MissionTuning.ChallengeTons(UnitCatalog.Spec(item.MechId)) * MissionTuning.RankMultiplier[(int)item.Rank]);

    private static long Round(double value) => (long)Math.Round(value / MissionTuning.RewardRounding) * MissionTuning.RewardRounding;
}

/// <summary>Lances is the company's lance count when above one; offers are generated for it. Negotiations are those open or
/// walked away from; NegotiationRandomState rolls their reviews, and saves made before negotiation lack both.</summary>
public sealed record MissionSnapshot(MissionOffer[] Offers, MissionOffer? Current, DateOnly? Deadline, string[] SeenMissionIds,
    int NextOfferNumber, ulong RandomState, int? Lances = null, NegotiationSnapshot[]? Negotiations = null, ulong? NegotiationRandomState = null);

/// <summary>The offer board, browsing history, and single accepted mission, without scene dependencies.
/// Offers are kept oldest first.</summary>
public sealed class MissionBoard
{
    private readonly List<MissionOffer> _available = [];
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    private readonly StarChart _chart;
    private MissionRandom _random;
    /// <summary>Rolls the employer's reviews apart from offer generation, so negotiating never changes which offers are posted.</summary>
    private MissionRandom _negotiationRandom;
    /// <summary>Negotiations that are open or were walked away from, by offer id. An offer missing here has not been negotiated.</summary>
    private readonly Dictionary<string, Negotiation> _negotiations = new(StringComparer.Ordinal);
    private const ulong NegotiationSeedMix = 0xD1B54A32D192ED03;
    private int _nextOfferNumber = 1;
    public IReadOnlyList<MissionOffer> Available => _available.AsReadOnly();
    public MissionOffer? Current { get; private set; }
    public DateOnly? Deadline { get; private set; }
    public string? SelectedMissionId => Current?.Id;
    public bool HasUnseenOffers => _available.Any(item => !_seen.Contains(item.Id));
    /// <summary>The company's lances. Offers scale with the mechs in them when each is posted, not with this count.</summary>
    public int Lances { get; }

    private MissionBoard(ulong seed, StarChart chart, int lances, ulong? negotiationState = null)
    {
        _random = new(seed); _negotiationRandom = new(negotiationState ?? seed ^ NegotiationSeedMix); _chart = chart; Lances = lances;
    }

    /// <summary>A full board for a company of this many lances holding this many mechs; the mechs default to full lances. The
    /// company reaches the origin after <paramref name="transitDays"/>.</summary>
    public static MissionBoard Create(ulong seed, DateOnly date, string originSystemId, Reputation reputation, StarChart? chart = null, int lances = 1,
        int? mechs = null, int transitDays = 0)
    {
        if (lances is < 1 or > ForceRoster.MaxLances) throw new ArgumentOutOfRangeException(nameof(lances));
        var board = new MissionBoard(seed, chart ?? StarChart.Instance, lances);
        board.Refill(date, originSystemId, reputation, mechs ?? lances * ForceRoster.LanceSize, transitDays);
        return board;
    }

    /// <summary>Whether the company, reaching the origin after <paramref name="transitDays"/>, can still reach an offer's location
    /// by its expiry date.</summary>
    public bool InReach(MissionOffer offer, DateOnly date, string originSystemId, int transitDays) =>
        offer.Expires is { } expires && _chart.TravelDays(originSystemId, offer.SystemId) is { } days && date.AddDays(transitDays + days) <= expires;

    public MissionOffer? Find(string id) => Current?.Id == id ? Current : _available.SingleOrDefault(item => item.Id == id);

    /// <summary>The negotiation over an available offer: the one under way, or a fresh one with the offer's own terms and patience
    /// from today's reputation. A fresh one is kept only once a proposal is made or the leader walks away.</summary>
    public Negotiation NegotiationFor(string id, Reputation reputation)
    {
        if (_negotiations.TryGetValue(id, out var negotiation)) return negotiation;
        var offer = _available.SingleOrDefault(item => item.Id == id) ?? throw new ArgumentException("The mission is not available.", nameof(id));
        return new(offer, reputation);
    }

    /// <summary>Negotiations with at least one proposal made, not yet accepted or walked away from.</summary>
    public IReadOnlyList<Negotiation> OpenNegotiations => _available.Where(offer => _negotiations.TryGetValue(offer.Id, out var item) && item.Open)
        .Select(offer => _negotiations[offer.Id]).ToArray();

    /// <summary>Whether the leader walked away from an offer, which can then no longer be accepted.</summary>
    public bool WalkedAway(string id) => _negotiations.TryGetValue(id, out var negotiation) && negotiation.Closed;

    /// <summary>The leader proposes terms for an available offer, and the employer reviews them. No offer can be negotiated while a
    /// mission is held.</summary>
    public NegotiationResult Propose(string id, ContractTerms terms, Reputation reputation, bool lastWord = false, bool counteroffer = false)
    {
        if (Current is not null) throw new InvalidOperationException("Abandon the current mission before negotiating another.");
        var negotiation = NegotiationFor(id, reputation);
        if (negotiation.Refusal(terms, lastWord) is { } reason) throw new InvalidOperationException(reason);
        var result = negotiation.Review(terms, _negotiationRandom.NextDouble(), lastWord, counteroffer);
        _negotiations[id] = negotiation;
        return result;
    }

    /// <summary>The offer stays on the board, but can no longer be negotiated or accepted.</summary>
    public void WalkAway(string id, Reputation reputation)
    {
        if (Current is not null) throw new InvalidOperationException("Abandon the current mission before negotiating another.");
        var negotiation = NegotiationFor(id, reputation);
        negotiation.WalkAway();
        _negotiations[id] = negotiation;
    }

    /// <summary>Every open negotiation ends as if the leader walked away, except the one named.</summary>
    private void EndOpenNegotiations(string? except = null)
    {
        foreach (var negotiation in OpenNegotiations) if (negotiation.Offer.Id != except) negotiation.WalkAway();
    }

    /// <summary>The state of the board's offer rolls, which a board made afresh can continue from.</summary>
    internal ulong RandomState => _random.State;

    /// <summary>Each day each offer may be taken by another company, and offers whose location the company can no longer reach by
    /// their expiry date leave; the board is then refilled for the mechs now in lances. The accepted mission is not on the board.</summary>
    internal void AdvanceDay(DateOnly date, string originSystemId, Reputation reputation, int mechs, int transitDays = 0, bool coolingOff = false, bool backChannels = false)
    {
        var keep = coolingOff ? OpenNegotiations.FirstOrDefault(item => !item.Carried && InReach(item.Offer, date, originSystemId, transitDays)) : null;
        if (keep is not null) keep.Carried = true;
        EndOpenNegotiations(keep?.Offer.Id);
        // Every offer rolls, whether or not it is also out of reach, so a save repeats the same rolls.
        var taken = _available.Select(_ => _random.NextDouble() < MissionTuning.DailyTakenChance).ToArray();
        foreach (var (offer, gone) in _available.Zip(taken).ToArray())
        {
            if (offer.Id == keep?.Offer.Id || !gone && InReach(offer, date, originSystemId, transitDays)) continue;
            _seen.Remove(offer.Id);
            _negotiations.Remove(offer.Id);
            _available.Remove(offer);
        }
        Refill(date, originSystemId, reputation, mechs, transitDays, backChannels);
    }

    private void Refill(DateOnly date, string originSystemId, Reputation reputation, int mechs, int transitDays, bool backChannels = false)
    {
        while (_available.Count < MissionTuning.BoardSize)
            _available.Add(MissionGenerator.Generate(_random, _nextOfferNumber++, date, originSystemId, _chart, reputation, mechs, transitDays, backChannels));
    }

    public void MarkOffersSeen()
    {
        foreach (var offer in _available) _seen.Add(offer.Id);
    }

    /// <summary>The accepted offer leaves the board on its standing terms, its expiry date its deadline; its place is filled on the
    /// next day. Every other open negotiation ends as if the leader walked away.</summary>
    public void Accept(string id)
    {
        if (Current is not null) throw new InvalidOperationException("Abandon the current mission before accepting another.");
        var offer = _available.SingleOrDefault(item => item.Id == id) ?? throw new ArgumentException("The mission is not available.", nameof(id));
        if (WalkedAway(id)) throw new InvalidOperationException("Negotiations over this offer have been broken off.");
        var deadline = offer.Expires ?? throw new InvalidOperationException("The offer has no expiry date.");
        var standing = _negotiations.Remove(id, out var negotiation) ? negotiation.Standing : ContractTerms.Of(offer);
        EndOpenNegotiations();
        _available.Remove(offer);
        _seen.Add(id);
        Current = standing.ApplyTo(offer); Deadline = deadline;
    }

    /// <summary>An abandoned mission is gone for good.</summary>
    public void Abandon()
    {
        if (Current is null) throw new InvalidOperationException("There is no current mission to abandon.");
        _seen.Remove(Current.Id);
        Current = null; Deadline = null;
    }

    /// <summary>A settled mission is finished; it cannot be settled again.</summary>
    public void Complete()
    {
        if (Current is null) throw new InvalidOperationException("There is no current mission to complete.");
        _seen.Remove(Current.Id);
        Current = null; Deadline = null;
    }

    public MissionSnapshot Snapshot() => new(_available.ToArray(), Current, Deadline,
        _seen.Order(StringComparer.Ordinal).ToArray(), _nextOfferNumber, _random.State, Lances > 1 ? Lances : null,
        _negotiations.Count == 0 ? null : _available.Where(offer => _negotiations.ContainsKey(offer.Id)).Select(offer => _negotiations[offer.Id].Snapshot()).ToArray(),
        _negotiationRandom.State);

    /// <summary>A saved board. Offers saved before expiry dates expire <see cref="MissionTuning.LegacyExpirySlackDays"/> after the
    /// company, reaching the origin after <paramref name="transitDays"/>, could first reach them, and an accepted one on its deadline;
    /// with no origin given they stay undated.</summary>
    public static MissionBoard Restore(MissionSnapshot snapshot, DateOnly date, StarChart? chart = null, string? originSystemId = null, int transitDays = 0)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Lances is < 2 or > ForceRoster.MaxLances) throw new ArgumentException("The mission save contains invalid state.", nameof(snapshot));
        var board = new MissionBoard(snapshot.RandomState, chart ?? StarChart.Instance, snapshot.Lances ?? 1,
            snapshot.NegotiationRandomState ?? snapshot.RandomState ^ NegotiationSeedMix);
        // A missing offer stays null here and fails validation below.
        var offers = (snapshot.Offers ?? []).Select(item => item?.Upgraded()!).Select(item => item is { Expires: null } && originSystemId is not null
            ? item with { Expires = date.AddDays(transitDays + (board._chart.TravelDays(originSystemId, item.SystemId) ?? 0) + MissionTuning.LegacyExpirySlackDays) }
            : item).ToArray();
        var current = snapshot.Current?.Upgraded();
        if (current is { Expires: null } && snapshot.Deadline is { } due) current = current with { Expires = due };
        var all = current is null ? offers : offers.Append(current).ToArray();
        if (snapshot.Offers is null || offers.Length > MissionTuning.BoardSize
            || offers.Any(item => !board.Valid(item, date, snapshot.NextOfferNumber, false))
            || current is not null && !board.Valid(current, date, snapshot.NextOfferNumber, true)
            || all.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != all.Length
            || offers.Zip(offers.Skip(1)).Any(pair => pair.Second.Posted < pair.First.Posted)
            || (current is null) != (snapshot.Deadline is null)
            || snapshot.Deadline is { } deadline && deadline < current!.Posted
            || snapshot.SeenMissionIds is null
            || snapshot.SeenMissionIds.Any(id => id is null || !all.Any(item => item.Id == id))
            || snapshot.SeenMissionIds.Distinct(StringComparer.Ordinal).Count() != snapshot.SeenMissionIds.Length
            || current is not null && !snapshot.SeenMissionIds.Contains(current.Id, StringComparer.Ordinal))
            throw new ArgumentException("The mission save contains invalid state.", nameof(snapshot));
        foreach (var save in snapshot.Negotiations ?? [])
        {
            var offer = save is null ? null : offers.SingleOrDefault(item => item.Id == save.OfferId);
            var negotiation = offer is null ? null : Negotiation.Restore(offer, save);
            if (negotiation is null || !board._negotiations.TryAdd(offer!.Id, negotiation) || current is not null && negotiation.Open)
                throw new ArgumentException("The mission save contains invalid state.", nameof(snapshot));
        }
        board._available.AddRange(offers);
        board.Current = current; board.Deadline = snapshot.Deadline;
        board._seen.UnionWith(snapshot.SeenMissionIds);
        board._nextOfferNumber = snapshot.NextOfferNumber;
        return board;
    }

    /// <summary>An accepted mission holds its negotiated terms, which may lie beyond what generation posts.</summary>
    private bool Valid(MissionOffer? offer, DateOnly date, int nextOfferNumber, bool accepted) => offer is not null
        && offer.Id is not null && offer.Id.StartsWith("offer-", StringComparison.Ordinal)
        && int.TryParse(offer.Id["offer-".Length..], out var number) && number >= 1 && number < nextOfferNumber
        && !string.IsNullOrWhiteSpace(offer.Name) && !string.IsNullOrWhiteSpace(offer.Briefing) && !string.IsNullOrWhiteSpace(offer.Objective)
        && offer.SystemId is not null && _chart.Contains(offer.SystemId) && offer.Posted <= date && !(offer.Expires < offer.Posted)
        && Enum.IsDefined(offer.Kind) && offer.LegacyRaid is null
        && offer.Opposition is { Length: > 0 } && offer.Opposition.All(item => item is not null && Enum.IsDefined(item.Rank)
            && (item.Skills is null || item.Skills.Valid && item.Skills.Rank == item.Rank)
            && UnitCatalog.Exists(item.MechId))
        && (offer.Kind == MissionKind.Patrol
            ? offer.PatrolLocations is >= MissionTuning.MinPatrolLocations and <= MissionTuning.MaxPatrolLocations
                && offer.Opposition.All(item => item.Group is { } group && group >= 0 && group < offer.PatrolGroups)
                && Enumerable.Range(0, offer.PatrolGroups).All(group => offer.Opposition.Any(item => item.Group == group))
                && offer.Opposition.All(item => item.Wave is null)
            : offer.Kind == MissionKind.TakeAndHold
            ? offer.PatrolLocations == 0 && offer.Opposition.All(item => item.Group is null && item.Wave is >= 0 and <= MissionTuning.MaxWaves)
                && offer.ReinforcementWaves >= MissionTuning.MinWaves
                && Enumerable.Range(0, offer.ReinforcementWaves + 1).All(wave => offer.Opposition.Any(item => item.Wave == wave))
            : offer.PatrolLocations == 0 && offer.Opposition.All(item => item.Group is null && item.Wave is null))
        && (accepted ? ContractTerms.Of(offer).Valid
            : offer.Payment > 0 && offer.SalvagePicks is >= 0 and <= MissionTuning.MaxSalvagePicks && offer.InsuranceLimit >= 0)
        && offer.Employer is { Valid: true, Kind: not PartyKind.LocalForces } && offer.Opponent is { Valid: true } && offer.Employer != offer.Opponent;
}
