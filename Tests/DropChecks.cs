using Godot;

namespace Mech.Tests;

/// <summary>The drop phase: zones, choosing and confirming drop sites, Force Start and how lances land.</summary>
internal static partial class CombatChecks
{
    private static CombatSimulation DropBattle(int lances = 2, int terrainSeed = 183, int seed = 21)
    {
        var count = lances * 2;
        var roster = ForceRoster.Create("Drop checks", Enumerable.Repeat(DraftCatalog.Mech("jenner"), count), TestPilots.Warriors.Take(count), lances: lances);
        for (var i = 0; i < count; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        foreach (var (mech, i) in roster.Mechs.Select((mech, i) => (mech, i))) roster.SetLance(mech.Id, i / 2);
        return CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(mech => mech.Id), BattlefieldTerrain.Flat, seed, dropPhase: true);
    }
    private static IEnumerable<CombatUnit> Lance(CombatSimulation sim, int slot) => sim.Units.Where(unit => unit.Side == CombatSide.Friendly && unit.Lance == slot);
    /// <summary>Every mech of a lance stands inside its site, apart from its lancemates, on passable ground, facing into the arena, holding.</summary>
    private static bool LandedOn(CombatSimulation sim, int slot, Vector2 site, Vector2 inward)
    {
        var lance = Lance(sim, slot).ToArray();
        return lance.All(unit => !sim.AwaitingDrop(unit) && unit.Position.DistanceTo(site) <= CombatRules.DropSiteRadius + 1e-3f
            && sim.Terrain.Passable(unit.Position) && unit.Facing.IsEqualApprox(inward) && unit.Destination == unit.Position)
            && lance.All(unit => lance.All(other => other == unit || other.Position.DistanceTo(unit.Position) >= CombatRules.DropMechSpacing - 1e-3f));
    }
    /// <summary>Chooses a site for every lance in turn, then readies them all.</summary>
    private static Vector2[] DropAll(CombatSimulation sim)
    {
        var sites = new List<Vector2>(); var along = -600f;
        foreach (var slot in sim.Players)
        {
            var site = ValidSite(sim, slot, along); sim.Execute(new DropSiteCommand(site), slot);
            sites.Add(site); along = site.Dot(sim.FriendlyZone!.Along) + 250;
        }
        foreach (var slot in sim.Players) sim.Execute(new DropReadyCommand(true), slot);
        return [.. sites];
    }
    /// <summary>A valid site for a lance, found by walking along the zone's middle.</summary>
    private static Vector2 ValidSite(CombatSimulation sim, int slot, float from)
    {
        var zone = sim.FriendlyZone!;
        for (var along = from; along < CombatRules.ArenaHalfSize; along += 30)
        {
            var point = PatrolLayout.EdgePoint(zone.Edge, along, zone.Depth(zone.Anchor));
            if (sim.DropSiteProblem(slot, point) is null) return point;
        }
        throw new InvalidOperationException("No valid drop site.");
    }

