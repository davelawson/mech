using Godot;

namespace Mech.Tests;

/// <summary>Combat vehicles in battle (docs/combat/vehicles.md): their catalog, hit locations, damage, criticals, motive damage, turret
/// and terrain.</summary>
internal static partial class CombatChecks
{
    private static CombatUnit StockUnit(string id, MechSpec spec, CombatSide side, Vector2 at) => new(id, spec,
        MissionTuning.EnemyPilot(WarriorExperience.Sergeant, 1), side,
        spec.Locations.Select(item => new LocationCondition(item.Location, item.Armor, item.RearArmor, item.Structure)),
        spec.Weapons.Select(item => item.Id).Concat(spec.Components.Select(item => item.Id)).Concat(spec.Ammo.Select(item => item.Id))
            .Select(item => new EquipmentCondition(item, ComponentCondition.Operational)),
        spec.Ammo.Select(item => new AmmoCondition(item.Id, item.Shots)), at, side == CombatSide.Friendly ? 0 : null);

    /// <summary>A stock mech at the origin facing east against a vehicle <paramref name="distance"/> metres east facing west.</summary>
    private static CombatSimulation VehicleBattle(string vehicle, string mech = "griffin", float distance = 240, BattlefieldTerrain? terrain = null)
    {
        var sim = new CombatSimulation([StockUnit("mech-1", DraftCatalog.Mech(mech), CombatSide.Friendly, Vector2.Zero),
            StockUnit("enemy-1", VehicleCatalog.Vehicle(vehicle), CombatSide.Enemy, new(distance, 0))], 41, terrain ?? BattlefieldTerrain.Flat)
        { EnemyAiEnabled = false, NerveChecksEnabled = false };
        Friendly(sim).Facing = Vector2.Right; Enemy(sim).Facing = Vector2.Left;
        sim.RefreshDetection();
        return sim;
    }

    private static void CheckVehicles(Action<bool, string> check)
    {
        CheckVehicleCatalog(check);
        CheckVehicleDamage(check);
        CheckVehicleCriticals(check);
        CheckVehicleTurret(check);
        CheckVehicleTerrain(check);
        CheckVehicleMission(check);
    }

    /// <summary>A mission against mixed opposition, fought on its own terrain with the enemy AI: the vehicles drive and shoot.</summary>
    private static void CheckVehicleMission(Action<bool, string> check)
    {
        foreach (var kind in new[] { MissionKind.Raid, MissionKind.Patrol, MissionKind.TakeAndHold })
        {
            var campaign = CampaignChecks.NewCompany(); var roster = campaign.Roster!;
            var offer = Enumerable.Range(0, 400).Select(i => MissionGenerator.Generate(new MissionRandom((ulong)(i + 900)), 1, Campaign.StartDate,
                    StarChart.Instance.StartingSystemId, StarChart.Instance))
                .First(item => item.Kind == kind && item.Opposition.Count(enemy => UnitCatalog.Spec(enemy.MechId).IsVehicle) >= 2);
            var started = DateTime.UtcNow;
            var sim = CombatSimulation.DeployMission(roster, roster.Mechs.Select(mech => mech.Id), offer, 7, 19);
            var vehicles = sim.Units.Where(unit => unit.Spec.IsVehicle && !unit.Inbound).ToArray();
            var from = vehicles.Select(unit => unit.Position).ToArray();
            check(vehicles.All(unit => sim.Terrain.Passable(unit.Position, unit.Mobility)), $"a {kind}'s vehicles start on ground they can cross");
            sim.Paused = false;
            var company = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
            var nearest = vehicles.MinBy(unit => unit.Position.DistanceSquaredTo(company[0].Position))!;
            // The company is set down 450 m from the nearest vehicle, so the fight comes quickly.
            for (var i = 0; i < company.Length; i++)
                company[i].Position = company[i].Destination = sim.Terrain.ReachableDestination(nearest.Position,
                    nearest.Position + (company[i].Position - nearest.Position).Normalized() * 450 + new Vector2(i * 40, 0));
            sim.RefreshDetection();
            for (var second = 0; second < 240 && sim.Outcome == CombatOutcome.Ongoing; second++) sim.Advance(1);
            var moved = vehicles.Where((unit, i) => unit.Position.DistanceTo(from[i]) > 1 || unit.Defeated).Count();
            var stranded = vehicles.Count(unit => !unit.Defeated && !sim.Terrain.Passable(unit.Position, unit.Mobility));
            var shots = vehicles.Sum(unit => unit.ShotsFired);
            check(moved > 0 && stranded == 0 && shots > 0, $"a {kind}'s vehicles drive only where they can and open fire ({moved} of {vehicles.Length} moved, "
                + $"{stranded} off their ground, {shots} shots, {sim.Outcome} at {sim.Elapsed:0} s, {(DateTime.UtcNow - started).TotalSeconds:0.0} s)");
        }
    }

