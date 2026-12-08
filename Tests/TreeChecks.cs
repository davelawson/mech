using Godot;

namespace Mech.Tests;

/// <summary>Trees: generation, cover along the line of fire, vegetation around a mech, routes, and mechs knocking trees down.</summary>
internal static class TreeChecks
{
    private static ForceRoster Roster(string definition)
    {
        var roster = ForceRoster.Create("Tree checks", [DraftCatalog.Mech(definition)], TestPilots.Warriors.Take(1));
        roster.Assign(roster.Mechs[0].Id, roster.Warriors[0].Id);
        return roster;
    }
    /// <summary>One friendly mech on hand-built ground, its enemy far away, nobody firing.</summary>
    private static CombatSimulation Battle(BattlefieldTerrain terrain, string definition = "jenner")
    {
        var roster = Roster(definition);
        var battle = CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(unit => unit.Id), terrain);
        battle.EnemyAiEnabled = false; battle.Paused = false;
        foreach (var unit in battle.Units) { unit.Firing = FiringMode.HoldFire; foreach (var weapon in unit.Weapons) weapon.Enabled = false; }
        battle.Units[1].Position = new Vector2(2400, 2400);
        return battle;
    }
    private static void Place(CombatUnit unit, Vector2 at, Vector2 facing)
    {
        unit.Position = unit.Destination = unit.Post = at; unit.Facing = facing;
    }
    private static BattlefieldTerrain Trees(params Vector2[] trees) => new(1, [], [], trees: trees.Select(tree => new TerrainTree(tree, 1)));

    public static void Run(Action<bool, string> check)
    {
        CheckCover(check);
        CheckVegetation(check);
        CheckGeneration(check);
        CheckRoutes(check);
        CheckFelling(check);
    }

    private static void CheckCover(Action<bool, string> check)
    {
        Vector2 shooter = new(-400, 0), target = Vector2.Zero;
        float Cover(params Vector2[] trees) => Trees(trees).VegetationModifier(shooter, target);
        check(Mathf.IsEqualApprox(Cover(new Vector2(-10, 4)), BattlefieldTerrain.CoverPerTree) && Cover(new Vector2(-10, 6)) == 0,
            "a tree counts for cover only within 5 m of the line of fire");
        check(Cover(new Vector2(10, 0)) == 0 && Cover(new Vector2(-410, 0)) == 0, "trees beyond the target or behind the shooter give no cover");
        var nearShooter = Cover(new Vector2(-390, 0));
        check(nearShooter > 0 && nearShooter < Cover(new Vector2(-200, 0)) && Cover(new Vector2(-200, 0)) < Cover(new Vector2(-25, 0)),
            $"trees count more the nearer they stand to the target ({nearShooter:0.00} at the shooter)");
        check(Mathf.IsEqualApprox(nearShooter, BattlefieldTerrain.CoverPerTree * (1 - (1 - BattlefieldTerrain.CoverAtShooter) * 360 / 370f)),
            "a tree at the shooter counts a quarter");
        check(Cover(new Vector2(-10, 0), new Vector2(-20, 0), new Vector2(-28, 0)) is var three && Mathf.IsEqualApprox(three, 3 * BattlefieldTerrain.CoverPerTree)
            && three % 1 != 0, "cover is fractional: each tree near the target adds its share");
        var woods = new BattlefieldTerrain(2, [new(TerrainKind.Vegetation, new Vector2(-150, 0), 160)], []);
        var edge = woods.VegetationModifier(new(-320, 0), new(-290, 0)); var deep = woods.VegetationModifier(new(-320, 0), new(-100, 0));
        check(edge is > .2f and < 1 && deep > 1.5f && woods.VegetationModifier(shooter, target) == BattlefieldTerrain.MaxVegetationModifier,
            $"a target at the edge of dense woods gets a little cover ({edge:0.0}), one 200 m inside them a lot ({deep:0.0}), and deeper still the +2 cap");
        var fallen = new bool[3];
        var three2 = Trees(new Vector2(-10, 0), new Vector2(-20, 0), new Vector2(-28, 0));
        fallen[1] = true;
        check(Mathf.IsEqualApprox(three2.VegetationModifier(shooter, target, fallen), 2 * BattlefieldTerrain.CoverPerTree), "a fallen tree gives no cover");
        check(Trees(new Vector2(-5, 0)).VegetationModifier(target, target) == 0, "a mech gives itself no cover");
    }

    private static void CheckVegetation(Action<bool, string> check)
    {
        var ring = Enumerable.Range(0, 10).Select(i => Vector2.FromAngle(i * Mathf.Tau / 10) * 20).ToArray();
        var terrain = Trees([.. ring, new(0, 40)]);
        bool[] Fallen(int count) => Enumerable.Range(0, terrain.Trees.Count).Select(i => i < count).ToArray();
        check(terrain.VegetationAt(Vector2.Zero) == VegetationLevel.Heavy && terrain.VegetationAt(Vector2.Zero, Fallen(3)) == VegetationLevel.Light
            && terrain.VegetationAt(Vector2.Zero, Fallen(8)) == VegetationLevel.None && terrain.VegetationAt(new(0, 200)) == VegetationLevel.None,
            "vegetation is heavy from 8 standing trees within 30 m, light from 3, and none below");
        check(terrain.TreesWithin(Vector2.Zero, BattlefieldTerrain.VegetationRadius) == 10, "only trees within 30 m count toward vegetation");
        check(new BattlefieldTerrain(3, [], []).VegetationAt(Vector2.Zero) == VegetationLevel.None && new BattlefieldTerrain(3, [], []).VegetationModifier(new(-50, 0), Vector2.Zero) == 0,
            "open ground has no vegetation and gives no cover");
        var touching = CombatRules.UnitRadius + BattlefieldTerrain.TrunkRadius;
        var line = Trees(new Vector2(50, touching - .1f), new Vector2(50, touching + .1f), new Vector2(-5, 0));
        check(line.TreesAlong(Vector2.Zero, new(100, 0), CombatRules.UnitRadius).Order().SequenceEqual([0]),
            "a body meets a tree when the trunk comes within its radius, along its way only");
        check(new BattlefieldTerrain(4, [], [], trees: [new(new(50, touching + .2f), 1.4f)]).TreesAlong(Vector2.Zero, new(100, 0), CombatRules.UnitRadius).Count() == 1,
            "a bigger tree has a wider trunk");
    }

    private static void CheckGeneration(Action<bool, string> check)
    {
        var valley = BattlefieldTerrain.Generate(183); var repeat = BattlefieldTerrain.Generate(183);
        check(valley.Trees.SequenceEqual(repeat.Trees), "the terrain seed recreates every tree");
        check(valley.Trees.Count is > 9000 and < 11000, $"valley maps hold about 10,000 trees: {valley.Trees.Count}");
        var misplaced = valley.Trees.Where(tree => valley.OnRoad(tree.Position) || valley.LiquidAt(tree.Position) is not null || valley.Cliff(tree.Position)
            || valley.Patches.Any(rock => rock.Center.DistanceTo(tree.Position) < rock.Radius + 3)
            || Math.Max(Math.Abs(tree.Position.X), Math.Abs(tree.Position.Y)) > CombatRules.ArenaHalfSize - 10
            || valley.Buildings.Any(building => building.DistanceTo(tree.Position) < 3) || valley.Streets.Any(street => street.Course.Any(point => point.DistanceTo(tree.Position) < BattlefieldTerrain.StreetWidth / 2 + 4))).Take(3).ToArray();
        check(misplaced.Length == 0, "trees keep off roads, streets, liquid, cliffs, rocks, buildings and the arena's edge: " + string.Join("; ", misplaced));
        check(valley.Trees.All(tree => valley.TreesWithin(tree.Position, 5.9f) == 1 && tree.Scale is >= .8f and <= 1.35f),
            "trees stand at least 6 m apart, at 0.8–1.35 of the standard size");
        var lone = valley.Trees.Count(tree => valley.TreesWithin(tree.Position, BattlefieldTerrain.VegetationRadius) < BattlefieldTerrain.LightVegetation);
        var heavy = valley.Trees.Count(tree => valley.VegetationAt(tree.Position) == VegetationLevel.Heavy);
        var light = valley.Trees.Count(tree => valley.VegetationAt(tree.Position) == VegetationLevel.Light);
        check(lone > valley.Trees.Count / 20 && heavy > valley.Trees.Count / 4 && light > valley.Trees.Count / 10,
            $"trees scatter as lone trees, thin edges and dense woods: {lone} lone, {light} in light and {heavy} in heavy vegetation");
        var shore = valley.Trees.Where(tree => Enumerable.Range(0, 8).Any(i => valley.LiquidAt(tree.Position + Vector2.FromAngle(i * Mathf.Tau / 8) * 20) is not null)).Count();
        check(shore > 0, $"trees grow up to the shore: {shore} within 20 m of liquid");
        // A wooded map still drops: drop zones and the rendezvous may hold trees.
        check(valley.Trees.Any(tree => Math.Abs(tree.Position.Y) > CombatRules.ArenaHalfSize - CombatRules.DropZoneDepth), "trees may stand in the drop zones");
    }

    /// <summary>A rock forces a detour; woods on one side send the route around the other.</summary>
    private static void CheckRoutes(Action<bool, string> check)
    {
        foreach (var side in new[] { 1, -1 })
        {
            var terrain = new BattlefieldTerrain(5, [new(TerrainKind.Rock, Vector2.Zero, 60, 60), new(TerrainKind.Vegetation, new Vector2(0, 130 * side), 70)], []);
            var route = terrain.FindPath(new(-300, 0), new(300, 0));
            check(route.Count > 1 && route.All(point => point.Y * side <= 1), $"a detour keeps clear of the woods ({(side > 0 ? "south" : "north")}): {string.Join(" ", route)}");
        }
    }

    private static void CheckFelling(Action<bool, string> check)
    {
        check(CombatSimulation.TreeImpactLoss(20) == 1 && Mathf.IsEqualApprox(CombatSimulation.TreeImpactLoss(100), .3f)
            && CombatSimulation.TreeImpactLoss(35) > CombatSimulation.TreeImpactLoss(60), "a light mech loses more speed to each tree than an assault mech");
        // Crossing a grove takes longer than crossing open ground, and leaves a lane through it.
        double Crossing(BattlefieldTerrain terrain, out CombatSimulation battle)
        {
            battle = Battle(terrain); var mech = battle.Units[0];
            Place(mech, new(-300, 0), Vector2.Right); mech.Movement = MovementMode.Run;
            battle.Move([mech.Id], new(300, 0));
            var start = battle.Elapsed;
            while (mech.Position.X < 290 && battle.Elapsed - start < 120) battle.Advance(CombatRules.StepSeconds);
            return battle.Elapsed - start;
        }
        var open = Crossing(new BattlefieldTerrain(6, [], []), out _);
        var grove = new BattlefieldTerrain(6, [new(TerrainKind.Vegetation, Vector2.Zero, 120)], []);
        var wooded = Crossing(grove, out var battle);
        check(wooded > open * 1.05, $"woods slow a mech as it knocks the trees down: {wooded:0.0}s against {open:0.0}s in the open");
        var felled = battle.FelledTrees;
        check(felled.Count > 3 && felled.All(tree => Math.Abs(grove.Trees[tree.Tree].Position.Y) <= CombatRules.UnitRadius + BattlefieldTerrain.TrunkRadius + .01f)
            && felled.All(tree => tree.Direction.X > .5f) && felled.Select(tree => tree.Tree).Distinct().Count() == felled.Count,
            $"a mech knocks down exactly the trees in its way, once each, toppling them ahead of it: {felled.Count}");
        check(felled.All(tree => !battle.TreeStanding(tree.Tree))
            && grove.Trees.Select((tree, index) => (tree, index)).Where(item => Math.Abs(item.tree.Position.Y) < CombatRules.UnitRadius).All(item => !battle.TreeStanding(item.index)),
            "the lane through the woods is clear");
        check(battle.VegetationModifier(new(-200, 0), new(100, 0)) < grove.VegetationModifier(new(-200, 0), new(100, 0)),
            "fallen trees no longer give cover");

        // Standing still among trees, the mech's vegetation is heavy; trees under its feet fall when it arrives.
        var still = Battle(grove); var mech = still.Units[0];
        Place(mech, grove.Trees[0].Position, Vector2.Right);
        still.Advance(CombatRules.StepSeconds);
        check(!still.TreeStanding(0) && still.FelledTrees.Count >= 1 && still.Vegetation(mech) == VegetationLevel.Heavy,
            "a mech set down on a tree flattens it, and stands in heavy vegetation");
        Place(mech, new(400, 0), Vector2.Right);
        check(still.Vegetation(mech) == VegetationLevel.None, "out in the open a mech has no vegetation");

        // A hit takes its share of the mech's speed at once.
        var single = Battle(Trees(new Vector2(0, 0)), "atlas"); var atlas = single.Units[0];
        Place(atlas, new(-200, 0), Vector2.Right); atlas.Movement = MovementMode.Run; single.Move([atlas.Id], new(300, 0));
        float before = 0;
        while (single.TreeStanding(0) && single.Elapsed < 60) { before = atlas.CurrentSpeed; single.Advance(CombatRules.StepSeconds); }
        var stepGain = atlas.Acceleration * CombatRules.StepSeconds;
        check(!single.TreeStanding(0) && atlas.CurrentSpeed < (before + (float)stepGain) * (1 - CombatSimulation.TreeImpactLoss(100)) + .01f
            && atlas.CurrentSpeed > before * .5f, $"an assault mech loses 30% of its speed to a tree: {before:0.0} → {atlas.CurrentSpeed:0.0} m/s");

        // A fallen mech flattens the trees under its body; a jump lands on trees and flattens them, but flies over the rest.
        var fall = Battle(Trees(new Vector2(-35, 0), new Vector2(-32, 1), new Vector2(-40, 8))); var faller = fall.Units[0];
        Place(faller, new(-40, 0), Vector2.Right); fall.Advance(CombatRules.StepSeconds);
        check(fall.FelledTrees.Count == 0, "trees beside and ahead of a standing mech stand");
        faller.FallProne(fall.Elapsed); fall.Advance(CombatRules.StepSeconds);
        check(!fall.TreeStanding(0) && !fall.TreeStanding(1) && fall.TreeStanding(2), "a mech knocked down flattens the trees its body falls on, and only those");

        var jump = Battle(new BattlefieldTerrain(7, [new(TerrainKind.Vegetation, new Vector2(0, 0), 50)], [], trees: [new(new(151, 1), 1), new(new(148, -1.5f), 1)]), "jenner");
        var jumper = jump.Units[0];
        Place(jumper, new(-70, 0), Vector2.Right);
        jump.Jump([jumper.Id], new(150, 0));
        check(jumper.Airborne && jumper.JumpTo.DistanceTo(new(150, 0)) < 1, $"the jenner takes off over the woods for the trees beyond: {jumper.JumpTo}");
        while (jumper.Airborne && jump.Elapsed < 20) jump.Advance(CombatRules.StepSeconds);
        var trees = jump.Terrain.Trees;
        var landed = Enumerable.Range(0, trees.Count).Where(i => trees[i].Position.DistanceTo(jumper.Position) < CombatRules.UnitRadius + trees[i].Trunk).ToArray();
        check(landed.Length > 0 && landed.All(i => !jump.TreeStanding(i)), $"a mech landing on trees flattens them: {landed.Length} at {jumper.Position}, airborne {jumper.Airborne}");
        check(Enumerable.Range(0, trees.Count).Where(i => trees[i].Position.DistanceTo(Vector2.Zero) < 40).All(jump.TreeStanding),
            "a jump passes over the woods beneath its flight");
    }
}
