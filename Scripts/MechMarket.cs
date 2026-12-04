using System.Globalization;

namespace Mech;

/// <summary>Canon BattleTech construction costs for a mech's fixed parts, and what a sale fetches. Weapons, bins, heat sinks and
/// jump jets are priced at the game's market base prices instead.</summary>
public static class MechValueTuning
{
    public const long Cockpit = 200_000, LifeSupport = 50_000;
    /// <summary>Per ton of the mech's rated tonnage.</summary>
    public const long SensorsPerTon = 2_000, MusculaturePerTon = 2_000, StructurePerTon = 400;
    public const long UpperArmPerTon = 100, LowerArmPerTon = 50, HandPerTon = 80, UpperLegPerTon = 150, LowerLegPerTon = 80, FootPerTon = 120;
    /// <summary>An engine costs this × rating × tonnage ÷ 75.</summary>
    public const long EngineFactor = 5_000;
    /// <summary>Per ton of gyro, which weighs the engine rating ÷ 100, rounded up.</summary>
    public const long GyroPerTon = 300_000;
    /// <summary>Per ton of installed armor.</summary>
    public const long ArmorPerTon = 10_000;
    /// <summary>The finished mech costs (1 + tonnage ÷ 100) times its parts.</summary>
    public const double TonnageMultiplierPerTon = .01;

    /// <summary>The share of its value an intact mech sells for.</summary>
    public const double SaleFraction = .6;
    /// <summary>A sale takes off this many times the cost of a full repair.</summary>
    public const int RepairPenalty = 2;
    /// <summary>The share of its value a mech always fetches, however damaged: its scrap value.</summary>
    public const double ScrapFraction = .1;
}

/// <summary>What a mech is worth new, by its installed loadout, and what it would sell for as it stands.</summary>
public static class MechValue
{
    /// <summary>The construction cost of a mech with this loadout, intact and with full bins.</summary>
    public static long Value(MechSpec spec)
    {
        var tons = spec.Tonnage; var rating = RepairTuning.EngineRating(spec);
        double parts = MechValueTuning.Cockpit + MechValueTuning.LifeSupport
            + (MechValueTuning.SensorsPerTon + MechValueTuning.MusculaturePerTon + MechValueTuning.StructurePerTon) * tons
            + MechValueTuning.EngineFactor * (double)rating * tons / 75
            + MechValueTuning.GyroPerTon * (long)Math.Ceiling(rating / 100d);
        foreach (var component in spec.Components)
            parts += component.Kind switch
            {
                ComponentKind.UpperArmActuator => MechValueTuning.UpperArmPerTon * tons,
                ComponentKind.LowerArmActuator => MechValueTuning.LowerArmPerTon * tons,
                ComponentKind.HandActuator => MechValueTuning.HandPerTon * tons,
                ComponentKind.UpperLegActuator => MechValueTuning.UpperLegPerTon * tons,
                ComponentKind.LowerLegActuator => MechValueTuning.LowerLegPerTon * tons,
                ComponentKind.FootActuator => MechValueTuning.FootPerTon * tons,
                ComponentKind.JumpJet => EquipmentMarket.Price(Loadout.StorageId(spec, component.Id)),
                _ => 0
            };
        parts += spec.ArmorTotal / (double)(EquipmentRules.ArmorPointsPerTon * CombatRules.DamageScale) * MechValueTuning.ArmorPerTon;
        parts += spec.Weapons.Sum(item => EquipmentMarket.Price(Loadout.StorageId(spec, item.Id)));
        parts += spec.Ammo.Sum(item => EquipmentMarket.Price(Loadout.StorageId(spec, item.Id)));
        parts += Math.Max(0, spec.HeatSinks - EquipmentRules.FreeHeatSinks) * EquipmentMarket.Price(StorageCatalog.HeatSinkId(spec.HeatSinkType));
        return (long)Math.Round(parts * (1 + tons * MechValueTuning.TonnageMultiplierPerTon), MidpointRounding.AwayFromZero);
    }

    public static long Value(OwnedMech mech) => Value(mech.Spec);

    /// <summary>What selling a mech fetches now, and how that is worked out.</summary>
    public static SaleQuote Quote(OwnedMech mech)
    {
        var value = Value(mech);
        var intact = (long)Math.Round(value * MechValueTuning.SaleFraction, MidpointRounding.AwayFromZero);
        var repairs = Insurance.RepairValue(mech);
        var floor = (long)Math.Round(value * MechValueTuning.ScrapFraction, MidpointRounding.AwayFromZero);
        return new(value, intact, repairs, floor, Math.Max(floor, intact - repairs * MechValueTuning.RepairPenalty));
    }
}

/// <summary>A sale price: <see cref="Intact"/> is the share of <see cref="Value"/> an intact mech fetches, less
/// <see cref="MechValueTuning.RepairPenalty"/> times <see cref="Repairs"/>, the cost of a full repair, but never below
/// <see cref="Floor"/>, its scrap value.</summary>
public sealed record SaleQuote(long Value, long Intact, long Repairs, long Floor, long Price)
{
    public bool AtFloor => Price == Floor && Intact - Repairs * MechValueTuning.RepairPenalty < Floor;
    /// <summary>What the mech would fetch after a full repair.</summary>
    public long Repaired => Math.Max(Floor, Intact);

