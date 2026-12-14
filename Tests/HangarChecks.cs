using Godot;

namespace Mech.Tests;

/// <summary>Critical-slot layout, equipment storage and hangar summary rules, independent of the scene tree.</summary>
internal static class HangarChecks
{
    public static void Run(Action<bool, string> check)
    {
        foreach (var mech in DraftCatalog.AllMechs)
        {
            var layout = CriticalLayout.For(mech);
            var fits = layout.All(pair => pair.Value.Sum(block => block.Length) == EquipmentRules.Capacity(pair.Key)
                && pair.Value.Zip(pair.Value.Skip(1)).All(item => item.First.Start + item.First.Length == item.Second.Start));
            var placed = layout.Values.SelectMany(blocks => blocks).Where(block => block.ItemId is not null)
                .GroupBy(block => block.ItemId!).ToDictionary(group => group.Key, group => group.Sum(block => block.Length));
            var expected = mech.Weapons.Select(item => (item.Id, Slots: EquipmentRules.Slots(item.Kind)))
                .Concat(mech.Components.Select(item => (item.Id, item.Slots))).Concat(mech.Ammo.Select(item => (item.Id, Slots: 1))).ToArray();
            check(fits && expected.Length == placed.Count && expected.All(item => placed.GetValueOrDefault(item.Id) == item.Slots),
                $"{mech.DisplayName} places every item in its critical slots without overflow");
        }
        var wolverine = CriticalLayout.For(DraftCatalog.Mech("wolverine"));
        check(wolverine[MechLocation.Head].Select(block => (block.Name, block.Length)).SequenceEqual(
            [("Life Support", 2), ("Sensors", 2), ("Cockpit", 1), ("Medium Laser", 1)]), "Wolverine head carries cockpit systems and its laser");
        check(wolverine[MechLocation.CenterTorso].Select(block => (block.Kind, block.Length)).SequenceEqual(
            [(SlotKind.Engine, 6), (SlotKind.Gyro, 4), (SlotKind.JumpJet, 1), (SlotKind.Empty, 1)]), "Wolverine center torso holds engine, gyro, a jump jet and one free slot");
        var crab = CriticalLayout.For(DraftCatalog.Mech("king-crab"));
        var cannon = crab[MechLocation.LeftTorso].Single(block => block.Name == "AC/20");
        var spill = crab[MechLocation.LeftArm].Single(block => block.ItemId == cannon.ItemId);
        check(cannon.Length + spill.Length == 10 && spill.Length == 3, "King Crab AC/20 splits between its side torso and arm");

        var head = DraftCatalog.Mech("wolverine").Locations.Single(item => item.Location == MechLocation.Head);
        var arm = DraftCatalog.Mech("wolverine").Locations.Single(item => item.Location == MechLocation.LeftArm);
        check(EquipmentRules.ArmorLimit(head) == head.Structure * 3 && EquipmentRules.ArmorLimit(arm) == arm.Structure * 2,
            "armor limits are three times head structure and twice elsewhere");
        check(CombatRules.KilometresPerHour(4) == 40 && CombatRules.KilometresPerHour(6) == 60, "4/6 movement reads 40/60 km/h");
        var spec = DraftCatalog.Mech("wolverine");
        check(HangarScreen.SpeedSummary(spec) == "Walk 50 km/h\nRun 75 km/h\nJump 225 m", "hangar lists walk and run speeds and jump range");
        check(CombatRules.MovementSummary(spec) == "Walk 50 km/h  ·  Run 75 km/h  ·  Jump 225 m", "long movement form joins on one line");
        check(CombatRules.CompactMovement(spec) == "50/75 km/h · J 225 m", "compact movement form for draft cards");
        var grounded = DraftCatalog.Mech("victor") with { Jump = 0 };
        check(!HangarScreen.SpeedSummary(grounded).Contains("Jump") && !CombatRules.CompactMovement(grounded).Contains("Jump"),
            "mechs without jump jets show no jump range");

        var draft = new InitialDraft { ForceName = "Storage Test" };
        for (var pool = 0; pool < 8; pool++) draft.Select(pool, 0);
        var roster = draft.Establish();
        int Count(string id) => roster.Storage.SingleOrDefault(item => item.Id == id)?.Count ?? 0;
        // Cooling compares sink output with every weapon firing on cooldown while running, both per second.
        var cooled = roster.Mechs[0]; var (generated, sunk) = HangarScreen.CoolingRates(cooled);
        check(Math.Abs(generated - cooled.Spec.Weapons.Sum(item => item.Heat / (double)CombatRules.Cooldown(item)) - .2) < 1e-9
            && Math.Abs(sunk - cooled.Spec.HeatSinks * cooled.Spec.CoolingPerSink / 10.0) < 1e-9, "cooling rates count weapon heat over cooldown, running heat and sinks");
        var unarmed = cooled.WithLoadout(LoadoutPlan.Removing(cooled.Spec.Weapons.Select(item => item.Id)));
        check(HangarScreen.CoolingRates(unarmed) == (CombatRules.RunningHeatRate, sunk) && HangarScreen.CoolingText(.5) == "Cooling 50%",
            "an unarmed mech generates only running heat");
        var mechs = roster.Mechs.Select(item => item.Spec).ToArray();
        check(Enum.GetValues<WeaponKind>().All(kind => Count(StorageCatalog.WeaponId(kind)) == mechs.Sum(mech => mech.Weapons.Count(item => item.Kind == kind)))
            && Enum.GetValues<AmmoKind>().All(kind => Count(StorageCatalog.AmmoId(kind)) == mechs.Sum(mech => mech.Ammo.Count(item => item.AmmoKind == kind))),
            "new company stores one spare of every mounted weapon and ammunition bin");
        check(Enum.GetValues<HeatSinkKind>().All(kind => Count(StorageCatalog.HeatSinkId(kind)) == mechs.Where(mech => mech.HeatSinkType == kind).Sum(mech => mech.HeatSinks))
            && roster.Storage.Where(item => item.Id.StartsWith("jump-jet:", StringComparison.Ordinal)).Sum(item => item.Count) == mechs.Sum(EquipmentRules.JumpJets),
            "new company stores every heat sink, engine-held ones included, and every jump jet");
        check(roster.Storage.All(item => StorageCatalog.Describe(item.Id) is not null
            && new[] { "weapon:", "ammo:", "heat-sink:", "jump-jet:" }.Any(prefix => item.Id.StartsWith(prefix, StringComparison.Ordinal))),
            "storage holds only weapons, ammunition, heat sinks and jump jets: no engines, gyros, actuators or armor");
        var restored = ForceRoster.Restore(roster.Snapshot(), Campaign.StartDate);
        check(restored.Storage.SequenceEqual(roster.Storage), "storage survives save and restore");
        var legacy = ForceRoster.Restore(roster.Snapshot() with { Storage = null }, Campaign.StartDate);
        check(legacy.Storage.SequenceEqual(StorageCatalog.Stock(mechs)), "older saves are stocked once from their mechs on load");
        foreach (var (bad, reason) in new[] { (new StorageEntry("weapon:Railgun", 1), "unknown item"), (new StorageEntry("weapon:MediumLaser", 0), "empty stack") })
        {
            var rejected = false;
            try { ForceRoster.Restore(roster.Snapshot() with { Storage = [bad] }, Campaign.StartDate); }
            catch (ArgumentException) { rejected = true; }
            check(rejected, $"storage restore rejects an {reason}");
        }
        LoadoutChecks(check);
        FreeHeatSinkChecks(check);
        InstallChecks(check);
        TonnageChecks(check);
        DamageNoticeChecks(check);
        check(StorageCatalog.Describe(StorageCatalog.JumpJetId(55))!.Tons == .5f && StorageCatalog.Describe(StorageCatalog.JumpJetId(60))!.Tons == 1
            && StorageCatalog.Describe(StorageCatalog.JumpJetId(90))!.Tons == 2 && StorageCatalog.Describe(StorageCatalog.HeatSinkId(HeatSinkKind.Double))!.Slots == 3,
            "jump jet mass follows mech weight; double heat sinks take three slots");
    }

    /// <summary>Installing spares: placement after the stock items, mounts, location and compatibility rules, storage, tonnage and saves.</summary>
    private static void DamageNoticeChecks(Action<bool, string> check)
    {
        var snapshot = ForceRoster.Create("Damage Test", [DraftCatalog.Mech("wolverine")], TestPilots.Warriors.Take(1)).Snapshot();
        var mech = snapshot.Mechs[0];
        OwnedMech With(MechSnapshot changed) => ForceRoster.Restore(snapshot with { Mechs = [changed] }, Campaign.StartDate).Mechs[0];
        MechSnapshot Torso(Func<LocationCondition, LocationCondition> change) => mech with
        {
            Locations = [.. mech.Locations.Select(item => item.Location == MechLocation.CenterTorso ? change(item) : item)]
        };
        var intact = With(mech);
        check(!intact.Damaged && HangarScreen.DamageNotice(intact) is null && HangarScreen.DamageBorder(intact) is null,
            "an undamaged mech has no damage line or border");
        var armor = With(Torso(item => item with { RearArmor = item.RearArmor - 10 }));
        check(armor.ArmorDamaged && !armor.InternalsDamaged && !armor.SystemsDamaged && HangarScreen.DamageNotice(armor) == "Armour Damaged"
            && HangarScreen.DamageBorder(armor) == HangarLocationPanel.Warning, "armor damage alone reads Armour Damaged with a yellow border");
        var internals = With(Torso(item => item with { Armor = 0, Structure = item.Structure - 10 }));
        check(internals.InternalsDamaged && HangarScreen.DamageNotice(internals) == "Internals Damaged"
            && HangarScreen.DamageBorder(internals) == HangarLocationPanel.Destroyed, "structure damage reads Internals Damaged with a red border");
        var systems = With(mech with { Equipment = [mech.Equipment[0] with { Condition = ComponentCondition.Damaged }, .. mech.Equipment[1..]] });
        check(systems.SystemsDamaged && !systems.ArmorDamaged && HangarScreen.DamageNotice(systems) == "Systems Damaged"
            && HangarScreen.DamageBorder(systems) == HangarLocationPanel.Destroyed, "a damaged component reads Systems Damaged with a red border");
        var both = With(Torso(item => item with { Armor = 0, Structure = item.Structure - 10 }) with { Equipment = systems.Snapshot().Equipment });
        check(HangarScreen.DamageNotice(both) == "Internals Damaged", "internal damage takes the line over systems and armor");
    }

