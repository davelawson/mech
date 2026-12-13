using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Mech;

public enum OfficerPost { Weapons, Maintenance, Systems, Medical, Negotiator, Training, Quartermaster }

/// <summary>A non-deployable specialist. Expertise determines rank and pay. Systems expertise is captured when the company deploys.</summary>
public sealed record Officer(string Id, string Name, string Portrait, OfficerPost Post, ImmutableArray<string> Expertise)
{
    [JsonIgnore] public string Title => Post is OfficerPost.Negotiator or OfficerPost.Quartermaster ? Post.ToString() : $"{Post} Officer";
    private const int MaxSkills = 5;
    private string Specialty => Post switch
    {
        OfficerPost.Negotiator => "Contract",
        OfficerPost.Quartermaster => "Logistics",
        _ => Post.ToString()
    };
    [JsonIgnore] public string Rank => Expertise.Length switch
    {
        1 => $"{Specialty} Specialist 3rd Class",
        2 => $"{Specialty} Specialist 2nd Class",
        3 => $"{Specialty} Specialist 1st Class",
        4 => $"Senior {Specialty} Specialist",
        5 => $"Master {Specialty} Specialist",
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
        var officer = new Officer(id, name, portrait, post, [.. skills.Take(random.Next(1, MaxSkills + 1))]);
        inUse.Add(officer);
        return officer;
    }

    internal static bool Valid(Officer? item) => item is not null && !string.IsNullOrWhiteSpace(item.Id)
        && !string.IsNullOrWhiteSpace(item.Name) && PilotData.Instance.HasPortrait(item.Portrait) && Enum.IsDefined(item.Post)
        && !item.Expertise.IsDefaultOrEmpty && item.Expertise.Length <= MaxSkills
        && item.Expertise.Distinct().Count() == item.Expertise.Length && item.Expertise.All(Pool(item.Post).Contains);

    /// <summary>Older Systems hires and candidates could have prototype skills. Preserve their valid skills and pay,
    /// replacing only retired names, in a stable order. Unknown or duplicate skills still fail save validation.</summary>
    internal static Officer Restore(Officer? saved)
    {
        if (saved is { Post: OfficerPost.Systems } && !saved.Expertise.IsDefaultOrEmpty && saved.Expertise.Length <= MaxSkills
            && saved.Expertise.Distinct().Count() == saved.Expertise.Length)
        {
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

    internal static ImmutableArray<string> Pool(OfficerPost post) => post switch
    {
        OfficerPost.Weapons =>
        [
            "Laser Optics", "Beam Stabilization", "LRM Specialist", "SRM Guidance",
            "Ballistics Specialist", "Walking Fire", "Fire for Effect", "Capacitor Banks",
            "Electronic Warfare", "Incendiary Compounds", "Machine Gun Specialist", "Ammo Discipline",
            "Concentrated Fire", "Snap Shooting", "Weapons Integration",
        ],
        OfficerPost.Maintenance =>
        [
            "Battlefield Recovery", "Wreck Reclamation", "Cannibalization", "Field Repairs",
            "Parallel Maintenance", "Assembly Line", "Salvage Appraisal", "Component Recovery",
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
internal readonly record struct SystemsSkills(bool Thermodynamics, bool ColdStart, bool SensorFusion, bool JumpBraking, bool DamageIsolation)
{
    internal const string Cooling = "Thermodynamics", Restart = "Cold Start", Fusion = "Sensor Fusion",
        Braking = "Jump Braking", Isolation = "Damage Isolation";

    internal static SystemsSkills From(ForceRoster roster)
    {
        if (roster.Incumbent(OfficerPost.Systems) is not { } officer) return default;
        var skills = officer.Expertise;
        return new(skills.Contains(Cooling), skills.Contains(Restart), skills.Contains(Fusion), skills.Contains(Braking), skills.Contains(Isolation));
    }
}