    private static void CheckDropPhase(Action<bool, string> check)
    {
        var zone = new DropZone(ArenaEdge.South, Vector2.Zero);
        const float half = CombatRules.ArenaHalfSize;
        check(!zone.Contains(new(0, half - 150)) && zone.Contains(new(0, half - 200)) && zone.Contains(new(0, half - 1152))
            && !zone.Contains(new(0, half - 1200)) && !zone.Contains(new(half - 150, half - 600)) && zone.Contains(new(half - 200, half - 600))
            && Math.Abs(CombatRules.DropZoneDepth - 1152) < 1e-3f,
            "a drop zone runs the whole edge less 200 m of padding, and reaches 1152 m (a fifth of the arena) in from it");
        check(DropZone.Opposite(ArenaEdge.East) == ArenaEdge.West && DropZone.Opposite(ArenaEdge.North) == ArenaEdge.South
            && Enumerable.Range(0, 40).Select(DropZone.StandardEdge).Distinct().Count() == 4, "standard battles drop on every edge, the enemy on the opposite one");

        var sim = DropBattle();
        var drop = sim.Drop!;
        check(drop.Zone == sim.FriendlyZone && drop.EnemyZone == sim.EnemyZone && sim.Paused && sim.Units.Where(unit => unit.Side == CombatSide.Friendly).All(sim.AwaitingDrop)
            && sim.Contacts(CombatSide.Friendly).Count == 0 && drop.Sites.All(site => site.Site is null && !site.Ready),
            "a battle opens in its drop phase, paused, with no lance landed and nothing seen");
        sim.Paused = false; sim.Advance(1);
        check(sim.Paused && sim.Elapsed == 0, "the battle cannot run during the drop phase");
        sim.Paused = true;

        var first = ValidSite(sim, 0, -600);
        var before = Lance(sim, 0).Select(unit => unit.Position).ToArray();
        sim.Execute(new DropSiteCommand(first), 0);
        check(drop.Site(0).Site == first && Lance(sim, 0).All(sim.AwaitingDrop) && Lance(sim, 0).Select(unit => unit.Position).SequenceEqual(before),
            "choosing a drop site records it without landing the lance, so where its mechs land stays unknown");

        sim.Execute(new DropSiteCommand(first + drop.Zone.Along * 150), 1);
        check(drop.Site(1).Site is null && drop.Site(1).Bounced == 1 && sim.DropSiteProblem(1, first + drop.Zone.Along * 150) == "Overlaps another lance's drop site",
            "a drop site overlapping another lance's is turned away");
        sim.Execute(new DropSiteCommand(PatrolLayout.EdgePoint(drop.Zone.Edge, 0, 100)), 1);
        check(drop.Site(1).Site is null && drop.Site(1).Bounced == 2, "a drop site inside the edge padding is turned away");
        sim.Execute(new DropReadyCommand(true), 1);
        check(!drop.Site(1).Ready, "a player cannot be ready without a drop site");

        sim.Execute(new DropReadyCommand(true), 0);
        sim.Execute(new DropSiteCommand(first + drop.Zone.Along * 400), 0);
        check(drop.Site(0).Ready && drop.Site(0).Site == first && sim.Drop is not null, "a ready player's site is locked until they reopen it");
        sim.Execute(new DropReadyCommand(false), 0); var moved = ValidSite(sim, 0, first.Dot(drop.Zone.Along) + 300);
        sim.Execute(new DropSiteCommand(moved), 0);
        check(drop.Site(0).Site == moved && Lance(sim, 0).All(sim.AwaitingDrop), "reopening a site lets the player move it");
        sim.Execute(new DropReadyCommand(true), 0);
        var second = ValidSite(sim, 1, moved.Dot(drop.Zone.Along) + 250);
        sim.Execute(new DropSiteCommand(second), 1); sim.Execute(new DropReadyCommand(true), 1);
        check(sim.Drop is null && sim.Paused && sim.PauseHolds.SetEquals(sim.Players) && sim.Units.All(unit => !sim.AwaitingDrop(unit)),
            "once every player is ready the drop phase ends and the battle begins, paused");
        check(LandedOn(sim, 0, moved, drop.Zone.Inward) && LandedOn(sim, 1, second, drop.Zone.Inward),
            "as the drop phase ends every lance lands across its chosen site, apart, facing into the arena");
        var one = DropBattle(seed: 31); var oneSites = DropAll(one);
        var other = DropBattle(seed: 32); var otherSites = DropAll(other);
        check(oneSites.SequenceEqual(otherSites) && !Lance(one, 0).Select(unit => unit.Position).SequenceEqual(Lance(other, 0).Select(unit => unit.Position)),
            "the same drop site lands a lance differently in another battle");
        sim.Paused = false; sim.Advance(1);
        check(sim.Elapsed > 0, "the battle runs once the drop phase is over");

        var forced = DropBattle();
        var site = ValidSite(forced, 0, 0); forced.Execute(new DropSiteCommand(site), 0);
        forced.Execute(new ForceDropCommand(), 1);
        check(forced.Drop is not null, "only the leader can force the battle to start");
        var waiting = forced.Drop!;
        forced.Execute(new ForceDropCommand(), 0);
        check(forced.Drop is null && waiting.Site(0).Site == site && waiting.Site(1).Site is { } random && forced.FriendlyZone!.Contains(random)
            && random.DistanceTo(site) >= CombatRules.DropSiteRadius * 2 && LandedOn(forced, 0, site, waiting.Zone.Inward) && LandedOn(forced, 1, random, waiting.Zone.Inward),
            "Force Start keeps chosen sites and drops every other lance at a random valid site in the zone");

        var enemies = forced.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
        check(enemies.All(unit => forced.EnemyZone!.Depth(unit.Position) <= CombatRules.DropZoneDepth + CombatRules.DropSiteRadius
            && forced.Terrain.Passable(unit.Position) && unit.Facing.IsEqualApprox(forced.EnemyZone.Inward)), "enemy lances drop in the enemy zone, facing into the arena");

        var solo = DropBattle(1, 4242);
        var only = ValidSite(solo, 0, 0); solo.Execute(new DropSiteCommand(only), 0); solo.Execute(new DropReadyCommand(true), 0);
        check(solo.Drop is null && solo.Paused && LandedOn(solo, 0, only, solo.FriendlyZone!.Inward), "a single player's drop phase ends when they are ready");
    }

