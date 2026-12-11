using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Mech;

/// <summary>A unit's damage location. The first eight are a BattleMech's; Front to Turret are a combat vehicle's (see
/// docs/combat/vehicles.md). A unit has only its own kind's locations.</summary>
public enum MechLocation { Head, CenterTorso, LeftTorso, RightTorso, LeftArm, RightArm, LeftLeg, RightLeg, Front, LeftSide, RightSide, Rear, Turret }
/// <summary>How a combat vehicle moves: tracks and wheels keep out of water deeper than a ford, hovercraft ride over water.</summary>
public enum VehicleMotive { Tracked, Wheeled, Hover }
/// <summary>What makes a unit spec a combat vehicle rather than a BattleMech: its motive type and its prepared model.</summary>
public sealed record VehicleTraits(VehicleMotive Motive, string Model);
public static class UnitLocations
{
    /// <summary>A BattleMech's eight locations, in enum order.</summary>
    public static readonly ImmutableArray<MechLocation> Mech = [MechLocation.Head, MechLocation.CenterTorso, MechLocation.LeftTorso,
        MechLocation.RightTorso, MechLocation.LeftArm, MechLocation.RightArm, MechLocation.LeftLeg, MechLocation.RightLeg];
    /// <summary>A combat vehicle's locations; a vehicle without a turret has the first four.</summary>
    public static readonly ImmutableArray<MechLocation> Vehicle = [MechLocation.Front, MechLocation.LeftSide, MechLocation.RightSide,
        MechLocation.Rear, MechLocation.Turret];
    public static bool IsVehicle(MechLocation location) => location >= MechLocation.Front;
}
public enum WarriorHealth { Healthy, Injured, Dead }
public enum ComponentCondition { Operational, Damaged, Destroyed }
public enum MechWeightClass { Light, Medium, Heavy, Assault }
public enum HeatSinkKind { Single, Double }
/// <summary>A MechWarrior's rank, worked out from the skill points spent (see <see cref="WarriorSkills.RankFor"/>).</summary>
public enum WarriorExperience { Private, PrivateFirstClass, Corporal, Sergeant, Lieutenant, Captain }
public enum DamageKind { Direct, Missile }
public enum WeaponKind { MediumLaser, SmallLaser, LargeLaser, PPC, Flamer, MachineGun, AC2, ERLargeLaser,
    AC5, AC10, AC20, LRM5, LRM10, LRM15, LRM20, SRM2, SRM4, SRM6 }
public enum AmmoKind { MachineGun, AC2, AC5, AC10, AC20, LRM5, LRM10, LRM15, LRM20, SRM2, SRM4, SRM6 }
public enum ComponentKind { LifeSupport, Sensors, Cockpit, FusionEngine, Gyro, Shoulder, UpperArmActuator,
    LowerArmActuator, HandActuator, Hip, UpperLegActuator, LowerLegActuator, FootActuator, HeatSink, JumpJet }

public sealed record LocationSpec(MechLocation Location, int Armor, int RearArmor, int Structure);
public sealed record WeaponDamageSpec(DamageKind Kind, int PerProjectile, int ProjectileCount, int TargetHeat)
{
    public int PacketDamage => checked(PerProjectile * ProjectileCount);
}
public sealed record WeaponSpec(string Id, string Name, MechLocation Location, bool Rear, int Heat,
    WeaponDamageSpec DamageProfile, int Minimum, int Maximum, AmmoKind? AmmoKind, WeaponKind Kind);
public sealed record ComponentSpec(string Id, string Name, MechLocation Location, int Slots, ComponentKind Kind, int HeatSinkCount);
public sealed record AmmoSpec(string Id, string Name, MechLocation Location, AmmoKind AmmoKind, int Shots);
public sealed record MechSpec(string Id, string Chassis, string Variant, int Tonnage, MechWeightClass WeightClass, int Introduced,
    string Role, int Walk, int Run, int Jump, int HeatSinks, string Engine, ImmutableArray<LocationSpec> Locations,
    ImmutableArray<WeaponSpec> Weapons, ImmutableArray<ComponentSpec> Components, ImmutableArray<AmmoSpec> Ammo,
    string Source, HeatSinkKind HeatSinkType)
{
    /// <summary>Tons above (or, negative, below) the rated tonnage: 0 for a stock design, set for a refitted one by <see cref="Loadout.Build"/>.
    /// It changes movement only; every other rule goes by the rated <see cref="Tonnage"/>.</summary>
    public float ExtraTons { get; init; }
    /// <summary>Set for a combat vehicle (docs/combat/vehicles.md); null for a BattleMech.</summary>
    public VehicleTraits? Vehicle { get; init; }
    [JsonIgnore] public bool IsVehicle => Vehicle is not null;
    public string DisplayName => Variant.Length == 0 ? Chassis : $"{Chassis} {Variant}";
    public string Artwork => $"res://Assets/Roster/{Id}.png";
    public int ArmorTotal => Locations.Sum(item => item.Armor + item.RearArmor);
    public int StructureTotal => Locations.Sum(item => item.Structure);
    public int CoolingPerSink => HeatSinkType switch
    { HeatSinkKind.Single => 1, HeatSinkKind.Double => 2, _ => throw new ArgumentOutOfRangeException(nameof(HeatSinkType)) };
}
/// <summary>A MechWarrior: a generated combination of portrait, gender, name, callsign and voice with skills bought from rolled points.
/// Portrait is the id of a picture in Assets/Roster; Voice is the id of a <see cref="PilotVoice"/>.</summary>
public sealed record WarriorSpec(string Id, string Name, string Callsign, string Portrait, WarriorGender Gender, string Voice,
    int Gunnery, int Piloting, int Sensors, int Grit)
{
    [JsonIgnore] public string DisplayName => $"{Name}  “{Callsign}”";
    [JsonIgnore] public string Artwork => $"res://Assets/Roster/{Portrait}.png";
    /// <summary>What the company pays this MechWarrior each quarter.</summary>
    [JsonIgnore] public long Salary => PilotTuning.Salary(this);
    [JsonIgnore] public string Experience => DefinitionText.Experience(this);
    /// <summary>The points spent on all four skills; it sets rank and salary.</summary>
    [JsonIgnore] public int SkillPoints => WarriorSkills.Spent(Gunnery) + WarriorSkills.Spent(Piloting) + WarriorSkills.Spent(Sensors) + WarriorSkills.Spent(Grit);
    [JsonIgnore] public WarriorExperience Rank => WarriorSkills.RankFor(SkillPoints);
}
