using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mech;

/// <summary>The land combat vehicles that fight in mission opposition (docs/combat/vehicles.md), read from Data/vehicle-catalog.json.
/// Each vehicle is a <see cref="MechSpec"/> with <see cref="MechSpec.Vehicle"/> set, vehicle locations, no heat sinks or components,
/// and weapons and one-ton ammunition bins taken from the stock BattleMech catalog's figures.</summary>
public static class VehicleCatalog
{
    private sealed record CatalogFile(int SchemaVersion, string Note, VehicleFile[] Vehicles);
    private sealed record VehicleFile(string Id, string Name, string Model, VehicleMotive Motive, int Tonnage, int Cruise,
        LocationFile[] Locations, WeaponFile[] Weapons, AmmoFile[] Ammo);
    private sealed record LocationFile(MechLocation Location, int Armor, int Structure);
    private sealed record WeaponFile(WeaponKind Kind, MechLocation Location);
    private sealed record AmmoFile(AmmoKind Kind, int Bins);

    public static readonly ImmutableArray<MechSpec> All = Load();

    public static MechSpec? Find(string id) => All.FirstOrDefault(item => item.Id == id);
    public static MechSpec Vehicle(string id) => Find(id) ?? throw new ArgumentException("Unknown combat vehicle.");

    /// <summary>Weight class by tonnage, as for BattleMechs.</summary>
    public static MechWeightClass WeightClass(int tonnage) => tonnage <= 35 ? MechWeightClass.Light : tonnage <= 55 ? MechWeightClass.Medium
        : tonnage <= 75 ? MechWeightClass.Heavy : MechWeightClass.Assault;

    public static string MotiveName(VehicleMotive motive) => motive switch
    {
        VehicleMotive.Tracked => "Tracked", VehicleMotive.Wheeled => "Wheeled", VehicleMotive.Hover => "Hovercraft",
        _ => throw new ArgumentOutOfRangeException(nameof(motive))
    };

    private static ImmutableArray<MechSpec> Load()
    {
        using var stream = typeof(VehicleCatalog).Assembly.GetManifestResourceStream("Mech.Data.vehicle-catalog.json")
            ?? throw new InvalidOperationException("The combat vehicle catalog is missing.");
        var file = JsonSerializer.Deserialize<CatalogFile>(stream, new JsonSerializerOptions
        { Converters = { new JsonStringEnumConverter(allowIntegerValues: false) } })
            ?? throw new InvalidOperationException("The combat vehicle catalog is empty.");
        // Every weapon kind takes the stock catalog's first weapon of that kind as its template, and every ammunition kind its fullest
        // bin, so a vehicle's guns hit and reload exactly as a BattleMech's do.
        var weapons = DraftCatalog.AllMechs.SelectMany(mech => mech.Weapons).GroupBy(item => item.Kind).ToDictionary(group => group.Key, group => group.First());
        var bins = DraftCatalog.AllMechs.SelectMany(mech => mech.Ammo).GroupBy(item => item.AmmoKind)
            .ToDictionary(group => group.Key, group => group.MaxBy(item => item.Shots)!);
        var specs = new List<MechSpec>();
        foreach (var v in file.Vehicles)
        {
            void Require(bool condition, string problem) { if (!condition) throw new InvalidDataException($"Vehicle {v.Id}: {problem}."); }
            Require(v.Tonnage is > 0 and <= 100 && v.Cruise > 0, "needs a tonnage of 1–100 and a cruising speed");
            Require(v.Locations.Select(item => item.Location).SequenceEqual(UnitLocations.Vehicle.Take(v.Locations.Length)) && v.Locations.Length >= 4,
                "lists Front, Left side, Right side and Rear, then any Turret");
            Require(v.Locations.All(item => item.Armor >= 0 && item.Structure > 0), "has a location without structure");
            Require(v.Weapons.Length > 0 && v.Weapons.All(item => v.Locations.Any(location => location.Location == item.Location)),
                "mounts a weapon in a location it lacks");
            var weaponSpecs = v.Weapons.Select((item, i) => weapons[item.Kind] with
            {
                Id = $"weapon-{i}", Location = item.Location, Rear = item.Location == MechLocation.Rear, Heat = 0
            }).ToImmutableArray();
            Require(weaponSpecs.Where(item => item.AmmoKind is not null).All(item => v.Ammo.Any(bin => bin.Kind == item.AmmoKind && bin.Bins > 0)),
                "has an ammunition weapon without ammunition");
            // Bins sit in the hull's front, where the vehicle carries its armour thickest.
            var ammo = v.Ammo.SelectMany(item => Enumerable.Repeat(item.Kind, item.Bins)).Select((kind, i) => bins[kind] with
            {
                Id = $"ammo-{i}", Location = MechLocation.Front
            }).ToImmutableArray();
            specs.Add(new MechSpec(v.Id, v.Name, "", v.Tonnage, WeightClass(v.Tonnage), 3025, "Vehicle", v.Cruise, (int)MathF.Ceiling(v.Cruise * 1.5f), 0, 0,
                MotiveName(v.Motive), [.. v.Locations.Select(item => new LocationSpec(item.Location, item.Armor, 0, item.Structure))], weaponSpecs, [], ammo,
                "Authored for this game", HeatSinkKind.Single) { Vehicle = new VehicleTraits(v.Motive, v.Model) });
        }
        if (specs.Select(item => item.Id).Distinct().Count() != specs.Count) throw new InvalidDataException("Two combat vehicles share an id.");
        return [.. specs];
    }
}

/// <summary>Any unit spec by id: a stock BattleMech or a combat vehicle. The two catalogs never share an id.</summary>
public static class UnitCatalog
{
    public static MechSpec Spec(string id) => DraftCatalog.AllMechs.FirstOrDefault(item => item.Id == id) ?? VehicleCatalog.Find(id)
        ?? throw new ArgumentException("Unknown unit.");
    public static bool Exists(string id) => DraftCatalog.AllMechs.Any(item => item.Id == id) || VehicleCatalog.Find(id) is not null;
}