    private static void InstallChecks(Action<bool, string> check)
    {
        var wolverine = DraftCatalog.Mech("wolverine");
        var roster = ForceRoster.Create("Install Test", [wolverine, wolverine], TestPilots.Warriors.Take(2));
        var mech = roster.Mechs[0]; var stock = mech.Spec;
        int Count(string id) => roster.Storage.SingleOrDefault(item => item.Id == id)?.Count ?? 0;
        int Free(OwnedMech owned, MechLocation location) => EquipmentRules.Capacity(location) - CriticalLayout.Used(CriticalLayout.For(owned.Spec)[location]);
        check(Loadout.NextId([new("fit:1", "ammo:AC5", MechLocation.LeftTorso), new("fit:3", "ammo:AC5", MechLocation.LeftTorso)]) == "fit:4",
            "installed item ids are never reused");

        // A removed weapon frees its mount for a spare, which goes after everything else in the location.
        var weapon = stock.Weapons.First(item => EquipmentRules.Slots(item.Kind) <= EquipmentRules.Capacity(item.Location)
            && Loadout.FreeMounts(Loadout.Strip(stock, new HashSet<string> { item.Id }), item.Location, WeaponMounts.ClassOf(item.Kind)) > 0);
        var weaponId = StorageCatalog.WeaponId(weapon.Kind);
        var unmounted = UnitLocations.Mech.First(location => Loadout.FreeMounts(stock, location, WeaponMounts.ClassOf(weapon.Kind)) <= 0
            && Free(mech, location) >= EquipmentRules.Slots(weapon.Kind));
        check(Loadout.InstallProblem(mech, weaponId, unmounted) == $"No free {WeaponMounts.ClassOf(weapon.Kind).ToString().ToLowerInvariant()} mount",
            "a weapon needs a free mount of its class in the location");
        var removed = LoadoutPlan.Removing([weapon.Id]);
        check(Loadout.InstallProblem(mech.WithLoadout(removed), weaponId, weapon.Location) is null, "removing a weapon frees its mount");
        var spare = new InstalledItem("fit:1", weaponId, weapon.Location);
        var plan = removed with { Installed = [spare] }; var refused = false;
        var fitted = mech.WithLoadout(plan);
        var blocks = CriticalLayout.For(fitted.Spec)[weapon.Location];
        check(blocks.Last(block => block.Kind != SlotKind.Empty).ItemId == spare.Id
            && blocks.SkipWhile(block => block.Kind != SlotKind.Empty).All(block => block.Kind == SlotKind.Empty)
            && fitted.Tons == stock.Tonnage && fitted.Condition(spare.Id) == ComponentCondition.Operational
            && fitted.Spec.Weapons.Single(item => item.Id == spare.Id) is { Rear: false } installed && installed.Kind == weapon.Kind && mech.Spec == stock,
            "an installed spare takes the first empty slots after the rest, operational and facing forward");

        // Applying moves spares out of storage, and taking an installed item out returns it.
        var before = Count(weaponId);
        roster.ApplyLoadout(mech.Id, plan);
        check(Count(weaponId) == before && mech.Installed.Single() == spare && mech.Spec.Weapons.Length == stock.Weapons.Length,
            "applying swaps the removed weapon into storage and the spare out of it");
        var restored = ForceRoster.Restore(roster.Snapshot(), Campaign.StartDate);
        check(restored.Mechs[0].Installed.SequenceEqual(mech.Installed) && restored.Mechs[0].Spec.Weapons.Any(item => item.Id == spare.Id),
            "installed items survive save and restore");
        roster.ApplyLoadout(mech.Id, mech.Plan with { Installed = [] });
        check(Count(weaponId) == before + 1 && mech.Installed.IsEmpty && mech.Spec.Weapons.All(item => item.Id != spare.Id),
            "taking an installed item out returns it to storage");

        // Mount slots: other items fill regular slots first, then cover mounts bottom-up, or the mount they were dropped on.
        var binId = StorageCatalog.AmmoId(stock.Ammo[0].AmmoKind);
        var opened = mech.WithLoadout(removed);
        var mounts = MountLayout.For(opened.Spec, opened.Installed)[weapon.Location];
        var empty = Free(opened, weapon.Location); var regular = empty - mounts.Free.Length;
        InstalledItem[] Bins(int count, HardpointClass? mount = null) => [.. Enumerable.Range(1, count).Select(n => new InstalledItem($"fit:{n}", binId, weapon.Location, n == 1 ? mount : null))];
        LocationMounts MountsWith(InstalledItem[] items) => MountLayout.For(Loadout.Build(stock, removed.Removed, items), items)[weapon.Location];
        check(mounts.Free.Contains(WeaponMounts.ClassOf(weapon.Kind)) && regular >= 0 && mounts.Free.SequenceEqual(mounts.Free.Order()),
            "a location lists its free mounts Ballistic, Energy then Missile");
        var filled = MountsWith(Bins(regular));
        check(filled.Free.SequenceEqual(mounts.Free) && filled.Covered.IsEmpty, "other items fill regular slots before weapon mounts");
        var spilled = MountsWith(Bins(regular + 1));
        check(spilled.Free.SequenceEqual(mounts.Free.Take(mounts.Free.Length - 1)) && spilled.Covered.Count == 1
            && spilled.Covered[$"fit:{regular + 1}"].SequenceEqual([mounts.Free[^1]]), "an item with no regular slot left covers the bottom-most free mount");
        var chosen = MountsWith(Bins(1, mounts.Free[0]));
        check(chosen.Covered["fit:1"].SequenceEqual([mounts.Free[0]]) && chosen.Free.SequenceEqual(mounts.Free.Skip(1)),
            "an item dropped on a mount covers that mount even with regular slots free");
        var type = WeaponMounts.ClassOf(weapon.Kind); var ofType = mounts.Free.Count(item => item == type);
        var blocking = Enumerable.Range(1, ofType).Select(n => new InstalledItem($"fit:{n}", binId, weapon.Location, type)).ToArray();
        check(Loadout.InstallProblem(mech.WithLoadout(removed with { Installed = [.. blocking] }), weaponId, weapon.Location) == $"No free {type.ToString().ToLowerInvariant()} mount",
            "a weapon cannot use a mount another item covers");
        var coveredSave = roster.Snapshot();
        coveredSave = coveredSave with { Mechs = [coveredSave.Mechs[0] with { Removed = [weapon.Id], Installed = Bins(1, mounts.Free[0]),
            Equipment = [.. coveredSave.Mechs[0].Equipment.Where(item => item.Id != weapon.Id), new("fit:1", ComponentCondition.Operational)],
            Ammo = [.. coveredSave.Mechs[0].Ammo, new("fit:1", stock.Ammo[0].Shots)] }, .. coveredSave.Mechs[1..]] };
        check(ForceRoster.Restore(coveredSave, Campaign.StartDate).Mechs[0].Installed.Single().Mount == mounts.Free[0], "a covered mount survives save and restore");
        refused = false;
        try { ForceRoster.Restore(coveredSave with { Mechs = [coveredSave.Mechs[0] with { Installed = [new("fit:1", binId, weapon.Location, HardpointClass.Ams)] }, .. coveredSave.Mechs[1..]] }, Campaign.StartDate); }
        catch (ArgumentException) { refused = true; }
        check(refused, "restore rejects an item covering an unknown mount class");

        // Heat sinks add cooling and mass.
        var sinkId = StorageCatalog.HeatSinkId(stock.HeatSinkType);
        var full = roster.Mechs[1];
        var room = UnitLocations.Mech.First(location => Free(full, location) >= EquipmentRules.HeatSinkSlots(stock.HeatSinkType));
        var heavy = full.WithLoadout(full.Plan with { Installed = [new(Loadout.NextId(full.Installed), sinkId, room)] });
        check(heavy.Spec.HeatSinks == stock.HeatSinks + 1 && heavy.Tons == stock.Tonnage + 1 && heavy.Spec.ExtraTons == 1, "a heat sink adds cooling and a ton");
        var other = stock.HeatSinkType == HeatSinkKind.Single ? HeatSinkKind.Double : HeatSinkKind.Single;
        check(Loadout.InstallProblem(mech, StorageCatalog.HeatSinkId(other), room) == $"Takes {DefinitionText.HeatSinks(stock.HeatSinkType)} heat sinks only",
            "heat sinks must match the mech's type");

        // Jump jets: torsos and legs only, the mech's own mass class, and no more jump than walking MP.
        var jetId = StorageCatalog.JumpJetId(stock.Tonnage);
        check(Loadout.InstallProblem(mech, jetId, MechLocation.LeftArm) == "Jump jets: torso or legs only"
            && Loadout.InstallProblem(mech, StorageCatalog.JumpJetId(100), MechLocation.CenterTorso) == $"Wrong jump jets for {stock.Tonnage} t",
            "jump jets go in torsos and legs and match the mech's mass class");
        var jet = stock.Components.First(item => item.Kind == ComponentKind.JumpJet);
        var grounded = mech.WithLoadout(mech.Plan with { Removed = mech.Removed.Add(jet.Id) });
        check(stock.Jump == stock.Walk ? Loadout.InstallProblem(mech, jetId, jet.Location) == "Jump MP cannot exceed walking MP"
                && Loadout.InstallProblem(grounded, jetId, jet.Location) is null
            : Loadout.InstallProblem(mech, jetId, jet.Location) is null,
            "jump jets cannot raise jump MP above walking MP");

        // Full and destroyed locations take nothing.
        var bin = StorageCatalog.AmmoId(stock.Ammo[0].AmmoKind);
        var free = Free(mech, room);
        var packed = mech.WithLoadout(mech.Plan with { Installed = [.. Enumerable.Range(1, free).Select(n => new InstalledItem($"fit:{n}", bin, room))] });
        check(Free(packed, room) == 0 && Loadout.InstallProblem(packed, bin, room) == "Needs 1 free slot", "a full location takes nothing more");
        var save = roster.Snapshot();
        var wrecked = ForceRoster.Restore(save with { Mechs = [save.Mechs[0] with { Locations = [.. save.Mechs[0].Locations
            .Select(item => item.Location == room ? item with { Armor = 0, RearArmor = 0, Structure = 0 } : item)] }, .. save.Mechs[1..]] }, Campaign.StartDate);
        check(Loadout.InstallProblem(wrecked.Mechs[0], bin, room) == "Location destroyed", "a destroyed location takes nothing");

        refused = false;
        try { ForceRoster.Restore(save with { Mechs = [save.Mechs[0] with { Installed = [new("fit:1", "weapon:Railgun", room)] }, .. save.Mechs[1..]] }, Campaign.StartDate); }
        catch (ArgumentException) { refused = true; }
        check(refused, "restore rejects an unknown installed item");
    }

