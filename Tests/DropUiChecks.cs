using Godot;

namespace Mech.Tests;

/// <summary>Ends a battle's drop phase for checks about what follows it.</summary>
internal static class Drops
{
    /// <summary>Every lance lands on its default site and the battle begins, as if every player chose it and was ready and the DropShips
    /// had already dropped them.</summary>
    public static void Land(CombatSimulation sim)
    {
        if (sim is not { Drop: { } drop, Replica: false }) return;
        foreach (var slot in sim.Players) sim.Execute(new DropSiteCommand(drop.DefaultSite(slot)), slot);
        sim.Execute(new ForceDropCommand());
        sim.SkipDropships();
    }
}

public partial class SmokeTests
{
    /// <summary>Lands a launched battle's lances on their default sites; see <see cref="Drops.Land"/>.</summary>
    private async Task Land(CombatScreen screen)
    {
        if (screen.Simulation is { } sim) Drops.Land(sim);
        await Frames();
    }

    /// <summary>A launched battle opens in its drop phase: the banner, choosing a site by clicking, invalid sites and Ready.</summary>
    private async Task CheckDropUi(CombatScreen tactical)
    {
        var sim = tactical.Simulation!; var drop = sim.Drop;
        Check(drop is not null && tactical.DropBanner.Visible && tactical.Battlefield.DropPlacing && tactical.DropText.Text.Contains("DROP PHASE")
            && tactical.DropReadyButton.Disabled && !tactical.ForceDropButton.Visible && sim.Units.Where(unit => unit.Side == CombatSide.Friendly).All(sim.AwaitingDrop),
            "a launched battle opens in its drop phase, with Ready unavailable until a site is chosen and no Force Start alone");
        // The drop camera keeps north up whichever edge the zone is on.
        var stage = new CombatViewport { Size = new(800, 600) }; AddChild(stage);
        foreach (var edge in Enum.GetValues<ArenaEdge>())
        {
            stage.Display(CombatSimulation.DeployOnTerrain(tactical.Roster, tactical.Roster.Mechs.Where(mech => sim.Units.Any(unit => unit.Id == mech.Id)).Select(mech => mech.Id),
                terrain: BattlefieldTerrain.Flat, seed: 5, dropPhase: true, dropEdge: edge));
            var forward = -stage.Camera.GlobalBasis.Z;
            Check(Math.Abs(forward.X) < 1e-3f && forward.Z < 0, $"the drop camera looks north over a zone on the {edge} edge");
        }
        stage.QueueFree();
        tactical.TogglePause(); await PressKey(Key.Period);
        Check(sim.Paused && sim.Drop is not null, "the battle cannot be started during the drop phase");
        tactical.ChooseDropSite(PatrolLayout.EdgePoint(drop!.Zone.Edge, 0, 100)); await Frames();
        Check(drop.Site(tactical.Slot).Site is null && tactical.DropText.Text.Contains("Cannot drop there: Outside the drop zone"),
            "a site in the edge padding is refused, saying why");
        var site = drop.DefaultSite(tactical.Slot);
        tactical.ChooseDropSite(site); await Frames();
        Check(drop.Site(tactical.Slot).Site == site && !tactical.DropReadyButton.Disabled && tactical.DropText.Text.Contains("land somewhere inside it")
            && sim.Units.Where(unit => unit.Side == CombatSide.Friendly).All(sim.AwaitingDrop),
            "choosing a site makes Ready available, while the lance stays hidden until the drop ends");
        await Capture("drop-phase");
        // A left-click on the battlefield chooses the site too.
        var field = tactical.Battlefield; var moved = site + drop.Zone.Along * 300;
        if (sim.DropSiteProblem(tactical.Slot, moved) is null && field.GetGlobalRect().HasPoint(field.GetGlobalTransformWithCanvas() * field.ScreenPoint(moved)))
        {
            var at = field.ScreenPoint(moved);
            MouseButton(field.GlobalPosition + at, Godot.MouseButton.Left, true);
            MouseButton(field.GlobalPosition + at, Godot.MouseButton.Left, false); await Frames();
            Check(drop.Site(tactical.Slot).Site is { } clicked && clicked.DistanceTo(moved) < 40, "a left-click inside the drop zone moves the drop site");
            tactical.ChooseDropSite(site); await Frames();
        }
        await Click(tactical.DropReadyButton);
        Check(sim.Drop is null && !tactical.DropBanner.Visible && !tactical.Battlefield.DropPlacing && sim.Paused && tactical.TimeMode == "Pause"
            && sim.Units.Where(unit => unit.Side == CombatSide.Friendly).All(unit => !sim.AwaitingDrop(unit) && unit.Position.DistanceTo(site) <= CombatRules.DropSiteRadius + 1e-3f),
            "Ready ends a single player's drop phase: the lance lands across its site and the battle begins paused");
        await CheckDropshipUi(tactical);
    }