    /// <summary>Each lance's DropShip: its mechs stay inbound aboard it until it drops them, the company is not beaten meanwhile, and each
    /// mech joins the battle as it touches down. Its drawn flight clears the ground and opens its bomb bays for the drop.</summary>
    private static void CheckDropships(Action<bool, string> check)
    {
        var sim = DropBattle(); sim.EnemyAiEnabled = false;
        var sites = DropAll(sim);
        var zone = sim.FriendlyZone!;
        var runs = sim.Dropships;
        check(runs.Count == 2 && runs.Select(run => run.Slot).SequenceEqual(sim.Players) && runs.All(run => run.Heading.IsEqualApprox(zone.Inward) && run.Start == 0
                && run.Units.SequenceEqual(Lance(sim, run.Slot).Select(unit => unit.Id)) && run.Hover.DistanceTo(sites[run.Slot]) <= CombatRules.DropSiteRadius),
            "the drop phase sends each lance a DropShip, flying in along the zone's inward direction to hover over its site");
        check(sim.Units.Where(unit => unit.Side == CombatSide.Friendly).All(unit => unit.Inbound && unit.OffField && !unit.Solid && sim.LandsAt(unit) is not null)
                && LandedOn(sim, 0, sites[0], zone.Inward) && LandedOn(sim, 1, sites[1], zone.Inward),
            "every company mech stays inbound aboard its DropShip, its landing point already drawn inside its site");
        var run = runs[0];
        check(Math.Abs(run.ReleaseAt(0) - CombatRules.DropshipApproachSeconds) < 1e-9
                && Math.Abs(run.LandsAt(0) - run.ReleaseAt(0) - CombatRules.DropshipFallSeconds) < 1e-9 && run.ReleaseAt(1) > run.ReleaseAt(0)
                && run.ReleaseAt(run.Units.Length - 1) < run.Departs && Math.Abs(run.Departs - run.Arrives - CombatRules.DropshipHoverSeconds) < 1e-9
                && run.Gone > run.Departs,
            "a DropShip releases its mechs one after another over a hover of a second, then leaves");
        var first = sim.Unit(run.Units[0]); var second = sim.Unit(run.Units[1]);
        check(sim.OrderText(first) == $"Drops in {Math.Ceiling(run.ReleaseAt(0)):0} s", "a mech aboard its DropShip counts down to its drop");
        sim.Paused = false;
        while (sim.Elapsed + 1e-6 < run.ReleaseAt(0) + .5) sim.Advance(CombatRules.StepSeconds);
        check(sim.Outcome == CombatOutcome.Ongoing && sim.WindDownEnds is null && first.Inbound && sim.OrderText(first) == "Dropping"
                && sim.Contacts(CombatSide.Enemy).Values.All(contact => !contact.Detected),
            "while its mechs come down the company is neither beaten nor seen, and a released mech reads as dropping");
        while (sim.Elapsed + 1e-6 < run.LandsAt(0)) sim.Advance(CombatRules.StepSeconds);
        check(!first.Inbound && first.Active && first.Solid && first.LandedAt == run.LandsAt(0) && first.Order == CombatOrder.Hold
                && first.Destination == first.Position && second.Inbound,
            "each mech joins the battle as it touches down at its landing point, holding, while its lancemates are still coming down");
        while (sim.Elapsed + 1e-6 < runs.Max(item => item.LandsAt(item.Units.Length - 1))) sim.Advance(CombatRules.StepSeconds);
        check(sim.Units.All(unit => !unit.Inbound) && LandedOn(sim, 0, sites[0], zone.Inward) && sim.LandsAt(first) is null,
            "once every mech has touched down the whole company stands across its sites");

        // A battle without a drop phase has no DropShips; a lance lands at once.
        var roster = ForceRoster.Create("Direct", [DraftCatalog.Mech("jenner")], TestPilots.Warriors.Take(1));
        roster.Assign(roster.Mechs[0].Id, roster.Warriors[0].Id);
        var direct = CombatSimulation.DeployOnTerrain(roster, [roster.Mechs[0].Id], BattlefieldTerrain.Flat);
        check(direct.Dropships.Count == 0 && direct.Units.All(unit => !unit.Inbound), "a battle without a drop phase lands its lances at once, without DropShips");

        // The drawn flight: in from beyond the edge, never lower than its clearance over what it passes, bays open only while hovering.
        var level = new DropshipFlight(run, BattlefieldTerrain.Flat);
        var start = level.At(run.Start); var hover = level.At(run.Arrives + .1);
        var entered = Enumerable.Range(0, 200).Select(i => level.At(run.Start + i * .02)).First(pose => pose.Visible);
        check(start.Position.DistanceTo(run.Hover - run.Heading * CombatRules.DropshipApproachDistance) < 1e-2f && !level.At(run.Gone).Visible
                && level.At(run.Start + .5).Position.DistanceTo(start.Position) > CombatRules.DropshipApproachSpeed * .5f - 1
                && entered.Position.DistanceTo(run.Hover) > CombatRules.DropshipBrakingDistance
                && hover.Visible && hover.Position == run.Hover && Math.Abs(hover.Height - DropshipFlight.Clearance) < 1e-3f && start.Height > hover.Height + 300
                && level.At(run.Departs + CombatRules.DropshipTurnSeconds).Facing.IsEqualApprox(-run.Heading),
            "a DropShip glides in fast from high beyond the edge to hover its clearance above the ground, then turns about and leaves");
        var cruising = level.At(run.Start + .5); var braked = level.At(run.Arrives - .3); var leaving = level.At(run.Gone - 1);
        check(cruising is { Drive: 1, Lift: 0 } && braked.Drive == 0 && braked.Lift == 1 && hover is { Drive: 0, Lift: 1 }
                && level.At(run.Departs + 1) is { Drive: 0, Lift: 1 } && leaving is { Drive: 1, Lift: 0 },
            "it flies in and out on its drive thrusters, and slows and hovers on its lift thrusters");
        var poses = Enumerable.Range(0, 600).Select(i => level.At(run.Start + (run.Gone - run.Start) * i / 600)).ToArray();
        check(!start.Visible && poses.All(pose => pose.Visible == Math.Max(Math.Abs(pose.Position.X), Math.Abs(pose.Position.Y))
                <= CombatRules.ArenaHalfSize - DropshipFlight.HullReach) && poses.Any(pose => pose.Visible) && !poses[^1].Visible,
            "a DropShip is drawn only while its whole hull is inside the arena");
        var hill = new BattlefieldTerrain(0, [], [new TerrainHill(run.Hover - run.Heading * 600, 200, 160)]);
        var flight = new DropshipFlight(run, hill);
        var clear = Enumerable.Range(0, 60).All(i =>
        {
            var pose = flight.At(run.Start + i * CombatRules.DropshipApproachSeconds / 60);
            return pose.Height >= hill.HeightAt(pose.Position) + DropshipFlight.Clearance - .5f;
        });
        var heights = Enumerable.Range(0, 61).Select(i => flight.Height(i * 30)).ToArray();
        check(clear && heights.Zip(heights.Skip(1)).All(pair => Math.Abs(pair.Second - pair.First) <= DropshipFlight.GlideSlope * 30 + 1e-3f),
            "its flight clears a hill on the way in by its clearance, climbing and descending no steeper than its glide path");
        check(flight.At(run.Start).Doors == 0 && flight.At(run.Arrives - CombatRules.DropshipDoorSeconds / 2).Doors is > 0 and < 1
                && flight.At(run.ReleaseAt(0)).Doors == 1 && flight.At(run.Departs).Doors == 1
                && flight.At(run.Departs + CombatRules.DropshipDoorSeconds / 2).Doors is > 0 and < 1 && flight.At(run.Departs + CombatRules.DropshipDoorSeconds).Doors == 0,
            "its bomb bay doors open as it brakes, stay open while it hovers and close as it turns away");
        var right = new Vector2(-run.Heading.Y, run.Heading.X);
        var bays = flight.Bays([run.Hover - right * 50 + run.Heading * 20, run.Hover + right * 60, run.Hover - right * 40 - run.Heading * 30, run.Hover + right * 10 + run.Heading * 70]);
        check(bays.SequenceEqual([3, 2, 4, 1]), "mechs landing to the left drop from the left bays, those landing further ahead from the front ones");
    }
}