    /// <summary>Individual heat sinks and jump jets, removal, storage on apply, scrapping, suspect items and saved loadouts.</summary>
/// <summary>A mech's first ten heat sinks weigh nothing, engine-held ones counted first; each beyond costs a ton.</summary>
    private static void FreeHeatSinkChecks(Action<bool, string> check)
    {
        check(DraftCatalog.AllMechs.All(mech => EquipmentRules.EngineHeatSinks(mech) > 0), "every engine holds some heat sinks");
        var atlas = DraftCatalog.Mech("atlas"); var flea = DraftCatalog.Mech("flea"); var blackjack = DraftCatalog.Mech("blackjack");
        check(EquipmentRules.EngineHeatSinks(atlas) == 12 && EquipmentRules.FreeEngineHeatSinks(atlas) == 10 && EquipmentRules.HeatSinkTons(atlas) == 10
            && atlas.Components.Where(item => item.Kind == ComponentKind.HeatSink).All(item => Loadout.Tons(atlas, item.Id) == 1),
            "an Atlas's 300 engine holds 12 sinks, 10 of them free, and every slotted sink costs a ton");
        var fleaSinks = flea.Components.Where(item => item.Kind == ComponentKind.HeatSink).ToArray();
        check(flea.HeatSinks == 10 && EquipmentRules.EngineHeatSinks(flea) == 4 && EquipmentRules.HeatSinkTons(flea) == 0
            && fleaSinks.All(item => Loadout.Tons(flea, item.Id) == 0 && EquipmentRules.FreeSinksIn(flea, item.Id) == 1),
            "a Flea's ten sinks, four in the engine and six slotted, are all free");
        var jackSinks = blackjack.Components.Where(item => item.Kind == ComponentKind.HeatSink).ToArray();
        check(EquipmentRules.EngineHeatSinks(blackjack) == 7 && jackSinks.Length == 4
            && jackSinks.Take(3).All(item => Loadout.Tons(blackjack, item.Id) == 0) && Loadout.Tons(blackjack, jackSinks[3].Id) == 1,
            "a Blackjack's engine takes 7 of the free ten, its first three slotted sinks the rest, and its fourth costs a ton");
        check(EquipmentRules.EngineSinksText(atlas) == "12 heat sinks inside the engine · 10 free, 2 at 1 t each"
            && EquipmentRules.EngineSinksText(blackjack) == "7 heat sinks inside the engine · all free", "the engine reports its internal sinks and their mass");

        var roster = ForceRoster.Create("Free sinks", [flea, blackjack], TestPilots.Warriors.Take(2));
        var fleaMech = roster.Mechs[0]; var jackMech = roster.Mechs[1];
        var lighterFlea = fleaMech.WithLoadout(LoadoutPlan.Removing(new HashSet<string> { fleaSinks[0].Id }));
        check(lighterFlea.Spec.HeatSinks == 9 && lighterFlea.Tons == flea.Tonnage, "removing a free heat sink frees no tonnage");
        var lighterJack = jackMech.WithLoadout(LoadoutPlan.Removing(new HashSet<string> { jackSinks[0].Id }));
        check(lighterJack.Tons == blackjack.Tonnage - 1 && Loadout.Tons(lighterJack.Spec, jackSinks[3].Id) == 0,
            "removing any sink above ten frees a ton, and the next slotted sink becomes free");
        var sinkId = StorageCatalog.HeatSinkId(flea.HeatSinkType);
        int Free(OwnedMech owned, MechLocation location) => EquipmentRules.Capacity(location) - CriticalLayout.Used(CriticalLayout.For(owned.Spec)[location]);
        var room = UnitLocations.Mech.First(location => Free(fleaMech, location) >= EquipmentRules.HeatSinkSlots(flea.HeatSinkType));
        var refilled = lighterFlea.WithLoadout(lighterFlea.Plan with { Installed = [new(Loadout.NextId(lighterFlea.Installed), sinkId, room)] });
        check(refilled.Spec.HeatSinks == 10 && refilled.Tons == flea.Tonnage, "a sink installed back up to ten is free");
        var eleventh = fleaMech.WithLoadout(fleaMech.Plan with { Installed = [new(Loadout.NextId(fleaMech.Installed), sinkId, room)] });
        check(eleventh.Spec.HeatSinks == 11 && eleventh.Tons == flea.Tonnage + 1 && Loadout.Tons(eleventh.Spec, eleventh.Installed[0].Id) == 1,
            "an eleventh sink costs a ton");
    }
    /// <summary>Loadouts over and under the rated tonnage: the limit, the speed they give and what the hangar says about them.</summary>
    private static void TonnageChecks(Action<bool, string> check)
    {
        var locust = DraftCatalog.Mech("locust");
        var roster = ForceRoster.Create("Tonnage Test", [locust], TestPilots.Warriors.Take(1)); var mech = roster.Mechs[0];
        // Locust sinks are already at the free ten, so each one added weighs a ton.
        var places = UnitLocations.Mech.SelectMany(location => Enumerable.Repeat(location, EquipmentRules.Capacity(location)
            - CriticalLayout.Used(CriticalLayout.For(locust)[location]))).ToArray();
        LoadoutPlan Sinks(int count) => mech.Plan with
        { Installed = [.. Enumerable.Range(1, count).Select(i => new InstalledItem($"fit:{i}", StorageCatalog.HeatSinkId(locust.HeatSinkType), places[i]))] };
        bool Refused(LoadoutPlan plan)
        {
            try { roster.ApplyLoadout(mech.Id, plan); return false; }
            catch (ArgumentException) { return true; }
        }
        check(mech.Tons == 20 && HangarScreen.TonnageDetails(mech) == "" && CombatRules.CompactMovement(mech.Spec) == "80/120 km/h", "a stock mech is at its rating and speed");
        var over = mech.WithLoadout(Sinks(2));
        check(over.Tons == 22 && !over.OverTonnageLimit && Math.Abs(CombatRules.WalkPoints(over.Spec) - 160 / 24f) < 1e-4
            && CombatRules.MovementSummary(over.Spec, "\n") == "Walk 67 km/h\nRun 100 km/h", "a 22 t Locust walks at 1600 / 24 km/h, each ton over counting twice");
        check(HangarScreen.TonnageDetails(over) == "2 t over tonnage (10%)\nSpeed reduced by 17%: walk 67 km/h (normally 80)", "the hangar explains overtonnage");
        var tooMuch = mech.WithLoadout(Sinks(5));
        check(tooMuch.OverTonnageLimit && HangarScreen.TonnageDetails(tooMuch).EndsWith("\nMore than 20% over tonnage: cannot be applied", StringComparison.Ordinal)
            && CombatRules.KilometresPerHour(CombatRules.WalkPoints(tooMuch.Spec)) == 53, "the penalty keeps growing beyond 20% over");
        check(Refused(Sinks(5)) && mech.Installed.IsEmpty, "a loadout more than 20% over tonnage cannot be applied");
        // The limit is exact: 24 t fits, and one armor point more does not.
        var head = locust.Locations.Single(item => item.Location == MechLocation.Head);
        check(mech.WithLoadout(Sinks(4)) is { Tons: 24, OverTonnageLimit: false }
            && mech.WithLoadout(Sinks(4) with { Armor = [new(head.Location, head.Armor + 10, 0)] }).OverTonnageLimit, "exactly 20% over is within the limit");
        check(!Refused(Sinks(4)) && mech.Tons == 24 && CombatRules.CompactMovement(mech.Spec) == "57/86 km/h", "a loadout 20% over tonnage can be applied");
        check(ForceRoster.Restore(roster.Snapshot(), Campaign.StartDate).Mechs[0] is { Tons: 24 } loaded && loaded.Spec.ExtraTons == 4, "an overweight mech survives save and restore");

        // Undertonnage: faster down to 20% under, and no limit on refits.
        roster = ForceRoster.Create("Tonnage Test", [locust], TestPilots.Warriors.Take(1)); mech = roster.Mechs[0];
        var bins = locust.Ammo.Select(item => item.Id).ToArray(); var laser = locust.Weapons.First(item => item.Kind == WeaponKind.MediumLaser).Id;
        var under = mech.WithLoadout(LoadoutPlan.Removing([laser, bins[0]]));
        check(under.Tons == 18 && CombatRules.KilometresPerHour(CombatRules.WalkPoints(under.Spec)) == 89
            && CombatRules.KilometresPerHour(CombatRules.RunPoints(under.Spec)) == 133
            && HangarScreen.TonnageDetails(under) == "2 t under tonnage (10%)\nSpeed increased by 11%: walk 89 km/h (normally 80)", "an 18 t Locust walks at 1600 / 18 km/h");
        var bare = LoadoutPlan.Removing(locust.Weapons.Select(item => item.Id).Concat(bins)) with
        { Armor = [.. locust.Locations.Where(item => item.Armor + item.RearArmor > 0).Select(item => new ArmorFit(item.Location, 0, 0))] };
        check(mech.WithLoadout(bare).Tons < 16 && !Refused(bare) && CombatRules.CompactMovement(mech.Spec) == "100/150 km/h"
            && HangarScreen.TonnageDetails(mech).EndsWith("\nNo further speed beyond 20% under tonnage", StringComparison.Ordinal),
            "a stripped mech can be applied, and is no faster than one 20% under");
        check(CombatRules.WalkPoints(locust with { ExtraTons = -4 }) == 10 && DraftCatalog.AllMechs.All(item =>
            CombatRules.MovementSpeed(item with { ExtraTons = -item.Tonnage }, MovementMode.Run) <= CombatRules.SpeedGaugeMaximum + 1e-3f),
            "no mech outruns the speed gauge");
        roster = ForceRoster.Create("Tonnage Test", [DraftCatalog.Mech("atlas")], TestPilots.Warriors.Take(1)); mech = roster.Mechs[0];
        var chip = mech.Definition.Locations.Single(item => item.Location == MechLocation.Head);
        check(HangarScreen.TonnageDetails(mech.WithLoadout(mech.Plan with { Armor = [new(chip.Location, chip.Armor - 10, 0)] }))
            == "0.06 t under tonnage (less than 1%)\nSpeed increased by less than 1%: walk 30 km/h (normally 30)", "a single armor point is still explained");
    }
    private static void LoadoutChecks(Action<bool, string> check)
    {
        check(DraftCatalog.AllMechs.All(mech => mech.Components.All(c => c.Kind switch
            {
                ComponentKind.HeatSink => c.HeatSinkCount == 1 && c.Slots == EquipmentRules.HeatSinkSlots(mech.HeatSinkType),
                ComponentKind.JumpJet => c.Slots == 1, _ => true
            }) && EquipmentRules.JumpJets(mech) == mech.Jump),
            "every slotted heat sink and jump jet is its own item");
        var wolverine = DraftCatalog.Mech("wolverine");
        check(CriticalLayout.For(wolverine).Values.SelectMany(blocks => blocks).Count(block => block.Kind == SlotKind.JumpJet) == wolverine.Jump,
            "Wolverine shows each of its jump jets as a separate slot");

        ForceRoster Company() => ForceRoster.Create("Loadout Test", [wolverine, wolverine], TestPilots.Warriors.Take(2));
        var roster = Company(); var mech = roster.Mechs[0]; var stock = mech.Spec;
        int Count(string id) => roster.Storage.SingleOrDefault(item => item.Id == id)?.Count ?? 0;
        var weapon = stock.Weapons.First(item => item.AmmoKind is not null);
        var jet = stock.Components.First(item => item.Kind == ComponentKind.JumpJet);
        var sink = stock.Components.FirstOrDefault(item => item.Kind == ComponentKind.HeatSink);
        var removed = new[] { weapon.Id, jet.Id }.Concat(sink is null ? [] : [sink.Id]).ToHashSet();
        var preview = mech.WithLoadout(LoadoutPlan.Removing(removed));
        check(preview.Spec.Weapons.Length == stock.Weapons.Length - 1 && preview.Spec.Jump == stock.Jump - 1
            && preview.Spec.HeatSinks == stock.HeatSinks - (sink is null ? 0 : 1) && preview.Equipment.All(item => !removed.Contains(item.Id))
            && mech.Spec == stock && mech.Removed.IsEmpty, "a pending loadout previews removals without changing the owned mech");
        var mass = EquipmentRules.Tons(weapon.Kind) + EquipmentRules.JumpJetTons(stock.Tonnage) + (sink is null ? 0 : 1);
        check(Mathf.IsEqualApprox(preview.Tons, stock.Tonnage - mass) && HangarScreen.TonnageSummary(mech) == $"{stock.Tonnage} / {stock.Tonnage} t",
            "current tonnage is the rating less the mass of removed items");
        var before = (Weapon: Count(StorageCatalog.WeaponId(weapon.Kind)), Jet: Count(StorageCatalog.JumpJetId(stock.Tonnage)));
        roster.ApplyLoadout(mech.Id, LoadoutPlan.Removing(removed));
        check(mech.Removed.SetEquals(removed) && mech.Spec.Jump == stock.Jump - 1 && Count(StorageCatalog.WeaponId(weapon.Kind)) == before.Weapon + 1
            && Count(StorageCatalog.JumpJetId(stock.Tonnage)) == before.Jet + 1, "applying a loadout moves the removed items into storage");
        var restored = ForceRoster.Restore(roster.Snapshot(), Campaign.StartDate);
        check(restored.Mechs[0].Removed.SetEquals(removed) && restored.Mechs[0].Spec.Weapons.Length == stock.Weapons.Length - 1
            && restored.Storage.SequenceEqual(roster.Storage), "a removed loadout survives save and restore");
        var rejected = false;
        try { roster.ApplyLoadout(mech.Id, LoadoutPlan.Removing(removed.Append(stock.Components.First(item => item.Kind == ComponentKind.Gyro).Id))); }
        catch (ArgumentException) { rejected = true; }
        check(rejected && mech.Removed.SetEquals(removed), "fixed systems cannot be removed");
        rejected = false;
        try { ForceRoster.Restore(roster.Snapshot() with { Mechs = [roster.Snapshot().Mechs[0] with { Removed = ["component-1"] }, .. roster.Snapshot().Mechs[1..]] }, Campaign.StartDate); }
        catch (ArgumentException) { rejected = true; }
        check(rejected, "restore rejects a loadout that removes a fixed system");

        // Armor: a stock point is ten units and 1/16 t. Added armor arrives intact; armor taken off keeps the damage.
        var plated = Company(); var snapshot = plated.Snapshot();
        var torsoStock = wolverine.Locations.Single(item => item.Location == MechLocation.CenterTorso);
        var hurt = ForceRoster.Restore(snapshot with { Mechs = [snapshot.Mechs[0] with { Locations = [.. snapshot.Mechs[0].Locations
            .Select(item => item.Location == MechLocation.CenterTorso ? item with { Armor = item.Armor - 50 } : item)] }, .. snapshot.Mechs[1..]] }, Campaign.StartDate);
        var damaged = hurt.Mechs[0];
        LocationCondition Torso(OwnedMech owned) => owned.Locations.Single(item => item.Location == MechLocation.CenterTorso);
        var thicker = damaged.WithLoadout(damaged.Plan with { Armor = [new(MechLocation.CenterTorso, torsoStock.Armor + 10, torsoStock.RearArmor)] });
        check(thicker.Spec.Locations.Single(item => item.Location == MechLocation.CenterTorso).Armor == torsoStock.Armor + 10
            && Torso(thicker).Armor == torsoStock.Armor - 40 && Mathf.IsEqualApprox(thicker.Tons, wolverine.Tonnage + 1 / 16f),
            "a point of armor adds ten units, arrives intact and weighs a sixteenth of a ton");
        var thinner = damaged.WithLoadout(damaged.Plan with { Armor = [new(MechLocation.CenterTorso, torsoStock.Armor - 30, torsoStock.RearArmor)] });
        check(Torso(thinner).Armor == torsoStock.Armor - 50 && Mathf.IsEqualApprox(thinner.Tons, wolverine.Tonnage - 3 / 16f),
            "taking armor off keeps the damage while what remains fits");
        var stripped = damaged.WithLoadout(damaged.Plan with { Armor = [new(MechLocation.CenterTorso, 10, torsoStock.RearArmor)] });
        check(Torso(stripped).Armor == 10, "taking armor off clamps the current armor to the new installed armor");
        var arm = wolverine.Locations.Single(item => item.Location == MechLocation.LeftArm);
        check(Loadout.ArmorProblem(wolverine, [new(MechLocation.LeftArm, EquipmentRules.ArmorLimit(arm) + 10, 0)]) is not null
            && Loadout.ArmorProblem(wolverine, [new(MechLocation.LeftArm, arm.Armor, 10)]) is not null
            && Loadout.ArmorProblem(wolverine, [new(MechLocation.LeftArm, arm.Armor, arm.RearArmor)]) is not null
            && Loadout.ArmorProblem(wolverine, [new(MechLocation.LeftArm, 0, 0)]) is null,
            "armor stays within the location limit, rear armor only on torsos, and fits differ from stock");
        var fit = new ArmorFit(MechLocation.LeftArm, arm.Armor - 20, 0);
        plated.ApplyLoadout(plated.Mechs[0].Id, plated.Mechs[0].Plan with { Armor = [fit] });
        var reloaded = ForceRoster.Restore(plated.Snapshot(), Campaign.StartDate).Mechs[0];
        check(reloaded.Armor.SequenceEqual([fit]) && reloaded.Spec.Locations.Single(item => item.Location == MechLocation.LeftArm).Armor == arm.Armor - 20
            && reloaded.Locations.Single(item => item.Location == MechLocation.LeftArm).Armor == arm.Armor - 20, "applied armor survives save and restore");
        rejected = false;
        try { ForceRoster.Restore(snapshot with { Mechs = [snapshot.Mechs[0] with { Armor = [new(MechLocation.LeftArm, arm.Armor, 10)] }, .. snapshot.Mechs[1..]] }, Campaign.StartDate); }
        catch (ArgumentException) { rejected = true; }
        check(rejected, "restore rejects invalid armor");

        // A destroyed item is scrapped rather than stored.
        var fresh = Company(); var target = fresh.Mechs[1];
        var save = fresh.Snapshot();
        var broken = save with { Mechs = [.. save.Mechs.Select(item => item.Id != target.Id ? item : item with
            { Equipment = [.. item.Equipment.Select(e => e.Id == weapon.Id ? e with { Condition = ComponentCondition.Destroyed } : e)] })] };
        fresh = ForceRoster.Restore(broken, Campaign.StartDate);
        var stored = fresh.Storage.Single(item => item.Id == StorageCatalog.WeaponId(weapon.Kind)).Count;
        fresh.ApplyLoadout(target.Id, LoadoutPlan.Removing([weapon.Id]));
        check(fresh.Storage.Single(item => item.Id == StorageCatalog.WeaponId(weapon.Kind)).Count == stored && fresh.Mechs[1].Removed.Contains(weapon.Id),
            "a destroyed item is scrapped when removed");

        // Saves from before individual items record one condition per group.
        var grouped = fresh.Snapshot();
        var legacy = grouped with { Mechs = [.. grouped.Mechs.Select(item => item with { Equipment = [.. item.Equipment
            .Select(e => e with { Id = e.Id.Contains('.') ? e.Id[..e.Id.IndexOf('.')] : e.Id }).DistinctBy(e => e.Id)] })] };
        check(ForceRoster.Restore(legacy, Campaign.StartDate).Mechs.All(item => item.Equipment.Count == item.Spec.Weapons.Length + item.Spec.Components.Length + item.Spec.Ammo.Length),
            "older saves give each heat sink and jump jet its group's condition");

        // Suspect items: a weapon with no compatible bin aboard, and a bin no weapon fires.
        var bins = stock.Ammo.Where(bin => bin.AmmoKind == weapon.AmmoKind).Select(bin => bin.Id).ToHashSet();
        check(Loadout.Suspect(stock).IsEmpty && Loadout.Suspect(Loadout.Strip(stock, bins)).SetEquals(stock.Weapons.Where(item => item.AmmoKind == weapon.AmmoKind).Select(item => item.Id))
            && Loadout.Suspect(Loadout.Strip(stock, stock.Weapons.Where(item => item.AmmoKind == weapon.AmmoKind).Select(item => item.Id).ToHashSet())).SetEquals(bins),
            "weapons without ammunition and ammunition without weapons are suspect");
    }
}