    private static void CheckVehicleCatalog(Action<bool, string> check)
    {
        var all = VehicleCatalog.All;
        check(all.Length == 39 && all.All(item => item.IsVehicle && item.Vehicle!.Motive is VehicleMotive.Tracked or VehicleMotive.Wheeled or VehicleMotive.Hover),
            $"39 land combat vehicles fight in missions, tracked, wheeled or hovercraft ({all.Length})");
        check(all.All(item => !DraftCatalog.AllMechs.Any(mech => mech.Id == item.Id)) && all.Select(item => item.Id).Distinct().Count() == all.Length,
            "combat vehicles and BattleMechs never share an id");
        check(all.All(item => item.HeatSinks == 0 && item.Components.Length == 0 && item.Jump == 0 && item.Weapons.All(weapon => weapon.Heat == 0)
            && item.Locations.All(location => location.RearArmor == 0 && location.Structure == (int)Math.Ceiling(item.Tonnage / 10.0) * CombatRules.DamageScale)
            && item.Locations.Select(location => location.Location).SequenceEqual(UnitLocations.Vehicle.Take(item.Locations.Length))),
            "a vehicle has no heat sinks, components or jump jets, weapons that make no heat, and a tenth of its tonnage in structure in every location");
        check(Enum.GetValues<MechWeightClass>().All(weight => all.Any(item => item.WeightClass == weight)),
            "every weight class has vehicles to draw from");
        var scorpion = VehicleCatalog.Vehicle("scorpion");
        check(scorpion.DisplayName == "Scorpion" && scorpion.Tonnage == 25 && scorpion.WeightClass == MechWeightClass.Light
            && scorpion.Weapons.Select(item => (item.Kind, item.Location)).SequenceEqual([(WeaponKind.AC5, MechLocation.Turret), (WeaponKind.MachineGun, MechLocation.Front)])
            && Math.Abs(CombatRules.MovementSpeed(scorpion, MovementMode.Run) * CombatRules.KmhPerMetrePerSecond - 60) < .01f,
            "a Scorpion is a 25-ton light tank with a turret AC/5 and a bow machine gun, flanking at 60 km/h");
        check(UnitCatalog.Spec("scorpion") == scorpion && UnitCatalog.Spec("griffin") == DraftCatalog.Mech("griffin"), "any unit is found by its id");
        check(DraftCatalog.Abbreviation(MechLocation.Turret) == "TU" && DraftCatalog.LocationName(MechLocation.LeftSide) == "Left side",
            "vehicle locations have names and abbreviations");
    }

