using Godot;

namespace Mech;

/// <summary>Each lance's DropShip flying in on its drive thrusters, hovering on its lift thrusters with its bomb bays open while its mechs
/// drop, and leaving; and the mechs aboard it, standing in their bays and coming down on their jets. All of it follows the battle clock, so
/// every co-op replica sees the same.</summary>
public partial class CombatViewport
{
    private sealed record DropshipView(DropshipFlight Flight, DropshipModel Model, int[] Bays);
    private readonly List<DropshipView> _dropships = [];
    /// <summary>Mechs drawn aboard or under their DropShip, which raise dust as they touch down.</summary>
    private readonly HashSet<string> _carried = [];
    /// <summary>The DropShip models in the sky or yet to fly, one per lance.</summary>
    internal IEnumerable<DropshipModel> DropshipModels => _dropships.Select(view => view.Model);

    private void ClearDropships()
    {
        foreach (var view in _dropships) { _world.RemoveChild(view.Model); view.Model.QueueFree(); }
        _dropships.Clear(); _carried.Clear();
    }

    /// <summary>Builds a model for each run the battle has, and poses every one for the battle clock.</summary>
    private void SyncDropships()
    {
        if (Simulation is null) return;
        var runs = Simulation.Dropships;
        if (_dropships.Count != runs.Count || _dropships.Zip(runs).Any(pair => pair.First.Flight.Run != pair.Second))
        {
            ClearDropships();
            foreach (var run in runs)
            {
                var flight = new DropshipFlight(run, Simulation.Terrain);
                var model = DropshipModel.Create(DropshipModel.Leopard);
                // The gear stays retracted: it never touches down.
                if (model.LandingGear is { } gear) gear.Visible = false;
                _world.AddChild(model);
                _dropships.Add(new(flight, model, flight.Bays([.. run.Units.Select(id => Simulation.Unit(id).Position)])));
            }
        }
        foreach (var view in _dropships)
        {
            var pose = view.Flight.At(Simulation.Clock);
            view.Model.Visible = pose.Visible;
            if (!pose.Visible) continue;
            view.Model.Transform = ShipTransform(pose);
            view.Model.SetDoors(pose.Doors, "BombBayDoor");
            view.Model.SetThrust(pose.Drive, pose.Lift, Simulation.Clock);
        }
    }

    private static Transform3D ShipTransform(DropshipFlight.Pose pose) =>
        new(new Basis(Vector3.Up, Mathf.Atan2(-pose.Facing.X, -pose.Facing.Y)), World(pose.Position, pose.Height));

    /// <summary>Places a mech still aboard its DropShip: standing in its bay until released, then coming down on its jets to its landing
    /// point, legs tucked, braking at the bottom. False for a mech that is not aboard one.</summary>
    private bool PlaceCarried(CombatUnit unit, MechModel model, float animationDelta)
    {
        if (Simulation is null || !unit.Inbound || Simulation.Carrier(unit) is not var (run, index)
            || _dropships.FirstOrDefault(view => view.Flight.Run == run) is not { } view)
        {
            if (_carried.Remove(unit.Id) && Simulation is not null) AddDust(unit.Position, model.Scale.X);
            return false;
        }
        _carried.Add(unit.Id);
        var clock = Simulation.Clock; var release = run.ReleaseAt(index);
        // Released from a hover, so the bay stays where it was at the release.
        var ship = view.Flight.At(Math.Min(clock, release));
        var bay = ShipTransform(ship) * view.Model.BayFloor(view.Bays[index]);
        var yaw = Mathf.Atan2(-ship.Facing.X, -ship.Facing.Y);
        model.Visible = ship.Visible; model.SetSilhouetteEnabled(false);
        model.SetCondition(unit.Intact); model.SetTorsoTwist(0);
        if (clock < release)
        {
            model.Position = bay; model.Rotation = new(0, yaw, 0);
            model.AnimateLocomotion(animationDelta, 0, unit.UnheatedWalkingSpeed, unit.UnheatedRunningSpeed, 0);
            model.SetJetting(0, clock, unit.WorkingJumpJets); _audio.Jets(unit.Id, model, false);
            return true;
        }
        var fall = Math.Clamp((float)((clock - release) / CombatRules.DropshipFallSeconds), 0, 1);
        var eased = Mathf.SmoothStep(0, 1, fall);
        var ground = World(unit.Position, Simulation.Terrain.HeightAt(unit.Position));
        model.Position = bay.Lerp(ground, eased); model.Rotation = new(0, Mathf.Atan2(-unit.Facing.X, -unit.Facing.Y), 0);
        model.AnimateJump(.12f + .88f * fall);
        // The jets light to brake the fall and cut out at touchdown.
        var jets = Mathf.SmoothStep(.35f, .6f, fall) * (1 - Mathf.SmoothStep(.97f, 1, fall));
        model.SetJetting(jets, clock, unit.WorkingJumpJets); _audio.Jets(unit.Id, model, jets > 0);
        return true;
    }
}