public partial class SmokeTests
{
    /// <summary>A point on the blueprint board clear of every location panel, where a right click goes back.</summary>
    private static Vector2 BoardBackground(HangarScreen hangar)
    {
        var board = hangar.Board.GetGlobalRect();
        for (var y = board.Position.Y + 4; y < board.End.Y; y += 8)
            for (var x = board.Position.X + 4; x < board.End.X; x += 8)
                if (hangar.LocationPanels.Values.All(panel => !panel.GetGlobalRect().Grow(2).HasPoint(new(x, y)))) return new(x, y);
        throw new InvalidOperationException("The hangar board has no background clear of its location panels.");
    }

    private static Vector2 BlockCentre(HangarLocationPanel panel, CriticalBlock block) =>
        panel.GetGlobalTransformWithCanvas() * panel.BlockRect(block).GetCenter();
    private static (HangarLocationPanel Panel, CriticalBlock Block) FindBlock(HangarScreen hangar, Func<CriticalBlock, bool> match) =>
        hangar.LocationPanels.Values.SelectMany(panel => panel.Blocks.Select(block => (panel, block))).First(item => match(item.block));
    private static IEnumerable<string> StorageTexts(HangarScreen hangar) =>
        hangar.StorageList.FindChildren("*", "Label", true, false).OfType<Label>().Select(label => label.Text);
    /// <summary>Lets the days pass until the mech's refit completes.</summary>
    private async Task FinishRefit(OwnedMech mech)
    {
        while (mech.Repair is not null)
            if (!_app.State.AdvanceOneDay().Advanced) throw new InvalidOperationException("Unexpected time blocker in test.");
        _app.Hangar.Cash = _app.State.Cash; _app.Hangar.Refresh(); await Frames();
    }
    private static int StorageCount(HangarScreen hangar, string name) => StorageTexts(hangar).Where(text => text.StartsWith(name + " ×", StringComparison.Ordinal))
        .Select(text => int.Parse(text[(name.Length + 2)..])).SingleOrDefault();