    /// <summary>The breakdown the sale confirmation shows, one line each.</summary>
    public IReadOnlyList<string> Lines
    {
        get
        {
            var lines = new List<string> { $"Value {N(Value)} × {Percent(MechValueTuning.SaleFraction)} = {N(Intact)}" };
            if (Repairs > 0) lines.Add($"Repairs {N(Repairs)} × {MechValueTuning.RepairPenalty} = −{N(Repairs * MechValueTuning.RepairPenalty)}");
            if (AtFloor) lines.Add($"Scrap floor {N(Floor)} ({Percent(MechValueTuning.ScrapFraction)} of value)");
            if (Repairs > 0) lines.Add($"After Repair All: {N(Repaired)}");
            return lines;
        }
    }
    private static string N(long amount) => amount.ToString("N0", CultureInfo.InvariantCulture);
    private static string Percent(double fraction) => $"{Math.Round(fraction * 100)}%";
}

/// <summary>A complete BattleMech for sale in a system's mech market: a stock design, new and intact.</summary>
public sealed record MechOffer(string Id, string MechId)
{
    public MechSpec Spec => DraftCatalog.Mech(MechId);
    public long Price => MechValue.Value(Spec);
}

/// <summary>A saved mech market: the mechs it held, the day it was last brought up to date, and the next offer number.</summary>
public sealed record MechMarketSnapshot(string SystemId, DateOnly Refreshed, MechOffer[] Mechs, int NextOffer);

/// <summary>One system's market for complete mechs. Its count wanders within a range set by the system's industrial capacity:
/// each day, each mech listed may sell elsewhere, never taking the count below the minimum, and a new one may arrive, never
/// taking it above the maximum. Purchases can take it below the minimum. A market unseen for long is stocked afresh.</summary>
public sealed class SystemMechMarket
{
    public string SystemId { get; }
    public IndustrialCapacity Capacity { get; }
    public DateOnly Refreshed { get; private set; }
    private readonly List<MechOffer> _mechs;
    private int _nextOffer;
    public IReadOnlyList<MechOffer> Mechs => _mechs.AsReadOnly();
    public int Minimum => MarketTuning.MechMinimum(Capacity);
    public int Maximum => MarketTuning.MechMaximum(Capacity);

    private SystemMechMarket(StarSystem system, DateOnly refreshed, IEnumerable<MechOffer> mechs, int nextOffer)
    {
        SystemId = system.Id; Capacity = SystemRatings.Capacity(system) ?? throw new ArgumentException($"{system.Name} has no market.");
        Refreshed = refreshed; _mechs = [.. mechs]; _nextOffer = nextOffer;
    }

    /// <summary>A newly stocked market: a count drawn evenly from its range, each mech drawn evenly from the catalog.</summary>
    internal static SystemMechMarket Generate(StarSystem system, DateOnly date, Random random)
    {
        var market = new SystemMechMarket(system, date, [], 1);
        market.Stock(random);
        return market;
    }

    private void Stock(Random random)
    {
        _mechs.Clear();
        var count = Maximum == 0 ? 0 : random.Next(Minimum, Maximum + 1);
        for (var i = 0; i < count; i++) Arrive(random);
    }

    private void Arrive(Random random) =>
        _mechs.Add(new($"offer-{_nextOffer++}", DraftCatalog.AllMechs[random.Next(DraftCatalog.AllMechs.Length)].Id));

    /// <summary>Brings the market up to a date, a day at a time, or stocks it afresh after more than
    /// <see cref="MarketTuning.MechRestockDays"/> days unseen; remembers the date.</summary>
    internal void Refresh(DateOnly date, Random random)
    {
        var days = date.DayNumber - Refreshed.DayNumber;
        if (days <= 0) return;
        if (Restocks(days)) Stock(random);
        else for (var day = 0; day < days; day++) Day(random);
        Refreshed = date;
    }

    /// <summary>Whether a market unseen for this many days is stocked afresh rather than simulated day by day.</summary>
    public static bool Restocks(int days) => days > MarketTuning.MechRestockDays;

    private void Day(Random random)
    {
        for (var i = _mechs.Count - 1; i >= 0; i--)
            if (_mechs.Count > Minimum && random.NextDouble() < MarketTuning.MechDailyDeparture) _mechs.RemoveAt(i);
        if (_mechs.Count < Maximum && random.NextDouble() < MarketTuning.MechDailyArrival(Capacity)) Arrive(random);
    }

    public MechOffer? Offer(string offerId) => _mechs.SingleOrDefault(item => item.Id == offerId);

    /// <summary>Sells a listed mech; refuses, changing nothing, once it has gone.</summary>
    internal MechOffer Sell(string offerId)
    {
        var offer = Offer(offerId) ?? throw new InvalidOperationException("Already sold.");
        _mechs.Remove(offer);
        return offer;
    }

    internal MechMarketSnapshot Snapshot() => new(SystemId, Refreshed, [.. _mechs], _nextOffer);

    internal static SystemMechMarket Restore(MechMarketSnapshot save, StarChart chart, DateOnly date)
    {
        if (save is null || save.SystemId is null || !chart.Contains(save.SystemId) || !SystemRatings.HasMarket(chart[save.SystemId])
            || save.Refreshed > date || save.Mechs is null || save.NextOffer < 1)
            throw new ArgumentException("Invalid mech market.");
        var market = new SystemMechMarket(chart[save.SystemId], save.Refreshed, [], save.NextOffer);
        foreach (var offer in save.Mechs)
        {
            if (offer is null || string.IsNullOrWhiteSpace(offer.Id) || DraftCatalog.AllMechs.All(item => item.Id != offer.MechId))
                throw new ArgumentException("Invalid mech market.");
            market._mechs.Add(offer);
        }
        if (market._mechs.Count > market.Maximum || market._mechs.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != market._mechs.Count)
            throw new ArgumentException("Invalid mech market.");
        return market;
    }
}