    /// <summary>After the drop phase the lance comes in aboard its DropShip: nothing of it can be selected until a mech touches down,
    /// the cards count down to the drop, and the battlefield draws the DropShip hovering with its bays open as the mechs come down.</summary>
    private async Task CheckDropshipUi(CombatScreen tactical)
    {
        var sim = tactical.Simulation!; var field = tactical.Battlefield;
        var run = sim.Dropships.Single(); var first = sim.Unit(run.Units[0]);
        await Frames();
        Check(sim.Units.Where(unit => unit.Side == CombatSide.Friendly).All(unit => unit.Inbound && !field.Shown(unit)) && tactical.Selected.Count == 0
            && sim.OrderText(first).StartsWith("Drops in", StringComparison.Ordinal), "the lance waits aboard its DropShip, unselectable, counting down to its drop");
        await PressKey(Key.Key1);
        Check(tactical.Selected.Count == 0, "a mech aboard its DropShip cannot be selected");
        // Just short of braking it streaks in on its drive thrusters.
        sim.EnemyAiEnabled = false; sim.Paused = false;
        var braking = run.Arrives - 2 * CombatRules.DropshipBrakingDistance / CombatRules.DropshipApproachSpeed;
        while (sim.Elapsed + 1e-6 < braking - .2) sim.Advance(CombatRules.StepSeconds);
        sim.Paused = true; await Frames();
        var ship = field.DropshipModels.Single();
        Check(ship.Visible && ship.Thrusters(DropshipModel.ThrusterRole.Drive).All(jet => jet.Visible)
            && ship.Thrusters(DropshipModel.ThrusterRole.Lift).All(jet => !jet.Visible), "the DropShip streaks in on its drive thrusters");
        var nose = ship.GlobalPosition;
        field.Camera.Size = 160; field.Camera.Position = nose + new Vector3(-run.Heading.Y - run.Heading.X, .5f, run.Heading.X - run.Heading.Y) * 600;
        field.Camera.LookAt(nose);
        await Frames();
        await Capture("dropship-approach");
        // Run on to the drop itself: the first mech is halfway down and its DropShip is turning about above the site.
        sim.Paused = false;
        while (sim.Elapsed + 1e-6 < run.ReleaseAt(0) + CombatRules.DropshipFallSeconds / 2) sim.Advance(CombatRules.StepSeconds);
        sim.Paused = true; await Frames();
        var model = field.ModelOf(first.Id);
        var ground = sim.Terrain.HeightAt(first.Position);
        Check(ship.Visible && ship.GlobalPosition.DistanceTo(CombatViewport.World(run.Hover, ship.GlobalPosition.Y)) < 1
            && ship.GlobalPosition.Y > ground + DropshipFlight.Clearance - 10 && ship.LandingGear?.Visible == false,
            "the DropShip stays over the lance's site while it drops its mechs, high above the ground, its gear retracted");
        Check(ship.Thrusters(DropshipModel.ThrusterRole.Lift).Count() == 20 && ship.Thrusters(DropshipModel.ThrusterRole.Lift).All(jet => jet.Visible)
            && ship.Thrusters(DropshipModel.ThrusterRole.Drive).Count() == 6 && ship.Thrusters(DropshipModel.ThrusterRole.Drive).All(jet => !jet.Visible),
            "the hovering DropShip holds itself up on its lift thrusters, its drive thrusters out");
        Check(model.Visible && !field.Shown(first) && model.GlobalPosition.Y > ground + 1 && model.GlobalPosition.Y < ship.GlobalPosition.Y,
            "a released mech is drawn coming down beneath it, still off the field");
        // A close, low view of the drop from the side, then back to the lance.
        var middle = CombatViewport.World(run.Hover, ground + 30);
        field.Camera.Size = 220; field.Camera.Position = middle + new Vector3(-run.Heading.Y, .35f, run.Heading.X) * 800; field.Camera.LookAt(middle);
        await Frames();
        await Capture("dropship-drop");
        field.ResetToSelection(sim.Units.Where(unit => sim.Commands(tactical.Slot, unit)));
        sim.SkipDropships(); sim.EnemyAiEnabled = true; await Frames();
        Check(tactical.Selected.SequenceEqual([sim.Units.First(unit => sim.Commands(tactical.Slot, unit)).Id]) && field.Shown(first),
            "the first of the player's mechs to touch down is selected");
    }
}