    /// <summary>Right-click removal, pending loadouts per mech, Apply and Reset, the ⚠ confirmation, the leave warning and simulations.</summary>
    private async Task TestHangarLoadout()
    {
        var hangar = _app.Hangar; var roster = _app.State.Roster!;
        GetWindow().Size = new Vector2I(1440, 900); await Frames();
        var index = roster.Mechs.ToList().FindIndex(mech => mech.Spec.Weapons.Any(item => item.AmmoKind is not null) && mech.Spec.Weapons.Any(item => item.AmmoKind is null));
        hangar.Select(index); await Frames();
        var mech = hangar.SelectedMech; var stock = mech.Spec;
        Check(hangar.ApplyButton.Disabled && hangar.ResetButton.Disabled && hangar.TonnageText.Text == $"{stock.Tonnage} / {stock.Tonnage} t",
            "a stock mech shows full tonnage, with Apply and Reset disabled");
        var engineCentre = hangar.LocationPanels[MechLocation.CenterTorso];
        var engineBlock = engineCentre.Blocks.First(item => item.Kind == SlotKind.Engine);
        Check(engineCentre.BlockLabel(engineBlock).EndsWith($" · {EquipmentRules.EngineHeatSinks(stock)} HS")
            && engineCentre._GetTooltip(engineCentre.BlockRect(engineBlock).GetCenter()).Contains(EquipmentRules.EngineSinksText(stock)),
            $"the engine slot shows how many heat sinks it holds: {engineCentre.BlockLabel(engineBlock)}");
        var sinkBlocks = hangar.LocationPanels.Values.SelectMany(item => item.Blocks.Where(b => b.Kind == SlotKind.HeatSink).Select(b => (Panel: item, Block: b))).ToArray();
        Check(sinkBlocks.All(item => item.Panel.BlockLabel(item.Block).Contains("free") == (EquipmentRules.FreeSinksIn(stock, item.Block.ItemId!) > 0)),
            "slotted heat sinks within the free ten are labelled free, the rest are not");
        var ammoBlocks = hangar.LocationPanels.Values.SelectMany(item => item.Blocks.Where(b => b.Kind == SlotKind.Ammo).Select(b => (Panel: item, Block: b))).ToArray();
        Check(ammoBlocks.Length > 0 && ammoBlocks.All(item => stock.Ammo.Single(bin => bin.Id == item.Block.ItemId) is var bin
                && item.Panel.BlockLabel(item.Block) == $"{item.Block.Name} ({bin.Shots})"
                && item.Panel.BlockLabel(item.Block) == StorageCatalog.Describe(StorageCatalog.AmmoId(bin.AmmoKind))!.Name
                && item.Panel._GetTooltip(item.Panel.BlockRect(item.Block).GetCenter()).Contains($"\n{bin.Shots} shots")),
            "installed ammunition bins show their shots on the board and in the tooltip, as in storage");
        var freeIndex = roster.Mechs.ToList().FindIndex(owned => owned.Spec.Components.Any(c => c.Kind == ComponentKind.HeatSink && EquipmentRules.FreeSinksIn(owned.Spec, c.Id) > 0));
        if (freeIndex >= 0)
        {
            hangar.Select(freeIndex); await Frames(); await Capture("hangar-free-heat-sinks");
            hangar.Select(index); await Frames();
        }

        // A fixed system ignores the right click and does not leave the hangar.
        var (fixedPanel, fixedBlock) = FindBlock(hangar, block => block.Kind is SlotKind.Engine or SlotKind.Actuator);
        await RightClick(BlockCentre(fixedPanel, fixedBlock));
        Check(hangar.Visible && !hangar.HasPendingChanges, "right-clicking a fixed system neither removes it nor leaves the hangar");

        var weapon = stock.Weapons.First(item => item.AmmoKind is null);
        var (panel, block) = FindBlock(hangar, item => item.ItemId == weapon.Id);
        var stored = StorageCount(hangar, weapon.Name);
        Check(panel._GetTooltip(panel.BlockRect(block).GetCenter()).Contains("Right-click to remove"), "removable items say how to remove them");
        Check(panel._GetTooltip(panel.BlockRect(block).GetCenter()).Contains(DefinitionText.WeaponStats(weapon)), "an installed weapon's tooltip gives its damage, heat, range and ammunition");
        await RightClick(BlockCentre(panel, block));
        Check(hangar.Visible && hangar.SelectedHasPendingChanges && panel.Blocks.All(item => item.ItemId != weapon.Id)
            && panel.Blocks.Sum(item => item.Length) == EquipmentRules.Capacity(panel.Location), "right-clicking a weapon removes it and frees its slots");
        Check(hangar.TonnageText.Text == HangarScreen.TonnageSummary(hangar.DisplayedMech) && hangar.DisplayedMech.Tons == stock.Tonnage - EquipmentRules.Tons(weapon.Kind)
            && StorageCount(hangar, weapon.Name) == stored + 1, "removal lowers the tonnage and shows the item in storage");
        Check(!hangar.ApplyButton.Disabled && !hangar.ResetButton.Disabled && hangar.RosterButtons[index].Text.EndsWith(" •", StringComparison.Ordinal)
            && mech.Spec == stock, "pending changes enable Apply and Reset, mark the mech button and leave the owned mech alone");

        // Pending changes stay with their mech while another is selected.
        var other = roster.Mechs.ToList().FindIndex(item => item.Lance == mech.Lance && item != mech);
        if (other >= 0) await Click(hangar.RosterButtons[other]); else { hangar.Select((index + 1) % roster.Mechs.Count); await Frames(); }
        Check(hangar.ApplyButton.Disabled && hangar.ResetButton.Disabled && hangar.HasPendingChanges, "another mech's buttons follow its own pending state");
        await Click(hangar.RosterButtons[index]);
        Check(hangar.SelectedHasPendingChanges && hangar.DisplayedMech.Spec.Weapons.All(item => item.Id != weapon.Id), "returning to a mech keeps its pending changes");
        await Click(hangar.ResetButton);
        Check(!hangar.HasPendingChanges && hangar.ApplyButton.Disabled && StorageCount(hangar, weapon.Name) == stored
            && hangar.LocationPanels.Values.Any(item => item.Blocks.Any(b => b.ItemId == weapon.Id)), "Reset restores the stock loadout and storage");

        // A simulated deployment uses the pending loadout and keeps it pending.
        hangar.Remove(weapon.Id); await Frames();
        await Click(hangar.DeploymentButton);
        Check(_app.Navigation.CurrentScreen == CommandScreen.Tactical && _app.Tactical.Roster.Mechs[index].Removed.Contains(weapon.Id)
            && !ReferenceEquals(_app.Tactical.Roster, roster), "a simulated deployment fields the pending loadout without warning");
        await Click(_app.Tactical.BackButton);
        Check(_app.Navigation.CurrentScreen == CommandScreen.Hangar && hangar.SelectedHasPendingChanges, "pending changes survive a simulated deployment");

        // Apply orders a refit; the loadout changes when it completes.
        Check(hangar.ApplyButton.TooltipText.Contains($"Remove {weapon.Name}") && hangar.ApplyButton.TooltipText.Contains("Refit · ")
            && hangar.ApplyButton.TooltipText.Contains("Starts today in a repair bay"), "Apply's tooltip lists the refit's work and days");
        await Click(hangar.ApplyButton);
        Check(mech.Repair is { Refit: true } && !mech.Removed.Contains(weapon.Id) && !hangar.HasPendingChanges && hangar.ApplyButton.Disabled
            && hangar.SelectedLocked && hangar.RepairText.Text.StartsWith("Refitting · completes", StringComparison.Ordinal)
            && hangar.CancelRepairButton.Text == "Cancel Refit" && HangarScreen.RosterNotice(mech) == "Refitting" && _app.HasUnsavedChanges,
            "Apply orders a refit, keeping the old loadout and locking the mech until it completes");
        await FinishRefit(mech);
        Check(mech.Removed.Contains(weapon.Id) && mech.Repair is null && !hangar.SelectedLocked
            && roster.Storage.Single(item => item.Id == StorageCatalog.WeaponId(weapon.Kind)).Count == stored + 1,
            "a finished refit commits the loadout and storage to the company");

        // Removing every bin a weapon uses marks it ⚠ and Apply asks first.
        var gun = stock.Weapons.First(item => item.AmmoKind is not null);
        foreach (var bin in stock.Ammo.Where(item => item.AmmoKind == gun.AmmoKind)) hangar.Remove(bin.Id);
        await Frames();
        var (gunPanel, gunBlock) = FindBlock(hangar, item => item.ItemId == gun.Id);
        Check(gunPanel.Suspect.Contains(gun.Id) && gunPanel._GetTooltip(gunPanel.BlockRect(gunBlock).GetCenter()).Contains("No compatible ammunition"),
            "a weapon without ammunition is marked ⚠");
        await Capture("hangar-loadout-suspect");
        await Click(hangar.ApplyButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Apply loadout?", "applying a loadout with ⚠ items asks first");
        await Click(DialogButton("Cancel"));
        Check(!_app.Dialog.Visible && hangar.SelectedHasPendingChanges, "cancelling keeps the changes pending");
        await Click(hangar.ApplyButton); await Click(DialogButton("Apply anyway"));
        Check(!hangar.HasPendingChanges && mech.Repair is { Refit: true }, "Apply anyway orders the refit");
        await FinishRefit(mech);
        Check(mech.Spec.Ammo.All(item => item.AmmoKind != gun.AmmoKind), "the refit commits the loadout");

        // Leaving with pending changes warns; staying keeps them, abandoning discards them.
        hangar.Remove(gun.Id); await Frames();
        await Click(hangar.BackButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Unapplied changes" && hangar.Visible, "leaving with pending changes warns");
        await Click(DialogButton("Stay in hangar"));
        Check(_app.Navigation.CurrentScreen == CommandScreen.Hangar && hangar.SelectedHasPendingChanges, "staying keeps the pending changes");
        await PressKey(Key.Escape);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Unapplied changes", "Escape warns too");
        await Click(DialogButton("Abandon changes and leave"));
        Check(_app.Office.Visible && !hangar.HasPendingChanges && mech.Spec.Weapons.Any(item => item.Id == gun.Id), "abandoning leaves without changing the mech");
        await Click(_app.Office.HangarButton);
    }

    /// <summary>Starts dragging a storage line with the mouse, leaving the button held over the given point.</summary>
    private async Task<HangarStorageLine> StartStorageDrag(HangarScreen hangar, string storageId, Vector2 over, bool market = false)
    {
        var line = (market ? hangar.MarketList : hangar.StorageList).GetChildren().OfType<HangarStorageLine>().Single(item => item.Item.Id == storageId);
        Node scroll = line;
        while (scroll is not ScrollContainer) scroll = scroll.GetParent();
        ((ScrollContainer)scroll).EnsureControlVisible(line); await Frames();
        var from = line.GetGlobalRect().GetCenter();
        MouseMotion(from, Vector2.Zero); MouseButton(from, Godot.MouseButton.Left, true); await Frames();
        MouseMotion(from + new Vector2(20, 0), new Vector2(20, 0)); await Frames();
        MouseMotion(over, over - from - new Vector2(20, 0)); await Frames();
        return line;
    }

    /// <summary>Dragging spares from storage onto location panels, drop feedback, cancelling, and the over-tonnage warning.</summary>
    private async Task TestHangarInstall()
    {
        var hangar = _app.Hangar; var roster = _app.State.Roster!;
        GetWindow().Size = new Vector2I(1440, 900); await Frames();
        var index = roster.Mechs.ToList().FindIndex(mech => mech.Removed.IsEmpty && mech.Spec.Weapons.Any(item => EquipmentRules.Slots(item.Kind) <= EquipmentRules.Capacity(item.Location)
            && Loadout.FreeMounts(Loadout.Strip(mech.Spec, new HashSet<string> { item.Id }), item.Location, WeaponMounts.ClassOf(item.Kind)) > 0));
        hangar.Select(index); await Frames();
        var stock = hangar.SelectedMech.Spec;
        var weapon = stock.Weapons.First(item => EquipmentRules.Slots(item.Kind) <= EquipmentRules.Capacity(item.Location)
            && Loadout.FreeMounts(Loadout.Strip(stock, new HashSet<string> { item.Id }), item.Location, WeaponMounts.ClassOf(item.Kind)) > 0);
        var storageId = StorageCatalog.WeaponId(weapon.Kind);
        hangar.Remove(weapon.Id); await Frames();
        var stored = StorageCount(hangar, weapon.Name);
        var target = hangar.LocationPanels[weapon.Location];

        // Escape cancels the drag without leaving the hangar; hidden panels reappear while dragging.
        await PressKey(Key.Space);
        Check(!hangar.Board.Visible, "Space hides the panels before the drag");
        await StartStorageDrag(hangar, storageId, hangar.Board.GetGlobalRect().GetCenter());
        Check(GetViewport().GuiIsDragging() && hangar.Board.Visible && target.DragItem == storageId && target.DropProblem is null
            && hangar.LocationPanels.Values.Any(panel => panel.DropProblem is not null), "dragging a spare shows the panels, marking where it can go and why not");
        await Capture("hangar-install-drag");
        await PressKey(Key.Escape);
        MouseButton(target.GetGlobalRect().GetCenter(), Godot.MouseButton.Left, false); await Frames();
        Check(!GetViewport().GuiIsDragging() && _app.Navigation.CurrentScreen == CommandScreen.Hangar && !_app.Dialog.Visible
            && StorageCount(hangar, weapon.Name) == stored && target.DragItem is null, "Escape cancels the drag and stays in the hangar");

        // Dropping on a panel installs the spare in its first empty slots.
        await StartStorageDrag(hangar, storageId, target.GetGlobalRect().GetCenter());
        MouseButton(target.GetGlobalRect().GetCenter(), Godot.MouseButton.Left, false); await Frames();
        var installed = hangar.SelectedPlan.Installed.SingleOrDefault();
        Check(installed is not null && installed.StorageId == storageId && installed.Location == weapon.Location
            && target.Blocks.Last(block => block.Kind != SlotKind.Empty).ItemId == installed.Id && StorageCount(hangar, weapon.Name) == stored - 1
            && hangar.SelectedHasPendingChanges, "dropping a spare on a panel installs it as a pending change");

        // Taking a pending spare out returns it to storage.
        var (panel, block) = FindBlock(hangar, item => item.ItemId == installed!.Id);
        await RightClick(BlockCentre(panel, block));
        Check(hangar.SelectedPlan.Installed.IsEmpty && StorageCount(hangar, weapon.Name) == stored, "right-clicking a pending spare returns it to storage");

        // The freed mount is labelled on an empty slot; a bin dropped on it covers that mount.
        var mountSlot = target.Blocks.First(item => target.MountAt(item) is not null);
        var type = target.MountAt(mountSlot)!.Value;
        Check(target.MountAt(target.Blocks.First(item => item.Kind == SlotKind.Empty)) == target.Mounts.Free[0]
            && target._GetTooltip(target.BlockRect(mountSlot).GetCenter()).StartsWith($"{type} mount\nFree mounts here: ", StringComparison.Ordinal),
            "empty slots are labelled with the location's free weapon mounts");
        var cover = roster.Storage.Select(item => item.Id).First(id => id.StartsWith("ammo:", StringComparison.Ordinal));
        // Rendered runs place drops at the real cursor rather than the injected one, so drop straight onto the slot.
        target._DropData(target.BlockRect(mountSlot).GetCenter(), new HangarDragItem(cover, false)); await Frames();
        var covering = hangar.SelectedPlan.Installed.SingleOrDefault();
        Check(covering is not null && covering.Mount == type && target.Mounts.Covered[covering.Id].Contains(type)
            && target._GetTooltip(target.BlockRect(target.Blocks.Single(item => item.ItemId == covering.Id)).GetCenter()).Contains($"Covering a"),
            "a bin dropped on a mount slot covers that mount");
        await Capture("hangar-covered-mount");
        await Click(hangar.ResetButton);

        // Going over tonnage warns in yellow, and beyond 20% in red with Apply disabled.
        var bin = roster.Storage.Select(item => item.Id).First(id => id.StartsWith("ammo:", StringComparison.Ordinal));
        var room = hangar.LocationPanels.First(pair => hangar.InstallProblem(bin, pair.Key) is null).Key;
        Color WarningColor() => hangar.TonnageWarningText.GetThemeColor("font_color");
        Check(!hangar.TonnageWarningText.Visible && hangar.Install(bin, room), "a bin installs in a location with room");
        await Frames();
        Check(hangar.TonnageWarningText.Visible && hangar.TonnageWarningText.Text == "⚠ Over Tonnage" && WarningColor() == HangarLocationPanel.Warning
            && hangar.TonnageText.GetThemeColor("font_color") == HangarLocationPanel.Warning && !hangar.ApplyButton.Disabled
            && hangar.TonnageWarningText.TooltipText == HangarScreen.TonnageDetails(hangar.DisplayedMech)
            && hangar.TonnageWarningText.MouseFilter != Control.MouseFilterEnum.Ignore
            && hangar.SpeedText.Text == HangarScreen.SpeedSummary(hangar.DisplayedMech.Spec) && hangar.SpeedText.Text != HangarScreen.SpeedSummary(hangar.SelectedMech.Definition),
            "a mech a ton over warns in yellow, shows its lower speed and can apply");
        await Capture("hangar-over-tonnage");
        foreach (var id in roster.Storage.Select(item => item.Id).OrderByDescending(id => StorageCatalog.Describe(id)!.Tons).ToArray())
            foreach (var location in UnitLocations.Mech)
                while (!hangar.SelectedOverTonnageLimit && hangar.InstallProblem(id, location) is null && hangar.Install(id, location)) { }
        await Frames();
        Check(hangar.SelectedOverTonnageLimit && hangar.ApplyButton.Disabled && !hangar.ResetButton.Disabled && WarningColor() == HangarLocationPanel.Destroyed
            && hangar.TonnageText.GetThemeColor("font_color") == HangarLocationPanel.Destroyed && hangar.TonnageWarningText.Text == "⚠ Over Tonnage"
            && hangar.ApplyButton.TooltipText.StartsWith("More than 20% over tonnage (max ", StringComparison.Ordinal),
            "a mech more than 20% over tonnage warns in red and cannot apply");
        await Capture("hangar-over-tonnage-limit");
        await Click(hangar.ResetButton);
        Check(!hangar.TonnageWarningText.Visible && !hangar.HasPendingChanges, "Reset clears the tonnage warning");
        hangar.Remove(stock.Weapons.First(item => item.AmmoKind is null).Id); await Frames();
        Check(hangar.TonnageWarningText.Visible && hangar.TonnageWarningText.Text == "⚠ Under Tonnage" && WarningColor() == HangarLocationPanel.Warning
            && !hangar.ApplyButton.Disabled, "a lightened mech warns Under Tonnage in yellow and can apply");
        await Capture("hangar-under-tonnage");
        await Click(hangar.ResetButton);

        // An item taken out can go back in elsewhere in the same refit, but reaches storage for other mechs only when the refit completes.
        var spares = roster.Stored(storageId);
        roster.Store(storageId, -spares); hangar.Refresh(); await Frames();
        hangar.Remove(weapon.Id); await Frames();
        Check(StorageCount(hangar, weapon.Name) == 1, "an item taken out shows in storage for its own mech");
        var otherMech = roster.Mechs.ToList().FindIndex(item => item != hangar.SelectedMech && item.Repair is null);
        hangar.Select(otherMech); await Frames();
        Check(StorageCount(hangar, weapon.Name) == 0 && hangar.InstallProblem(storageId, weapon.Location) == "None in storage",
            "an item taken out of another mech is not in storage until that refit completes");
        hangar.Select(index); await Frames();
        Check(hangar.Install(storageId, weapon.Location) && StorageCount(hangar, weapon.Name) == 0 && !hangar.ApplyButton.Disabled,
            "an item taken out installs back into its own mech");
        // Apply refuses a refit storage can no longer supply, as when a co-op player's refit took the last spare.
        var spareBin = roster.Storage.Select(item => item.Id).First(id => id.StartsWith("ammo:", StringComparison.Ordinal) && hangar.LocationPanels.Keys.Any(location => hangar.InstallProblem(id, location) is null));
        var bins = roster.Stored(spareBin);
        Check(hangar.Install(spareBin, hangar.LocationPanels.Keys.First(location => hangar.InstallProblem(spareBin, location) is null)), "a spare bin installs");
        roster.Store(spareBin, -bins); hangar.Refresh(); await Frames();
        Check(hangar.ApplyButton.Disabled && hangar.ApplyButton.TooltipText == $"Not enough {StorageCatalog.Describe(spareBin)!.Name} in storage",
            "Apply is disabled while storage lacks a spare the loadout installs");
        roster.Store(spareBin, bins); hangar.Remove(hangar.SelectedPlan.Installed.Single(item => item.StorageId == spareBin).Id); await Frames();
        var movingMech = hangar.SelectedMech;
        await Click(hangar.ApplyButton);
        if (_app.Dialog.Visible) await Click(DialogButton("Apply anyway"));
        Check(movingMech.Repair is { Refit: true, Parts: null } && roster.Stored(storageId) == 0 && !hangar.HasPendingChanges,
            "Apply orders a refit moving an item without a spare in storage");
        _app.State.CancelRepair(movingMech.Id); roster.Store(storageId, spares); hangar.Refresh(); await Frames();
    }

    /// <summary>The Inventory and Market tabs, buying by dragging from the market, paying on Apply, and no market in transit.</summary>
    private async Task TestHangarMarket()
    {
        var hangar = _app.Hangar; var roster = _app.State.Roster!;
        GetWindow().Size = new Vector2I(1440, 900); await Frames();
        Check(hangar.StorageTabs.GetTabTitle(0) == "Inventory" && hangar.StorageTabs.GetTabTitle(1) == "Market"
            && !StorageTexts(hangar).Contains("STORAGE"), "the left column has Inventory and Market tabs");
        // Earlier tests commit changes to at most one mech, and stock items cannot be put back, so use any untouched mech.
        // Each carries ammunition or an energy weapon; taking either out leaves no weapon short of ammunition.
        var index = roster.Mechs.ToList().FindIndex(mech => mech.Removed.IsEmpty && mech.Installed.IsEmpty && Loadout.Suspect(mech.Spec).Count == 0);
        Check(index >= 0, "the drafted company keeps an untouched mech for the market checks");
        hangar.Select(index); hangar.StorageTabs.CurrentTab = HangarScreen.MarketTab; await Frames();
        var state = _app.State; var home = state.Travel.OrbitSystemId;
        Check(state.OrbitMarket is { Count: 50 } && hangar.MarketText.Text.StartsWith($"{StarChart.Instance[home].Name} market · 50 items\nRegressed · Developing\n", StringComparison.Ordinal),
            "opening the Market tab stocks the market and names its ratings");
        var mech = hangar.SelectedMech;
        bool Sold(string id) => MarketTuning.Spec(id)!.Value.Tech <= TechLevel.Regressed;
        var (stock, bin) = mech.Spec.Ammo.Where(item => Sold(StorageCatalog.AmmoId(item.AmmoKind))).Select(item => ((item.Id, item.Location), StorageCatalog.AmmoId(item.AmmoKind)))
            .Concat(mech.Spec.Weapons.Where(item => EquipmentRules.Group(item.Kind) == StorageGroup.Energy && Sold(StorageCatalog.WeaponId(item.Kind)))
                .Select(item => ((item.Id, item.Location), StorageCatalog.WeaponId(item.Kind)))).First();
        var sink = StorageCatalog.HeatSinkId(HeatSinkKind.Single);
        state.PlaceMarket(new MarketSnapshot(home, state.Date, [.. new[] { new StorageEntry(bin, 2), new StorageEntry(sink, 3) }.OrderBy(item => item.Id, StringComparer.Ordinal)]));
        hangar.Refresh(); await Frames();
        HangarStorageLine[] Lines() => [.. hangar.MarketList.GetChildren().OfType<HangarStorageLine>()];
        HangarStorageLine? Line(string id) => Lines().SingleOrDefault(line => line.Item.Id == id);
        var price = EquipmentMarket.Price(bin);
        Check(Lines().Length == 2 && Line(bin) is { Count: 2 } binLine && binLine.Price == price && Line(sink)!.Count == 3
            && binLine.TooltipText.Contains("Drag onto a location to buy and install\nRight-click to buy into Inventory", StringComparison.Ordinal),
            "the market lists what it holds, how many and the price");
        var gun = StorageCatalog.WeaponId(WeaponKind.AC10);
        state.PlaceMarket(new MarketSnapshot(home, state.Date, [.. new[] { new StorageEntry(bin, 2), new StorageEntry(sink, 3), new StorageEntry(gun, 1) }.OrderBy(item => item.Id, StringComparer.Ordinal)]));
        hangar.Refresh(); await Frames();
        Check(Line(gun)?.TooltipText.StartsWith($"{StorageCatalog.Describe(gun)!.Name}\n{DefinitionText.WeaponDetails(gun)}\nDrag onto a location to buy", StringComparison.Ordinal) == true
            && Line(gun)!.TooltipText.Contains($"Ammo: {StorageCatalog.Bin(AmmoKind.AC10)!.Name}") && !Line(sink)!.TooltipText.Contains("Range "),
            "a market weapon's tooltip gives its mass, damage, heat, range and ammunition");
        state.PlaceMarket(new MarketSnapshot(home, state.Date, [.. new[] { new StorageEntry(bin, 2), new StorageEntry(sink, 3) }.OrderBy(item => item.Id, StringComparer.Ordinal)]));
        hangar.Refresh(); await Frames();
        var name = StorageCatalog.Describe(bin)!.Name;
        hangar.Remove(stock.Id); await Frames();
        var stored = StorageCount(hangar, name); var cash = state.Cash; var target = hangar.LocationPanels[stock.Location];
        await StartStorageDrag(hangar, bin, target.GetGlobalRect().GetCenter(), market: true);
        Check(target.DragItem == bin && target.DragPurchase && target.DropProblem is null, "dragging a market line marks where it can be bought");
        MouseButton(target.GetGlobalRect().GetCenter(), Godot.MouseButton.Left, false); await Frames();
        var bought = hangar.SelectedPlan.Installed.SingleOrDefault();
        Check(bought is not null && hangar.SelectedPurchases.SequenceEqual([bin]) && StorageCount(hangar, name) == stored && state.Cash == cash
            && hangar.MarketText.Text.Contains($"Pending purchases {HangarScreen.Money(price)}") && hangar.ApplyButton.TooltipText.EndsWith($"\nBuys 1 item · {HangarScreen.Money(price)}", StringComparison.Ordinal)
            && Line(bin)!.Count == 1, "dropping a market line installs it as a pending purchase, held back from the market");
        var (panel, block) = FindBlock(hangar, item => item.ItemId == bought!.Id);
        Check(panel._GetTooltip(panel.BlockRect(block).GetCenter()).Contains($"Pending purchase · {HangarScreen.Money(price)}"), "a pending purchase says so");
        await Capture("hangar-market");
        await RightClick(BlockCentre(panel, block));
        Check(hangar.SelectedPurchases.Count == 0 && StorageCount(hangar, name) == stored && Line(bin)!.Count == 2, "taking out a pending purchase cancels it");

        Check(hangar.Install(bin, stock.Location, purchase: true), "a market item installs by code too");
        hangar.Cash = 0; hangar.Refresh(); await Frames();
        Check(hangar.ApplyButton.Disabled && hangar.ApplyButton.TooltipText.Contains("\nNot enough C-bills", StringComparison.Ordinal), "unaffordable purchases cannot be applied");
        hangar.Cash = state.Cash; hangar.Refresh(); await Frames();
        state.OrbitMarket!.Sell([bin, bin]); hangar.Refresh(); await Frames();
        Check(hangar.ApplyButton.Disabled && hangar.ApplyButton.TooltipText == $"Only 0 {name} left in the market", "purchases beyond the market's stock cannot be applied");
        state.PlaceMarket(new MarketSnapshot(home, state.Date, [.. new[] { new StorageEntry(bin, 2), new StorageEntry(sink, 3) }.OrderBy(item => item.Id, StringComparer.Ordinal)]));
        hangar.Refresh(); await Frames();
        var before = roster.Storage.SingleOrDefault(item => item.Id == bin)?.Count ?? 0;
        await Click(hangar.ApplyButton);
        Check(!hangar.HasPendingChanges && state.Cash == cash - price && hangar.Cash == cash - price && mech.Repair is { Refit: true }
            && (roster.Storage.SingleOrDefault(item => item.Id == bin)?.Count ?? 0) == before && hangar.MarketText.Text.Contains("Pending purchases 0 C-bills")
            && state.OrbitMarket!.Stock(bin) == 1, "Apply pays for the purchase at once and takes it from the market, reserved for the refit");
        await FinishRefit(mech);
        // Days passing may restock the market; put back the stock the checks below expect.
        state.PlaceMarket(new MarketSnapshot(home, state.Date, [.. new[] { new StorageEntry(bin, 1), new StorageEntry(sink, 3) }.OrderBy(item => item.Id, StringComparer.Ordinal)]));
        hangar.Refresh(); await Frames();
        Check(mech.Installed.Length == 1 && roster.Storage.Single(item => item.Id == bin).Count == before + 1,
            "the finished refit installs the purchase; the removed item joins storage");

        hangar.Remove(mech.Installed[0].Id); hangar.Install(bin, stock.Location, purchase: true); await Frames();
        Check(!hangar.Install(bin, stock.Location, purchase: true) && hangar.InstallProblem(bin, stock.Location, purchase: true) == "None left in the market",
            "the market cannot sell more than it holds");
        await Click(hangar.ResetButton);
        Check(!hangar.HasPendingChanges && hangar.SelectedPurchases.Count == 0 && state.Cash == cash - price, "Reset cancels purchases at no cost");

        roster.Appoint(new("qm", "Test", "mara-vale", OfficerPost.Quartermaster, ["Wholesale Agreements"]));
        for (var i = 0; i < 2; i++)
            Check(hangar.LocationPanels.Keys.Any(location => hangar.Install(sink, location, purchase: true)), "install a pending wholesale heat sink");
        var sinkId = hangar.SelectedPlan.Installed.First(item => item.StorageId == sink).Id;
        var (sinkPanel, sinkBlock) = FindBlock(hangar, item => item.ItemId == sinkId);
        Check(hangar.SelectedPurchaseCost == EquipmentMarket.Price(sink) * 2 * 9 / 10
            && sinkPanel._GetTooltip(sinkPanel.BlockRect(sinkBlock).GetCenter()).Contains($"Wholesale · 2 for {HangarScreen.Money(hangar.SelectedPurchaseCost)}"),
            "a pending item's tooltip includes the wholesale price for the whole group");
        roster.DismissOfficer("qm");
        await Click(hangar.ResetButton);

        // Right-click buys into Inventory at once; Shift buys up to five.
        var sinks = roster.Stored(sink); cash = state.Cash;
        await RightClick(Line(sink)!.GetGlobalRect().GetCenter());
        Check(roster.Stored(sink) == sinks + 1 && state.Cash == cash - EquipmentMarket.Price(sink) && Line(sink)!.Count == 2 && hangar.Visible,
            "right-clicking a market line buys one into Inventory");
        Check(hangar.FundsText.Text == HangarScreen.Money(state.Cash), "the funds panel shows the cash left after buying");
        Check(hangar.BuyToStorage(sink, bulk: true) && roster.Stored(sink) == sinks + 3 && Line(sink) is null, "Shift buys as many as are left, up to five");
        Check(!hangar.BuyToStorage(sink), "nothing is bought once the market has none");

        hangar.Open(roster, null, state.Cash); await Frames();
        Check(Lines().Length == 0 && hangar.MarketList.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text == "No market while in transit")
            && hangar.InstallProblem(bin, stock.Location, purchase: true) == "No market here", "there is no market in transit");
        hangar.Open(roster, state.Travel.OrbitSystemId, state.Cash); hangar.StorageTabs.CurrentTab = 0; await Frames();
    }

    /// <summary>Armor −/+ buttons on every location's armor bars, Shift for ten points, and the torsos' rear armor bar.</summary>
    /// <summary>Repair Armor and Repair All: estimates, ordering, the locked loadout, the roster line and cancelling.</summary>
    private async Task TestHangarRepair()
    {
        var hangar = _app.Hangar;
        GetWindow().Size = new Vector2I(1440, 900); await Frames();
        hangar.Select(0); await Frames();
        var mech = hangar.SelectedMech;
        Check(hangar.RepairArmorButton.Visible && hangar.RepairArmorButton.Disabled && hangar.RepairAllButton.Disabled
            && hangar.RepairArmorButton.TooltipText == "No armor to repair" && !hangar.CancelRepairButton.Visible, "an intact mech has nothing to repair");
        CampaignChecks.Damage(mech, damaged: 1); hangar.Refresh(); await Frames();
        var armor = hangar.SelectedRepair(RepairScope.Armor)!; var all = hangar.SelectedRepair(RepairScope.All)!;
        await Capture("hangar-repair-ready");
        Check(!hangar.RepairArmorButton.Disabled && !hangar.RepairAllButton.Disabled && hangar.RepairArmorButton.TooltipText.StartsWith(HangarScreen.RepairDetails(armor), StringComparison.Ordinal)
            && hangar.RepairAllButton.TooltipText.StartsWith(HangarScreen.RepairDetails(all), StringComparison.Ordinal) && all.Cost > armor.Cost,
            "a damaged mech's repair buttons quote days and C-bills");
        Check(hangar.SummaryPanel.GetGlobalRect().Encloses(hangar.RepairAllButton.GetGlobalRect()), "the repair buttons fit the summary");
        var cash = _app.State.Cash;
        await Click(hangar.RepairArmorButton);
        Check(mech.UnderRepair && _app.State.Cash == cash - armor.Cost && hangar.Cash == _app.State.Cash && !hangar.RepairArmorButton.Visible
            && hangar.RepairText.Visible && hangar.RepairText.Text.StartsWith("Under repair · completes ", StringComparison.Ordinal) && hangar.CancelRepairButton.Visible
            && hangar.RosterButtons[0].Text.EndsWith("\nUnder Repair", StringComparison.Ordinal), "Repair Armor starts the repair, pays and shows its completion");
        await Capture("hangar-repair");
        Check(hangar.InstallProblem(StorageCatalog.HeatSinkId(mech.Spec.HeatSinkType), MechLocation.LeftArm) == "Under repair" && !hangar.ChangeArmor(MechLocation.LeftArm, false, -1)
            && !hangar.SelectedHasPendingChanges, "a mech under repair cannot change its loadout");
        await Click(hangar.CancelRepairButton);
        Check(_app.Dialog.Visible && _app.Dialog.Heading == "Cancel repair?", "cancelling started work asks first");
        await Click(DialogButton("Keep repairing"));
        Check(!_app.Dialog.Visible && mech.UnderRepair, "keeping the repair changes nothing");
        await Click(hangar.CancelRepairButton); await Click(DialogButton("Cancel repair"));
        Check(mech.Repair is null && mech.ArmorDamaged && _app.State.Cash == cash - armor.Cost && hangar.RepairAllButton.Visible
            && hangar.RosterButtons[0].Text.EndsWith("\nSystems Damaged", StringComparison.Ordinal), "cancelling started work keeps the damage and the payment");
    }

    private async Task TestHangarArmor()
    {
        var hangar = _app.Hangar;
        GetWindow().Size = new Vector2I(1440, 900); await Frames();
        hangar.Select(0); await Frames();
        var torso = hangar.LocationPanels[MechLocation.CenterTorso]; var arm = hangar.LocationPanels[MechLocation.LeftArm];
        Check(torso.HasRear && torso.Header == HangarLocationPanel.HeaderFor(MechLocation.CenterTorso) && torso.Header > arm.Header && !arm.HasRear
            && torso.ArmorBar(true).Position.Y > torso.ArmorBar(false).Position.Y && torso.StructureBar.Position.Y > torso.ArmorBar(true).Position.Y,
            "torsos show a rear armor bar beneath the front one; arms do not");
        Check(arm._GetTooltip(arm.ArmorButton(false, true).GetCenter()).StartsWith("Add 1 armor point", StringComparison.Ordinal)
            && torso._GetTooltip(torso.ArmorButton(true, false).GetCenter()).StartsWith("Remove 1 rear armor point", StringComparison.Ordinal),
            "armor buttons say what they do");
        int Front(MechLocation location) => hangar.DisplayedMech.Spec.Locations.Single(item => item.Location == location).Armor;
        int Rear(MechLocation location) => hangar.DisplayedMech.Spec.Locations.Single(item => item.Location == location).RearArmor;
        async Task Press(HangarLocationPanel panel, bool rear, bool plus, bool shift = false)
        {
            var at = panel.GetGlobalTransformWithCanvas() * panel.ArmorButton(rear, plus).GetCenter();
            MouseMotion(at, Vector2.Zero);
            foreach (var pressed in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton { Position = ToWindow(at), GlobalPosition = ToWindow(at), ButtonIndex = Godot.MouseButton.Left, Pressed = pressed, ShiftPressed = shift });
            await Frames();
        }
        var armStock = hangar.SelectedMech.Spec.Locations.Single(item => item.Location == MechLocation.LeftArm); var tons = hangar.SelectedMech.Tons;
        await Press(arm, false, false);
        Check(Front(MechLocation.LeftArm) == armStock.Armor - 10 && hangar.SelectedHasPendingChanges
            && hangar.TonnageText.Text == HangarScreen.TonnageSummary(hangar.DisplayedMech) && Mathf.IsEqualApprox(hangar.DisplayedMech.Tons, tons - 1 / 16f),
            "− takes off a point of armor and its mass, as a pending change");
        await Press(arm, false, true);
        Check(Front(MechLocation.LeftArm) == armStock.Armor && !hangar.SelectedHasPendingChanges, "+ puts the point back, and armor back at stock clears the pending change");
        var torsoStock = hangar.SelectedMech.Spec.Locations.Single(item => item.Location == MechLocation.CenterTorso);
        await Press(torso, false, false, shift: true);
        Check(Front(MechLocation.CenterTorso) == Math.Max(0, torsoStock.Armor - 100), "Shift − takes off ten points");
        await Press(torso, false, true, shift: true);
        Check(Front(MechLocation.CenterTorso) == Math.Min(Math.Max(0, torsoStock.Armor - 100) + 100, EquipmentRules.ArmorLimit(torsoStock) - torsoStock.RearArmor),
            "Shift + puts ten points on");
        await Click(hangar.ResetButton);
        await Press(torso, true, false);
        Check(Rear(MechLocation.CenterTorso) == Math.Max(0, torsoStock.RearArmor - 10) && Front(MechLocation.CenterTorso) == torsoStock.Armor, "the rear bar's buttons change rear armor only");
        var limit = EquipmentRules.ArmorLimit(torsoStock);
        for (var i = 0; i < limit / 100 + 1; i++) await Press(torso, false, true, shift: true);
        Check(Front(MechLocation.CenterTorso) + Rear(MechLocation.CenterTorso) == limit, "armor stops at the location's limit");
        Check(torso.Blocks.Where(block => block.Kind == SlotKind.Weapon).All(block =>
                torso.BlockColor(block) == HangarLocationPanel.MountColor(WeaponMounts.ClassOf(hangar.DisplayedMech.Spec.Weapons.Single(item => item.Id == block.ItemId).Kind)))
            && hangar.StorageList.GetChildren().OfType<HangarStorageLine>().All(line => line.Color == HangarLocationPanel.StorageColor(line.Item)
                && line.GetThemeStylebox("panel") is StyleBoxFlat box && box.BorderColor == new Color(line.Color, .7f)),
            "weapons take their hardpoint colour and storage lines are drawn as coloured slots");
        await Capture("hangar-armor-edit");
        await Click(hangar.ResetButton);
        Check(!hangar.HasPendingChanges && Front(MechLocation.CenterTorso) == torsoStock.Armor, "Reset restores the armor");
    }

    /// <summary>The funds panel at the top of the hangar: its place, its colour against the next quarterly payment and its tooltip.</summary>
    private async Task TestHangarFunds()
    {
        var hangar = _app.Hangar; var state = _app.State;
        foreach (var size in new[] { new Vector2I(1440, 900), new Vector2I(900, 500) })
        {
            GetWindow().Size = size; await Frames();
            var funds = hangar.FundsPanel.GetGlobalRect(); var board = hangar.Board.GetGlobalRect();
            Control[] others = [hangar.StoragePanel, hangar.SummaryPanel, hangar.Board, hangar.TonnageWarningText];
            Check(hangar.FundsPanel.IsVisibleInTree() && hangar.GetGlobalRect().Encloses(funds) && funds.End.Y <= board.Position.Y
                && funds.Position.X >= board.Position.X - 1 && funds.End.X <= board.End.X + 1
                && others.All(other => !other.GetGlobalRect().Grow(-1).Intersects(funds.Grow(-1))),
                $"the funds panel sits above the blueprint, clear of the other panels, at {size}");
        }
        GetWindow().Size = new Vector2I(1440, 900); await Frames();
        Color Shown() => hangar.FundsText.GetThemeColor("font_color");
        var bill = state.ProjectedBill;
        Check(!state.PaymentPending && state.Cash >= bill && hangar.FundsText.Text == HangarScreen.Money(state.Cash) && Shown() == HangarScreen.FundsCovered,
            "the funds panel shows the company's cash in green when it covers the next quarterly payment");
        Check(hangar.FundsPanel.TooltipText == $"Next quarterly payment: {HangarScreen.Money(bill)} · due in {state.DaysUntilQuarter} days",
            "hovering the funds shows the next quarterly payment and the days until it is due");
        hangar.Cash = bill - 1; await Frames();
        Check(hangar.FundsInsufficient && Shown() == HangarScreen.FundsShort && hangar.FundsText.Text == HangarScreen.Money(bill - 1),
            "funds short of the next quarterly payment show in red");
        hangar.Cash = bill; await Frames();
        Check(!hangar.FundsInsufficient && Shown() == HangarScreen.FundsCovered, "funds exactly covering the payment show in green");
        // With a bill pending, the amount due now is the next payment.
        var due = state.NextQuarter;
        var salaries = state.Roster!.Salaries;
        var pending = Campaign.Restore(state.Snapshot() with
        {
            Date = due, NextQuarter = due.AddMonths(3), PaymentDue = Campaign.QuarterlyCharge + salaries, BilledSalaries = salaries,
            AccruedTransitDays = 0, BilledTransitDays = 0, DeferredDebt = 0, Bankrupt = false
        });
        hangar.Campaign = pending; hangar.Cash = pending.PaymentDue - 1; await Frames();
        Check(hangar.FundsPanel.TooltipText == $"Quarterly payment: {HangarScreen.Money(pending.PaymentDue)} · due now" && Shown() == HangarScreen.FundsShort,
            "a pending bill is the next payment, due now");
        hangar.Campaign = state; hangar.Cash = state.Cash; await Frames();
        Check(!hangar.MarketText.Text.Contains("Cash", StringComparison.Ordinal) && hangar.MarketText.Text.Contains("Pending purchases", StringComparison.Ordinal),
            "the Market tab no longer shows the company's cash");
    }

    /// <summary>Hangar layout, location panels, storage list and the blueprint's right-drag spin.</summary>
    private async Task TestHangarScreen()
    {
        var hangar = _app.Hangar;
        hangar.Select(0); var mech = hangar.SelectedMech;
        foreach (var size in new[] { new Vector2I(1440, 900), new Vector2I(900, 500) })
        {
            GetWindow().Size = size; await Frames();
            var board = hangar.Board.GetGlobalRect();
            var panels = hangar.LocationPanels.Values.ToArray();
            var inside = panels.All(panel => panel.GetGlobalRect().Position.X >= board.Position.X - 1 && panel.GetGlobalRect().End.X <= board.End.X + 1);
            var apart = panels.All(a => panels.All(b => a == b || !a.GetGlobalRect().Grow(-1).Intersects(b.GetGlobalRect().Grow(-1))));
            Check(inside && apart, $"location panels fit the blueprint without overlapping at {size}");
            Check(!hangar.StoragePanel.GetGlobalRect().Intersects(board) && !hangar.SummaryPanel.GetGlobalRect().Intersects(board)
                && hangar.StoragePanel.GetGlobalRect().End.X <= board.Position.X && hangar.SummaryPanel.GetGlobalRect().Position.X >= board.End.X,
                $"storage sits left and summary right of the blueprint at {size}");
            Check(hangar.GetGlobalRect().Encloses(hangar.DeploymentButton.GetGlobalRect()) && hangar.DeploymentButton.GetGlobalRect().Position.Y > board.End.Y
                && hangar.DeploymentButton.GetGlobalRect().End.X > hangar.RosterButtons[^1].GetGlobalRect().End.X,
                $"Simulate Deployment sits at the right of the mech buttons at {size}");
            var back = hangar.BackButton.GetGlobalRect(); var deploy = hangar.DeploymentButton.GetGlobalRect();
            var rosterScroll = hangar.RosterButtons[0].GetParent().GetParent<Control>().GetGlobalRect();
            Check(back.Position.Y > board.End.Y && back.End.X <= deploy.Position.X && back.Position.X >= rosterScroll.End.X
                && Mathf.IsEqualApprox(back.Position.Y, deploy.Position.Y),
                $"Back to office sits between the mech buttons and Simulate Deployment at {size}");
            var strip = hangar.RosterButtons[0]; var text = strip.Text; strip.Text = text + "\nInternals Damaged"; await Frames();
            Check(strip.GetCombinedMinimumSize().Y <= strip.CustomMinimumSize.Y && rosterScroll.Encloses(strip.GetGlobalRect()),
                $"a mech button with its damage line still fits the roster strip at {size}");
            strip.Text = text;
            if (size.X < HangarScreen.CompactWidth)
                Check(hangar.Compact && hangar.Board.GetVScrollBar().MaxValue > hangar.Board.Size.Y, "compact blueprint scrolls its location panels");
            else
                Check(panels.All(panel => board.Encloses(panel.GetGlobalRect().Grow(-1))), "full-size blueprint shows every location panel without scrolling");
            await Capture($"hangar-blueprint-{size.X}x{size.Y}");
        }
        GetWindow().Size = new Vector2I(1440, 900); await Frames();

        var torso = hangar.LocationPanels[MechLocation.LeftTorso];
        var state = mech.Locations.Single(item => item.Location == MechLocation.LeftTorso);
        var spec = mech.Spec.Locations.Single(item => item.Location == MechLocation.LeftTorso);
        Check(torso.ArmorText == $"Armor {state.Armor}/{spec.Armor}" && torso.RearText == $"Rear {state.RearArmor}/{spec.RearArmor}"
            && torso.StructureText == $"Structure {state.Structure}/{spec.Structure}" && torso.ArmorLimit == spec.Structure * 2
            && torso.ArmorInstalled == spec.Armor + spec.RearArmor && torso.StructureCurrent == state.Structure && torso.StructureMax == spec.Structure,
            "torso panel shows armor, rear armor, structure and the tonnage limit");
        Check(hangar.LocationPanels.All(pair => pair.Value.Blocks.Sum(block => block.Length) == EquipmentRules.Capacity(pair.Key)),
            "every location panel lists all of its critical slots");
        var weapon = torso.Blocks.Concat(hangar.LocationPanels.Values.SelectMany(panel => panel.Blocks)).First(block => block.Kind == SlotKind.Weapon);
        var owner = hangar.LocationPanels.Values.First(panel => panel.Blocks.Contains(weapon));
        var tooltip = owner._GetTooltip(owner.BlockRect(weapon).GetCenter());
        Check(tooltip.StartsWith(weapon.Name, StringComparison.Ordinal) && tooltip.Contains(" t · ") && tooltip.Contains("Operational"),
            "hovering a slot names the item with its mass, slots and condition");
        var (heat, cooling) = HangarScreen.CoolingRates(mech);
        Check(hangar.SpeedText.Text == HangarScreen.SpeedSummary(mech.Spec)
            && hangar.ArmorBar.Text == $"Armor {hangar.ArmorBar.Current:N0} / {mech.Spec.ArmorTotal:N0}" && hangar.StructureBar.Text.StartsWith("Structure ", StringComparison.Ordinal)
            && new[] { hangar.ArmorBar, hangar.StructureBar, hangar.CoolingBar }.All(bar => bar.Size.Y >= HangarConditionBar.Height)
            && hangar.CoolingBar.Text == HangarScreen.CoolingText(cooling / heat) && Mathf.IsEqualApprox(hangar.CoolingBar.Fraction, (float)Math.Min(1, cooling / heat))
            && hangar.CoolingBar.Warning == cooling > heat && hangar.CoolingBar.TooltipText.Contains("Heat generated") && hangar.CoolingBar.TooltipText.Contains("Heat sunk")
            && hangar.ArmorBar.Current == mech.Locations.Sum(item => item.Armor + item.RearArmor) && hangar.ArmorBar.Stock == mech.Spec.ArmorTotal
            && hangar.ArmorBar.Maximum == mech.Spec.Locations.Sum(EquipmentRules.ArmorLimit)
            && hangar.StructureBar.Current == mech.Locations.Sum(item => item.Structure) && hangar.StructureBar.Maximum == mech.Spec.StructureTotal,
            "summary shows speeds, armor and structure bars against the tonnage maximum, and cooling");
        var lines = StorageTexts(hangar).ToArray();
        Check(lines.Contains("ENERGY") && lines.Contains("AMMO") && lines.Contains("EQUIPMENT")
            && lines.Any(line => line.StartsWith("Heat Sink ×", StringComparison.Ordinal)) && !lines.Any(line => line.Contains(" t · ")),
            "storage lists grouped spare equipment by name and count");

        // A right click that stays put goes back; a drag spins the blueprint and springs back to front-on.
        var model = hangar.Preview.Model!;
        var at = hangar.Board.GetGlobalRect().GetCenter();
        MouseMotion(at, Vector2.Zero);
        MouseButton(at, Godot.MouseButton.Right, true); await Frames();
        MouseMotion(at + new Vector2(3, 4), new Vector2(3, 4)); await Frames();
        Check(hangar.Visible && model.Rotation.Y == 0, "a right press within five pixels neither leaves nor spins");
        MouseMotion(at + new Vector2(43, 4), new Vector2(40, 0)); await Frames();
        Check(hangar.Visible && Math.Abs(Mathf.RadToDeg(model.Rotation.Y) - 20) < .01f, "right drag spins the blueprint half a degree per pixel");
        MouseButton(at + new Vector2(43, 4), Godot.MouseButton.Right, false); await Frames();
        Check(hangar.Visible && _app.Navigation.CurrentScreen == CommandScreen.Hangar, "releasing a drag stays in the hangar");
        hangar.Preview._Process(.1);
        Check(model.Rotation.Y > 0 && model.Rotation.Y < Mathf.DegToRad(20), "released blueprint eases back toward the front");
        hangar.Preview._Process(.25);
        Check(model.Rotation.Y == 0 && hangar.Preview.Yaw == 0, "blueprint is front-on again within 0.3 seconds");
        await RightClick(BoardBackground(hangar));
        Check(_app.Office.Visible && !hangar.Visible, "a still right click returns to the office");
        await Click(_app.Office.HangarButton);

        // Space hides the location panels to show the model, without pressing the focused Back button.
        hangar.BackButton.GrabFocus(); await Frames();
        await PressKey(Key.Space);
        Check(hangar.Visible && !hangar.Board.Visible && hangar.Preview.IsVisibleInTree(), "Space hides the location panels and keeps the hangar open");
        await PressKey(Key.Space);
        Check(hangar.Board.Visible, "Space shows the location panels again");
        await PressKey(Key.Space); await Click(hangar.BackButton); await Click(_app.Office.HangarButton);
        Check(hangar.Board.Visible, "reopening the hangar shows the location panels");

        // Tab cycles the preview gait still → walking → running → standing up → still, without moving button focus.
        hangar.Preview.Gait = PreviewGait.Idle; hangar.BackButton.GrabFocus(); await Frames();
        foreach (var expected in new[] { PreviewGait.Walk, PreviewGait.Run, PreviewGait.StandUp, PreviewGait.Idle })
        {
            await PressKey(Key.Tab);
            Check(hangar.Preview.Gait == expected, $"Tab switches the hangar preview to {expected}");
            if (expected != PreviewGait.StandUp) continue;
            // The stand-up loop lies face down after the fall, then rises back upright.
            var preview = hangar.Preview; var previewModel = preview.Model!;
            preview._Process(CombatViewport.FallSeconds + MechPreview.StandUpLieSeconds / 2);
            var lying = previewModel.Rotation.X;
            preview._Process(MechPreview.StandUpLieSeconds / 2 + CombatViewport.RiseSeconds / 2);
            var rising = previewModel.Rotation.X;
            Check(Mathf.IsEqualApprox(lying, -Mathf.Pi / 2) && rising is > -Mathf.Pi / 2 + .05f and < -.05f,
                $"the stand-up preview lies face down, then gets up ({lying:0.00}, {rising:0.00})");
        }
        Check(hangar.Preview.Model!.Rotation.X == 0 && hangar.Preview.Model.Position == Vector3.Zero,
            "leaving the stand-up preview puts the mech back on its feet");
        Check(hangar.BackButton.HasFocus(), "Tab keeps focus on the focused hangar button");

        // Debug builds: F6 picks a hardpoint, F7 cycles its visual on the preview only.
        hangar.Select(0); await Frames();
        var owned = hangar.SelectedMech; var stock = hangar.Preview.Model!;
        var first = PreparedMechModels.Hardpoints(owned.Spec.Id)[0];
        await PressKey(Key.F6);
        Check(ReferenceEquals(stock, hangar.Preview.Model), "F6 selects a hardpoint without rebuilding the preview");
        await PressKey(Key.F7);
        var cycled = hangar.Preview.Model!;
        Check(!ReferenceEquals(stock, cycled) && !cycled.Mounts.Stock
            && cycled.Mounts.Visuals.GetValueOrDefault(first.Id) != stock.Mounts.Visuals.GetValueOrDefault(first.Id),
            "F7 rebuilds the preview with the selected hardpoint's next visual");
        Check(ReferenceEquals(owned, hangar.SelectedMech) && owned.Spec == DraftCatalog.Mech(owned.Spec.Id) && hangar.Preview.MountOverride is not null,
            "the debug mount cycle leaves the owned mech untouched");
        hangar.Refresh();
        Check(ReferenceEquals(cycled, hangar.Preview.Model), "refresh keeps the debug preview");
        hangar.Select(1); hangar.Select(0);
        Check(hangar.Preview.MountOverride is null && hangar.Preview.Model!.Mounts.Stock, "selecting another mech clears the debug preview");
    }

    /// <summary>The Mechs tab: the mech market's lines, viewing a mech for sale read-only, buying it, selling a mech with its
    /// confirmation, no market in transit, and a company with no mechs.</summary>
    private async Task TestHangarMechs()
    {
        var hangar = _app.Hangar; var state = _app.State; var roster = state.Roster!; var home = state.Travel.OrbitSystemId;
        GetWindow().Size = new Vector2I(1440, 900); await Frames();
        if (_app.Navigation.CurrentScreen != CommandScreen.Hangar) { _app.ShowHangar(); await Frames(); }
        Check(hangar.StorageTabs.GetTabTitle(HangarScreen.MechsTab) == "Mechs", "the left column has a Mechs tab");
        hangar.StorageTabs.CurrentTab = HangarScreen.MechsTab; await Frames();
        var name = StarChart.Instance[home].Name;
        Check(state.OrbitMechMarket is { Mechs.Count: >= 1 and <= 2 } stocked
            && hangar.MechMarketText.Text == $"{name} mech market · {stocked.Mechs.Count} {(stocked.Mechs.Count == 1 ? "mech" : "mechs")}\nDeveloping",
            "opening the Mechs tab stocks the mech market and names it");
        state.PlaceMechMarket(new(home, state.Date, [new("offer-1", "locust"), new("offer-2", "atlas")], 3)); hangar.Refresh(); await Frames();
        var headings = hangar.MechMarketList.GetChildren().OfType<Label>().Select(label => label.Text).ToArray();
        Check(hangar.MechOfferButtons.Count == 2 && hangar.MechOfferButtons[0].Text == "Locust LCT-1V · 20 t\n1,512,400 C-bills"
            && hangar.MechOfferButtons[1].Text == "Atlas AS7-D · 100 t\n9,626,000 C-bills" && headings.SequenceEqual(["LIGHT", "ASSAULT"]),
            "the Mechs tab lists each mech under its weight class with its tonnage and price");

        var owned = hangar.SelectedMech;
        await Click(hangar.MechOfferButtons[1]);
        Check(hangar.ViewedOffer?.MechId == "atlas" && hangar.Browsing && hangar.Preview.Visible && !hangar.PilotPicker.Visible && !hangar.SellButton.Visible
            && !hangar.RepairAllButton.IsVisibleInTree() && hangar.BuyButton.Visible && hangar.BuyButton.Text == "Buy · 9,626,000 C-bills"
            && hangar.BuyButton.Disabled && hangar.BuyButton.TooltipText == "Not enough C-bills" && hangar.ApplyButton.Disabled
            && hangar.LocationPanels.Values.All(panel => panel.ReadOnly) && hangar.TonnageText.Text == "100 / 100 t",
            "a mech for sale shows read-only in the bay, with Buy disabled when the company cannot afford it");
        Check(!hangar.ChangeArmor(MechLocation.CenterTorso, false, 1) && hangar.InstallProblem(StorageCatalog.HeatSinkId(HeatSinkKind.Single), MechLocation.CenterTorso) is not null,
            "a mech for sale cannot be changed");
        await Capture("hangar-mech-market");
        await Click(hangar.MechOfferButtons[0]);
        var lanceFull = roster.LanceMechs(Campaign.LeaderSlot).Count() >= ForceRoster.LanceSize;
        Check(hangar.ViewedOffer?.MechId == "locust" && !hangar.BuyButton.Disabled
            && hangar.BuyButton.TooltipText == (lanceFull ? "Joins the reserves with no pilot" : "Joins Lance 1 with no pilot"), "an affordable mech can be bought");
        var cash = state.Cash;
        await Click(hangar.BuyButton);
        Check(_app.Dialog.Visible && _app.Dialog.Body.StartsWith("Buy a new Locust LCT-1V (20 t) for 1,512,400 C-bills.", StringComparison.Ordinal), "buying asks first");
        await Click(DialogButton("Buy Mech"));
        var bought = roster.Mechs.Last();
        Check(bought.Definition.Id == "locust" && state.Cash == cash - 1_512_400 && hangar.Cash == state.Cash && hangar.SelectedMech == bought && !hangar.Browsing
            && hangar.MechOfferButtons.Count == 1 && bought.WarriorId is null && (lanceFull ? bought.Lance is null : bought.Lance == 0),
            "buying pays at once and the bay shows the new mech, unpiloted");

        await Click(hangar.MechOfferButtons[0]); hangar.StorageTabs.CurrentTab = 0; await Frames();
        Check(!hangar.Browsing && hangar.SelectedMech == bought && hangar.SellButton.Visible, "leaving the Mechs tab returns to the selected mech");
        hangar.StorageTabs.CurrentTab = HangarScreen.MechsTab; await Frames();
        await Click(hangar.MechOfferButtons[0]);
        state.OrbitMechMarket!.Sell("offer-2"); hangar.Refresh(); await Frames();
        Check(hangar.BuyButton.Disabled && hangar.BuyButton.TooltipText == "Already sold", "a mech someone else bought first cannot be bought");

        Check(hangar.SelectMech(bought.Id), "the bought mech can be selected again");
        await Frames();
        var quote = MechValue.Quote(bought);
        Check(hangar.SellButton.Visible && !hangar.SellButton.Disabled && hangar.SellButton.Text == $"Sell Mech · {HangarScreen.Money(quote.Price)}"
            && hangar.SellButton.TooltipText == $"Sells for {HangarScreen.Money(quote.Price)}", "Sell Mech shows the price, and its tooltip just the price");
        bought.ApplyBattle([.. bought.Locations.Select(item => item with { Armor = item.Armor / 2 })], [.. bought.Equipment]); hangar.Refresh(); await Frames();
        quote = MechValue.Quote(bought);
        await Click(hangar.SellButton);
        Check(_app.Dialog.Visible && _app.Dialog.Body.StartsWith(string.Join("\n", quote.Lines), StringComparison.Ordinal)
            && _app.Dialog.Body.Contains("After Repair All: ") && _app.Dialog.Body.EndsWith("The sale cannot be undone.", StringComparison.Ordinal),
            "selling asks first, with the price worked out");
        await Click(DialogButton("Cancel"));
        Check(roster.Mechs.Contains(bought), "cancelling keeps the mech");
        cash = state.Cash; var count = roster.Mechs.Count;
        await Click(hangar.SellButton); await Click(DialogButton("Sell Mech"));
        Check(!roster.Mechs.Contains(bought) && roster.Mechs.Count == count - 1 && state.Cash == cash + quote.Price && hangar.Cash == state.Cash
            && hangar.RosterButtons.Count == roster.Mechs.Count && hangar.HasMechs, "selling pays the quoted price and the mech leaves the bay");

        hangar.Open(roster, null, state.Cash); await Frames();
        Check(hangar.SellButton.Disabled && hangar.SellButton.TooltipText == "Mechs can only be sold in orbit"
            && hangar.MechMarketList.GetChildren().OfType<Label>().Any(label => label.Text == "No mech market while in transit"), "there is no mech market or sale in transit");

        // A company with no mechs opens on the mech market and can still buy one.
        var empty = ForceRoster.Restore(roster.Snapshot() with { Mechs = [] }, state.Date);
        hangar.StorageTabs.CurrentTab = 0;
        hangar.Open(empty, home, state.Cash); await Frames();
        Check(!hangar.HasMechs && hangar.Browsing && hangar.StorageTabs.CurrentTab == HangarScreen.MechsTab && !hangar.Preview.Visible
            && hangar.SummaryPanel.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text == "No BattleMechs")
            && hangar.QuickLaunchButton.Disabled && hangar.DeploymentButton.Disabled && hangar.RosterButtons.Count == 0,
            "a company with no mechs shows an empty bay and opens on the Mechs tab");
        state.PlaceMechMarket(new(home, state.Date, [new("offer-3", "locust")], 4)); hangar.Refresh(); await Frames();
        await Click(hangar.MechOfferButtons[0]);
        Check(hangar.Browsing && hangar.Preview.Visible && !hangar.BuyButton.Disabled && hangar.BuyButton.TooltipText == "Joins Lance 1 with no pilot",
            "a company with no mechs can view and buy one");
        hangar.Open(roster, home, state.Cash); hangar.StorageTabs.CurrentTab = 0; await Frames();
    }
}