    private static void CheckVehicleDamage(Action<bool, string> check)
    {
        check(CombatRules.StruckSide(Vector2.Left, Vector2.Zero, new(-100, 10)) == MechLocation.Front
            && CombatRules.StruckSide(Vector2.Left, Vector2.Zero, new(100, -10)) == MechLocation.Rear
            && CombatRules.StruckSide(Vector2.Up, Vector2.Zero, new(100, 0)) == MechLocation.RightSide
            && CombatRules.StruckSide(Vector2.Up, Vector2.Zero, new(-100, 0)) == MechLocation.LeftSide,
            "a shot strikes the front within 45° of the nose, the rear within 45° of the tail, otherwise the side facing the shooter");
        check(CombatRules.VehicleHitLocation(7, MechLocation.Front, true) == MechLocation.Front && CombatRules.VehicleHitLocation(11, MechLocation.Rear, true) == MechLocation.Turret
            && CombatRules.VehicleHitLocation(11, MechLocation.Rear, false) == MechLocation.Rear && CombatRules.VehicleHitLocation(5, MechLocation.Front, true) == MechLocation.RightSide
            && CombatRules.VehicleHitLocation(9, MechLocation.LeftSide, true) == MechLocation.Rear,
            "10–12 strike the turret where one stands, 5 and 9 the neighbouring locations, the rest the side struck");
        check(UnitLocations.Vehicle.All(location => CombatRules.AdjacentLocations(location).All(other => CombatRules.AdjacentLocations(other).Contains(location))),
            "vehicle adjacency is symmetric");

        var sim = VehicleBattle("scorpion"); var tank = Enemy(sim);
        check(tank.Status == CombatStatus.Active && tank.Mobility == Mobility.Ground && tank.Whole && tank.HasTurret, "a tank starts active, whole and turreted");
        tank.ApplyDamage(MechLocation.LeftSide, tank.Locations[MechLocation.LeftSide].Armor - 10);
        check(tank.Locations[MechLocation.LeftSide].Armor == 10 && tank.Status == CombatStatus.Active, "damage strips a location's armour first");
        tank.ApplyDamage(MechLocation.Turret, 10000);
        check(!tank.HasTurret && tank.Status == CombatStatus.Active && tank.Locations.Values.Where(item => item.Location != MechLocation.Turret).All(item => item.Structure > 0)
            && !tank.WeaponIntact(tank.Weapons[0]) && tank.WeaponIntact(tank.Weapons[1]),
            "a lost turret takes its guns but carries no damage on, and the vehicle fights on");
        tank.ApplyDamage(MechLocation.Rear, 10000);
        check(tank.Status == CombatStatus.Destroyed && tank.Ejected && tank.AutoEjected && !tank.WarriorKilled && !tank.Whole,
            "losing a hull location destroys the vehicle, and its crew bails out");

        // Shots at a vehicle roll the side they strike; heat and knockdowns never touch it.
        sim = VehicleBattle("scorpion", "atlas", 300); tank = Enemy(sim);
        sim.HitRollOverride = () => 0; sim.MotiveCheckOverride = () => false; sim.LuckyCriticalOverride = () => false;
        var struck = new List<MechLocation>(); sim.ShotFired += shot => { if (shot.TargetId == tank.Id && shot.Hit && !shot.Burn) struck.Add(shot.Location); };
        tank.AddHeat(30); sim.Paused = false; Steps(sim, 20);
        check(struck.Count > 0 && struck.All(location => location is MechLocation.Front or MechLocation.LeftSide or MechLocation.RightSide or MechLocation.Turret),
            $"shots from ahead strike the front, its neighbours or the turret ({string.Join(", ", struck.Distinct())})");
        check(tank.Heat == 0 && !tank.Prone && Enemy(sim).Spec.IsVehicle, "a vehicle builds no heat and is never knocked down");

        // A vehicle wreck yields its working weapons and bins, never itself.
        var wreck = VehicleBattle("bulldog"); tank = Enemy(wreck); tank.ApplyDamage(MechLocation.Turret, 10000); tank.ApplyDamage(MechLocation.Rear, 10000);
        var pool = Salvage.Pool(new MissionReport(MissionOutcome.Success, [], 0) { Enemies = [new(tank.Id, tank.Spec.Id, tank.Status,
            [.. tank.Locations.Values.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure))], tank.ReportedEquipment())] });
        check(pool.Count > 0 && pool.All(option => !option.WholeMech && option.StorageId is not null)
            && pool.Any(option => option.Name == "Machine Gun") && pool.All(option => option.Name != "Large Laser"),
            "a destroyed vehicle salvages its working weapons and ammunition, but not a lost turret's guns, and never whole");
        tank.Surrendered = false;
        var disabled = VehicleBattle("bulldog"); tank = Enemy(disabled); tank.CrewKilled = true;
        check(tank.Status == CombatStatus.Disabled && tank.WarriorKilled && Salvage.Pool(new MissionReport(MissionOutcome.Success, [], 0)
            {
                Enemies = [new(tank.Id, tank.Spec.Id, tank.Status, [.. tank.Locations.Values.Select(loc => new LocationCondition(loc.Location, loc.Armor, loc.RearArmor, loc.Structure))],
                    tank.ReportedEquipment())]
            }).All(option => !option.WholeMech), "a vehicle whose crew was killed is disabled, and still cannot be claimed whole");
    }

    private static void CheckVehicleCriticals(Action<bool, string> check)
    {
        static int Pick(int count) => 0;
        check(Enumerable.Range(2, 4).All(roll => UnitLocations.Vehicle.All(location => CombatRules.VehicleCriticalFor(location, roll) is null))
            && UnitLocations.Vehicle.All(location => Enumerable.Range(2, 9).All(roll => CombatRules.VehicleCriticalFor(location, roll)
                is not (VehicleCritical.AmmoExplosion or VehicleCritical.FuelTank)))
            && CombatRules.VehicleCriticalFor(MechLocation.Rear, 12) == VehicleCritical.FuelTank && CombatRules.VehicleCriticalFor(MechLocation.Front, 12) == VehicleCritical.CrewKilled,
            "a critical roll of 2–5 does nothing, and only 11 or 12 can destroy a vehicle outright");
        var sim = VehicleBattle("bulldog"); var tank = Enemy(sim);
        var mg = tank.Weapons.Single(item => item.Spec.Kind == WeaponKind.MachineGun);
        check(tank.VehicleCriticalHit(MechLocation.Front, VehicleCritical.WeaponDamaged, Pick) == "Critical hit: FR Machine Gun damaged"
            && tank.WeaponIntact(mg) && tank.CriticalAimModifier(mg) == CombatRules.DamagedWeaponModifier, "a damaged weapon still fires, 2 worse");
        tank.VehicleCriticalHit(MechLocation.Turret, VehicleCritical.Stabilizer, Pick);
        check(tank.CriticalAimModifier(tank.Weapons[0]) == 1 && tank.CriticalAimModifier(tank.Weapons[1]) == 1
            && sim.ToHit(tank, Friendly(sim), tank.Weapons[0]) is { } shot && shot[ToHitSource.Stabilizer] == 1,
            "a stabilizer hit spoils the aim of its location's weapons by 1, itemized as such");
        check(tank.VehicleCriticalHit(MechLocation.Turret, VehicleCritical.WeaponDestroyed, Pick) == "Critical hit: TU Large Laser destroyed"
            && !tank.WeaponIntact(tank.Weapons[0]), "a weapon critical destroys one of the location's weapons");
        check(tank.VehicleCriticalHit(MechLocation.Rear, VehicleCritical.WeaponDestroyed, Pick) is null, "a weapon critical where none is mounted does nothing");
        var walk = tank.UnheatedWalkingSpeed;
        tank.VehicleCriticalHit(MechLocation.Front, VehicleCritical.DriverHit, Pick);
        check(Math.Abs(tank.UnheatedWalkingSpeed - walk * .75f) < 1e-4 && tank.Status == CombatStatus.Active, "a driver hit costs a quarter of top speed");
        tank.VehicleCriticalHit(MechLocation.Front, VehicleCritical.SensorsHit, Pick);
        check(tank.SensorsAimModifier == 1 && Math.Abs(tank.SensorRangeMultiplier - .75f) < 1e-6, "a sensors hit spoils aim by 1 and sensor range by a quarter");
        tank.VehicleCriticalHit(MechLocation.Turret, VehicleCritical.CrewStunned, Pick);
        check(tank.Status == CombatStatus.Shutdown && !tank.Active, "a stunned crew neither drives nor fires");
        tank.AdvanceVehicle(CombatRules.CrewStunSeconds);
        check(tank.Status == CombatStatus.Active, "the crew recovers after 10 seconds");
        tank.VehicleCriticalHit(MechLocation.Rear, VehicleCritical.EngineHit, Pick);
        check(tank.Immobilized && tank.UnheatedRunningSpeed == 0 && tank.TurnRate == 0 && tank.Active && CombatRules.CenterTorsoCrippled(tank),
            "an engine hit immobilizes the vehicle, which still fights and now weighs surrender");
        tank.VehicleCriticalHit(MechLocation.Turret, VehicleCritical.TurretJammed, Pick);
        check(tank.TurretJammed && !tank.TurretWorks && tank.HasTurret, "a jammed turret stands but cannot turn");
        check(tank.VehicleCriticalHit(MechLocation.Turret, VehicleCritical.TurretBlownOff, Pick) == "Critical hit: turret blown off" && !tank.HasTurret
            && tank.Status == CombatStatus.Active, "a turret can be blown off");
        tank.VehicleCriticalHit(MechLocation.Front, VehicleCritical.CrewKilled, Pick);
        check(tank.Status == CombatStatus.Disabled && tank.WarriorKilled, "a killed crew disables the vehicle");

        sim = VehicleBattle("bulldog"); tank = Enemy(sim);
        tank.VehicleCriticalHit(MechLocation.LeftSide, VehicleCritical.AmmoExplosion, Pick);
        check(tank.Status == CombatStatus.Destroyed && tank.Catastrophic && tank.WarriorKilled && tank.Ammo.All(bin => bin.Shots == 0)
            && tank.ReportedEquipment().All(item => item.Condition == ComponentCondition.Destroyed),
            "an ammunition explosion destroys the vehicle and its crew, and leaves nothing to salvage");
        sim = VehicleBattle("harasser"); tank = Enemy(sim);
        check(tank.VehicleCriticalHit(MechLocation.LeftSide, VehicleCritical.AmmoExplosion, Pick) is null && tank.Whole, "a vehicle without ammunition cannot explode");
        tank.VehicleCriticalHit(MechLocation.Rear, VehicleCritical.FuelTank, Pick);
        check(tank.Status == CombatStatus.Destroyed && tank.Ejected && !tank.WarriorKilled, "a burst fuel tank destroys the vehicle; the crew bails out");

        // Motive rolls: 8–9, 10–11 and 12–13 cost a tenth, a quarter and half of top speed; 14 or more immobilizes.
        sim = VehicleBattle("scorpion"); tank = Enemy(sim);
        check(tank.MotiveHit(7) is null && tank.MotiveLoss == 0, "a motive roll under 8 does nothing");
        tank.MotiveHit(8); var minor = tank.MotiveLoss; tank.MotiveHit(10); var moderate = tank.MotiveLoss - minor;
        tank.MotiveHit(12); var heavy = tank.MotiveLoss - minor - moderate;
        check(Math.Abs(minor - .1f) < 1e-6 && Math.Abs(moderate - .25f) < 1e-6 && Math.Abs(heavy - .5f) < 1e-6 && !tank.Immobilized,
            "motive damage adds up: a tenth, a quarter, then half of top speed");
        check(tank.MotiveHit(14) == "Motive hit (14) · immobilized" && tank.Immobilized, "a roll of 14 or more immobilizes");
        check(CombatRules.MotiveModifier(VehicleMotive.Hover) == 3 && CombatRules.MotiveModifier(VehicleMotive.Wheeled) == 2
            && CombatRules.MotiveModifier(VehicleMotive.Tracked) == 0, "hovercraft add 3 to motive rolls, wheeled vehicles 2, tracks nothing");
        // A damaging hit in battle makes the motive roll: a hovercraft hit in the side on a 9 adds 5 and is immobilized.
        sim = VehicleBattle("harasser", "atlas", 300); tank = Enemy(sim); tank.Facing = Vector2.Up;
        sim.HitRollOverride = () => 0; sim.MotiveCheckOverride = () => true; sim.MotiveRollOverride = () => 9; sim.LuckyCriticalOverride = () => false;
        sim.HitLocationOverride = () => MechLocation.Front; sim.Paused = false; Steps(sim, 4);
        check(tank.Immobilized || tank.Status == CombatStatus.Destroyed, "a hovercraft's side hit on a motive roll of 9 immobilizes it");
    }

    private static void CheckVehicleTurret(Action<bool, string> check)
    {
        // A turret turns all the way round to a target behind the hull, and its guns fire there; hull guns do not.
        // The tank is immobilized, so its hull cannot turn toward the mech: only the turret can.
        var sim = VehicleBattle("scorpion"); var tank = Enemy(sim); var mech = Friendly(sim);
        tank.Facing = Vector2.Right; tank.Immobilize(); sim.RefreshDetection();
        check(CombatRules.ReachableByTwist(tank, mech, tank.Weapons[0]) && !CombatRules.ReachableByTwist(tank, mech, tank.Weapons[1]),
            "a turret gun can turn onto any bearing; a hull gun only with the hull");
        sim.Paused = false; mech.Firing = FiringMode.HoldFire;
        for (var i = 0; i < 80 && !CombatRules.InFiringArc(tank, mech, tank.Weapons[0]); i++) Steps(sim, 1);
        var inArc = CombatRules.InFiringArc(tank, mech, tank.Weapons[0]) && Math.Abs(tank.TorsoTwist) > Mathf.Pi / 2;
        Steps(sim, 40);
        check(inArc && !CombatRules.InFiringArc(tank, mech, tank.Weapons[1]) && Math.Abs(Math.Abs(tank.TorsoTwist) - Mathf.Pi) < .05f,
            $"the turret turns past 90° to aim behind the hull ({Mathf.RadToDeg(tank.TorsoTwist):0}°), where the bow gun cannot reach");
        tank.TurretJammed = true; var twist = tank.TorsoTwist; mech.Position = new(240, 200); sim.RefreshDetection(); Steps(sim, 10);
        check(tank.TorsoTwist == twist, "a jammed turret holds where it points");

        // Side guns fire to their own side; a turretless vehicle's bow gun only ahead.
        sim = VehicleBattle("behemoth"); tank = Enemy(sim); mech = Friendly(sim); tank.Facing = Vector2.Up;
        var left = tank.Weapons.First(item => item.Spec.Location == MechLocation.LeftSide);
        var right = tank.Weapons.First(item => item.Spec.Location == MechLocation.RightSide);
        check(CombatRules.ArcDirection(left.Spec) == FiringArcDirection.LeftSide && CombatRules.InFiringArc(tank, mech, left) != CombatRules.InFiringArc(tank, mech, right),
            "sponson guns cover their own side");
        sim = VehicleBattle("hetzer"); tank = Enemy(sim); mech = Friendly(sim);
        check(!tank.HasTurret && CombatRules.InFiringArc(tank, mech, tank.Weapons[0]), "a turretless assault gun fires ahead");
        tank.Facing = Vector2.Up;
        check(!CombatRules.InFiringArc(tank, mech, tank.Weapons[0]) && !CombatRules.ReachableByTwist(tank, mech, tank.Weapons[0]),
            "and must turn its hull to bring the gun to bear");
    }

    private static void CheckVehicleTerrain(Action<bool, string> check)
    {
        // Lava bars every unit; deep water bars mechs and tracks but not hovercraft, which also cross water at full speed.
        var terrain = new BattlefieldTerrain(3, [new(TerrainKind.DeepWater, Vector2.Zero, 150), new(TerrainKind.Lava, new(0, 600), 100),
            new(TerrainKind.Water, new(0, -600), 100)], []);
        check(!terrain.Passable(Vector2.Zero) && !terrain.Passable(Vector2.Zero, Mobility.Ground) && terrain.Passable(Vector2.Zero, Mobility.Hover),
            "deep water bars mechs and tracked or wheeled vehicles, never hovercraft");
        check(!terrain.Passable(new(0, 600), Mobility.Hover), "lava bars hovercraft too");
        check(terrain.SpeedFactor(new(0, -600), Mobility.Hover) == 1 && Math.Abs(terrain.SpeedFactor(new(0, -600), Mobility.Ground) - BattlefieldTerrain.WaterSpeed) < 1e-6,
            "hovercraft cross water at full speed; tracks and wheels are slowed as mechs are");
        var hover = terrain.FindPath(new(-400, 0), new(400, 0), Mobility.Hover);
        var ground = terrain.FindPath(new(-400, 0), new(400, 0), Mobility.Ground);
        // The hovercraft's straight route keeps waypoints where it takes to the water and leaves it.
        check(hover.All(point => Math.Abs(point.Y) < 1) && ground.Count > 1 && ground.All(point => terrain.Passable(point, Mobility.Ground)),
            $"a hovercraft drives straight across deep water that a tank goes round ({string.Join(" ", hover)})");

        // On a generated map, water deeper than a ford bars tracks and wheels but not mechs.
        var map = BattlefieldTerrain.Generate(4, Biome.Valley);
        var deep = Enumerable.Range(0, 200).SelectMany(x => Enumerable.Range(0, 200).Select(z => new Vector2(x * 28 - 2800, z * 28 - 2800)))
            .FirstOrDefault(point => map.LiquidAt(point) is { Kind: TerrainKind.Water, Depth: > 4 } && map.Passable(point));
        check(deep != default && !map.Passable(deep, Mobility.Ground) && map.Passable(deep, Mobility.Hover),
            $"water over {CombatRules.VehicleFordDepth} m deep bars a tank where a mech wades ({deep})");
        var sim = VehicleBattle("condor", terrain: map);
        var hovercraft = Enemy(sim); hovercraft.Position = deep;
        sim.SettleVehicles([hovercraft]);
        check(hovercraft.Position == deep, "a hovercraft placed on water stays there");
        sim = VehicleBattle("scorpion", terrain: map);
        var tank = Enemy(sim); tank.Position = deep;
        sim.SettleVehicles([tank]);
        check(tank.Position != deep && map.Passable(tank.Position, Mobility.Ground) && tank.Position.DistanceTo(deep) < 700,
            "a tank placed in deep water moves to the nearest ground it can drive on");
    }
}
