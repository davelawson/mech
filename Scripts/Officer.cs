using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Mech;

public enum OfficerPost { Weapons, Maintenance, Systems, Medical, Negotiator, Training, Quartermaster }

/// <summary>A non-deployable specialist. Expertise determines rank and pay. Systems expertise is captured when the company deploys.</summary>
public sealed record Officer(string Id, string Name, string Portrait, OfficerPost Post, ImmutableArray<string> Expertise)
{
    [JsonIgnore] public string Title => Post is OfficerPost.Negotiator or OfficerPost.Quartermaster ? Post.ToString() : $"{Post} Officer";
    private const int MaxSkills = 5;
    private string GradeName => Post switch
    {
        OfficerPost.Negotiator => "Contract",
        OfficerPost.Quartermaster => "Logistics",
        _ => Post.ToString()
    };
    [JsonIgnore] public string Rank => Expertise.Length switch
    {
        1 => $"{GradeName} Specialist 3rd Class",
        2 => $"{GradeName} Specialist 2nd Class",
        3 => $"{GradeName} Specialist 1st Class",
        4 => $"Senior {GradeName} Specialist",
        5 => $"Master {GradeName} Specialist",
        _ => throw new InvalidOperationException("Invalid officer skill count.")
    };
    [JsonIgnore] public long Salary => Expertise.Length switch
    {
        1 => 12_000, 2 => 46_000, 3 => 84_000, 4 => 126_000, 5 => 172_000,
        _ => throw new InvalidOperationException("Invalid officer skill count.")
    };

    internal static Officer Generate(Random random, PilotsInUse inUse, OfficerPost post)
    {
        var (name, portrait, _) = PilotGenerator.Identity(random, inUse, PilotData.Instance);
        string id;
        do id = $"officer-{random.NextInt64():x16}"; while (inUse.HasId(id));
        var skills = Pool(post).ToArray();
        random.Shuffle(skills);
        var officer = new Officer(id, name, portrait, post, [.. skills.OrderByDescending(Implemented).Take(random.Next(1, MaxSkills + 1))]);
        inUse.Add(officer);
        return officer;
    }

    internal static bool Valid(Officer? item) => item is not null && !string.IsNullOrWhiteSpace(item.Id)
        && !string.IsNullOrWhiteSpace(item.Name) && PilotData.Instance.HasPortrait(item.Portrait) && Enum.IsDefined(item.Post)
        && !item.Expertise.IsDefaultOrEmpty && item.Expertise.Length <= MaxSkills
        && item.Expertise.Distinct().Count() == item.Expertise.Length && item.Expertise.All(Pool(item.Post).Contains);

    /// <summary>Older hires and candidates could have renamed or retired skills. Preserve their valid skills and pay,
    /// replacing only retired names, in a stable order. Unknown or duplicate skills still fail save validation.</summary>
    internal static Officer Restore(Officer? saved)
    {
        if (saved is { Post: OfficerPost.Maintenance } && !saved.Expertise.IsDefaultOrEmpty && saved.Expertise.Contains("Salvage Appraisal"))
            saved = saved with { Expertise = saved.Expertise.Replace("Salvage Appraisal", "Battlefield Appraisal") };
        if (saved is { Post: OfficerPost.Weapons } && !saved.Expertise.IsDefaultOrEmpty)
            saved = saved with { Expertise = [.. saved.Expertise.Select(skill => skill switch
            {
                "Electronic Warfare" => "EMP Blast",
                "Machine Gun Specialist" => "Explosive Rounds",
                "Ammo Discipline" => "Ammo Conservation",
                "Snap Shooting" => "Snap Shot",
                _ => skill
            })] };
        if (saved is { Post: OfficerPost.Systems } && !saved.Expertise.IsDefaultOrEmpty && saved.Expertise.Length <= MaxSkills
            && saved.Expertise.Distinct().Count() == saved.Expertise.Length)
        {
            // Reserve the renamed skill before filling any retired slots.
            if (saved.Expertise.Contains("Cold Start"))
                saved = saved with { Expertise = saved.Expertise.Replace("Cold Start", SystemsSkills.Restart) };
            static bool Retired(string skill) => skill is "Thermal Reservoirs" or "Emergency Coolant" or "Silent Running"
                or "Predictive Tracking" or "Passive Sensors" or "Redundant Wiring" or "Gyroscopic Stabilization"
                or "Jump Jet Control" or "Engine Governor" or "Reactive Armour";
            if (saved.Expertise.Any(Retired))
            {
                var available = new Queue<string>(Pool(saved.Post).Except(saved.Expertise));
                saved = saved with { Expertise = [.. saved.Expertise.Select(skill => Retired(skill) ? available.Dequeue() : skill)] };
            }
        }
        return Valid(saved) ? saved! : throw new ArgumentException("Invalid officer.");
    }

    internal static bool Implemented(string skill) => Benefit(skill) != Specialty.None || Pool(OfficerPost.Systems).Contains(skill);

    internal static Specialty Benefit(string skill) => skill switch
    {
        "Laser Optics" => Specialty.LaserOptics,
        "Beam Stabilization" => Specialty.BeamStabilization,
        "LRM Specialist" => Specialty.Lrm,
        "SRM Guidance" => Specialty.Srm,
        "Ballistics Specialist" => Specialty.Ballistics,
        "Walking Fire" => Specialty.WalkingFire,
        "Capacitor Banks" => Specialty.Capacitor,
        "EMP Blast" => Specialty.EmpBlast,
        "Incendiary Compounds" => Specialty.Incendiary,
        "Explosive Rounds" => Specialty.ExplosiveRounds,
        "Concentrated Fire" => Specialty.ConcentratedFire,
        "Snap Shot" => Specialty.Snap,
        "Assembly Line" => Specialty.Assembly,
        "Battlefield Appraisal" => Specialty.Appraisal,
        "Component Recovery" => Specialty.Recovery,
        "Preventative Maintenance" => Specialty.Preventative,
        "Salvage Bundling" => Specialty.Bundling,
        "Trauma Surgery" => Specialty.Trauma,
        "Ejection Specialist" => Specialty.Ejection,
        "Rehabilitation" => Specialty.Rehab,
        "Combat Medicine" => Specialty.Medicine,
        "Psychological Conditioning" => Specialty.Conditioning,
        "Survivor's Grit" => Specialty.Grit,
        "Convalescent Training" => Specialty.Convalescent,
        "Read the Room" => Specialty.ReadRoom,
        "Last Word" => Specialty.LastWord,
        "Counteroffer" => Specialty.Counteroffer,
        "Intelligence Network" => Specialty.Intel,
        "Classroom Instruction" => Specialty.Classroom,
        "Learning from Failure" => Specialty.Failures,
        "Cross-Training" => Specialty.CrossTraining,
        "School of Hard Knocks" => Specialty.HardKnocks,
        "Veteran Network" => Specialty.Veteran,
        "Wholesale Agreements" => Specialty.Wholesale,
        "Speculator" => Specialty.Speculator,
        "Fire for Effect" => Specialty.Salvos,
        "Wreck Reclamation" => Specialty.Wrecks,
        "Back Channels" => Specialty.BackChannels,
        "Cooling-Off Period" => Specialty.CoolingOff,
        "Buddy System" => Specialty.Buddy,
        "Rescue Coordinator" => Specialty.Rescue,
        "Ammo Conservation" => Specialty.Conservation,
        "Chassis Familiarity" => Specialty.Familiarity,
        "Lance Cohesion" => Specialty.Cohesion,
        "Mentorship" => Specialty.Mentor,
        _ => Specialty.None
    };

    internal static ImmutableArray<string> Pool(OfficerPost post) => post switch
    {
        OfficerPost.Weapons =>
        [
            "Laser Optics", "Beam Stabilization", "LRM Specialist", "SRM Guidance",
            "Ballistics Specialist", "Walking Fire", "Fire for Effect", "Capacitor Banks",
            "EMP Blast", "Incendiary Compounds", "Explosive Rounds", "Ammo Conservation",
            "Concentrated Fire", "Snap Shot", "Weapons Integration",
        ],
        OfficerPost.Maintenance =>
        [
            "Battlefield Recovery", "Wreck Reclamation", "Cannibalization", "Field Repairs",
            "Parallel Maintenance", "Assembly Line", "Battlefield Appraisal", "Component Recovery",
            "Jury-Rigging", "Mobile Workshop", "Preventative Maintenance", "Parts Broker",
            "Salvage Bundling", "Modular Refits", "Scrapyard Engineer",
        ],
        OfficerPost.Systems => [SystemsSkills.Cooling, SystemsSkills.Restart, SystemsSkills.Fusion, SystemsSkills.Braking, SystemsSkills.Isolation],
        OfficerPost.Medical =>
        [
            "Trauma Surgery", "Ejection Specialist", "Intensive Care", "Rehabilitation",
            "Combat Medicine", "Flight Surgeon", "Psychological Conditioning", "Crisis Intervention",
            "Buddy System", "Survivor's Grit", "Rescue Coordinator", "Convalescent Training",
            "Medical Exchange", "Second Chance",
        ],
        OfficerPost.Negotiator =>
        [
            "Read the Room", "Counteroffer", "Last Word", "Cooling-Off Period",
            "Right of First Refusal", "Advance Payment", "Salvage Futures", "Salvage Buyout",
            "Recovery Rights", "Damage Waiver", "Intelligence Network", "Discretion",
            "Goodwill Ambassador", "Back Channels", "Retainer", "Performance Clauses",
            "Extraction Clause", "Procurement Contracts",
        ],
        OfficerPost.Training =>
        [
            "Mentorship", "Classroom Instruction", "Simulator Access", "Specialized Curriculum",
            "After-Action Review", "Learning from Failure", "Cross-Training", "Chassis Familiarity",
            "Lance Cohesion", "Talent Scout", "Headhunter", "Raw Potential",
            "Veteran Network", "Cadet Program", "Field Promotion", "School of Hard Knocks",
        ],
        OfficerPost.Quartermaster =>
        [
            "Wholesale Agreements", "Consignment Sales", "Emergency Credit", "Speculator",
            "Surplus Dealer", "Warehouse Network",
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(post))
    };
}

/// <summary>Company bonuses fixed at deployment. The default value gives no benefits.</summary>
internal readonly record struct SystemsSkills(bool Thermodynamics, bool HotStart, bool SensorFusion, bool JumpBraking, bool DamageIsolation)
{
    internal const string Cooling = "Thermodynamics", Restart = "Hot Start", Fusion = "Sensor Fusion",
        Braking = "Jump Braking", Isolation = "Damage Isolation";

    internal static SystemsSkills From(ForceRoster roster)
    {
        if (roster.Incumbent(OfficerPost.Systems) is not { } officer) return default;
        var skills = officer.Expertise;
        return new(skills.Contains(Cooling), skills.Contains(Restart), skills.Contains(Fusion), skills.Contains(Braking), skills.Contains(Isolation));
    }
}

/// <summary>Active non-Systems bonuses. Saves keep skill names. Combat takes a value copy at deployment.</summary>
[Flags]
internal enum Specialty : ulong
{
    None = 0,
    LaserOptics = 1UL << 0,
    BeamStabilization = 1UL << 1,
    Lrm = 1UL << 2,
    Srm = 1UL << 3,
    Ballistics = 1UL << 4,
    WalkingFire = 1UL << 5,
    Capacitor = 1UL << 6,
    EmpBlast = 1UL << 7,
    Incendiary = 1UL << 8,
    ExplosiveRounds = 1UL << 9,
    ConcentratedFire = 1UL << 10,
    Snap = 1UL << 11,
    Assembly = 1UL << 12,
    Appraisal = 1UL << 13,
    Recovery = 1UL << 14,
    Preventative = 1UL << 15,
    Bundling = 1UL << 16,
    Trauma = 1UL << 17,
    Ejection = 1UL << 18,
    Rehab = 1UL << 19,
    Medicine = 1UL << 20,
    Conditioning = 1UL << 21,
    Grit = 1UL << 22,
    Convalescent = 1UL << 23,
    ReadRoom = 1UL << 24,
    LastWord = 1UL << 25,
    Counteroffer = 1UL << 26,
    Intel = 1UL << 27,
    Classroom = 1UL << 28,
    Failures = 1UL << 29,
    CrossTraining = 1UL << 30,
    HardKnocks = 1UL << 31,
    Veteran = 1UL << 32,
    Wholesale = 1UL << 33,
    Speculator = 1UL << 34,
    Salvos = 1UL << 35,
    Wrecks = 1UL << 36,
    BackChannels = 1UL << 37,
    CoolingOff = 1UL << 38,
    Buddy = 1UL << 39,
    Rescue = 1UL << 40,
    Conservation = 1UL << 41,
    Familiarity = 1UL << 42,
    Cohesion = 1UL << 43,
    Mentor = 1UL << 44,
}
