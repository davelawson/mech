using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    private async Task TestShoulderView() { await TestShoulderCamera(); await TestSightLines(); }

    /// <summary>T cycles the shoulder view through the selection and back, and everything that ends or moves the view.</summary>
    private async Task TestShoulderCamera()
    {
        var roster = ForceRoster.Create("Shoulder view", [DraftCatalog.Mech("locust"), DraftCatalog.Mech("griffin"), DraftCatalog.Mech("atlas")], TestPilots.Warriors.Take(3));
        for (var i = 0; i < 3; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var tactical = new CombatScreen { Theme = Ui.CreateTheme(), Size = new Vector2(1440, 900) };
        AddChild(tactical);
        var field = tactical.Battlefield; var orders = 0;
        void OnCommand(Vector2 ground, string? target, MovementMode? mode, bool queue) => orders++;
        field.CommandRequested += OnCommand;
        // The office under the battle would take its right-clicks.
        _app.SetProcessInput(false);
        try
        {
            tactical.Open(roster, roster.Mechs[0].Id);
            tactical.MirrorMatchButton.EmitSignal(BaseButton.SignalName.Pressed);
            foreach (var choice in tactical.ForceChoices) choice.ButtonPressed = true;
            tactical.TerrainSeedInput.Text = "183"; tactical.ChooseBiome(Biome.Valley);
            tactical.Begin(CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(mech => mech.Id), BattlefieldTerrain.Flat, dropPhase: true)); await Frames();
            bool KeyPress(Key key) => tactical.HandleKey(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
            KeyPress(Key.T); await Frames();
            Check(field.ShoulderMech is null, "no shoulder view before the mechs have dropped");
            await Land(tactical);
            var sim = tactical.Simulation!; sim.Paused = true; sim.NerveChecksEnabled = false;
            foreach (var unit in sim.Units) unit.Firing = FiringMode.HoldFire;
            var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
            string[] Ids(params int[] slots) => [.. slots.Select(slot => friends[slot].Id)];
            tactical._Process(.15); tactical.Battlefield._Process(.15); await Frames();

            var overhead = (field.Camera.Transform, field.Camera.Size, field.Camera.Near, field.Camera.Projection);
            bool Overhead() => field.ShoulderMech is null && field.Camera.Transform.IsEqualApprox(overhead.Transform)
                && field.Camera.Size == overhead.Size && field.Camera.Near == overhead.Near && field.Camera.Projection == overhead.Projection;

            tactical.SelectUnits([], false); KeyPress(Key.T); await Frames();
            Check(Overhead(), "T does nothing with nothing selected");
            tactical.SelectUnits(Ids(0), false); KeyPress(Key.T); await Frames();
            Check(field.ShoulderMech == friends[0].Id && field.Camera.Projection == Camera3D.ProjectionType.Perspective, "T looks over the selected mech's shoulder in perspective");
            KeyPress(Key.T); await Frames();
            Check(Overhead(), "T again restores the overhead camera exactly");

            // Selected out of order, with the middle mech left out.
            tactical.SelectUnits(Ids(2), false); tactical.SelectUnits(Ids(0), true);
            KeyPress(Key.T); var first = field.ShoulderMech; KeyPress(Key.T); var second = field.ShoulderMech; KeyPress(Key.T); await Frames();
            Check(first == friends[0].Id && second == friends[2].Id && Overhead(),
                $"T steps through the selection in lance order and returns overhead after the last: {first}, {second}, {field.ShoulderMech}");

            // Behind, above and to the right of the mech, facing where its torso points.
            var mech = friends[1];
            tactical.SelectUnits(Ids(1), false); mech.TorsoTwist = Mathf.DegToRad(40); KeyPress(Key.T); await Frames();
            var facing = CombatViewport.World(mech.TorsoFacing);
            Vector3 Offset() => field.Camera.Position - CombatViewport.World(mech.Position, sim.Terrain.HeightAt(mech.Position));
            float Heading() => Mathf.RadToDeg(new Vector2(-field.Camera.Basis.Z.X, -field.Camera.Basis.Z.Z).AngleTo(mech.TorsoFacing));
            Check(Offset().Dot(facing) < -5 && Offset().Dot(facing.Cross(Vector3.Up)) > 2 && Offset().Y > field.ModelOf(mech.Id).Height * .8f,
                $"the camera sits behind, right of and above the mech: {Offset()} facing {facing}");
            Check(Math.Abs(Heading()) < .5f, $"the view faces the torso, not the legs: {Heading()}° off");
            Check(field.SilhouetteMask.GetCamera3D() is { } mask && mask.Projection == field.Camera.Projection && mask.Fov == field.Camera.Fov
                && mask.GlobalTransform.IsEqualApprox(field.Camera.GlobalTransform), "the outline mask sees the same view");
            await Capture("shoulder-view");
            mech.TorsoTwist = Mathf.DegToRad(-40); await Frames();
            Check(Math.Abs(Heading()) is > 1 and < 80, $"the view turns after the torso without jumping: {Heading()}° off");
            tactical._Process(1.5); tactical.Battlefield._Process(1.5); await Frames();
            Check(Math.Abs(Heading()) < 2, $"and settles on it: {Heading()}° off");

            // Looking around and the wheel stay in the view.
            var at = field.GlobalPosition + field.Size / 2;
            var distance = Offset().Length();
            for (var i = 0; i < 4; i++) { MouseButton(at, Godot.MouseButton.WheelDown, true); MouseButton(at, Godot.MouseButton.WheelDown, false); }
            await Frames();
            Check(field.ShoulderMech == mech.Id && Offset().Length() > distance + 2 && field.Camera.Size == overhead.Size, "the wheel moves the shoulder camera back and leaves the overhead zoom alone");
            await BeginCameraOrbit(at); CameraMotion(at, new Vector2(80, -100)); await Frames();
            MouseButton(at, Godot.MouseButton.Right, false); await Frames();
            Check(field.ShoulderMech == mech.Id && Math.Abs(Math.Abs(Heading()) - 20) < 2 && field.Camera.Basis.Z.Y < -.2f && orders == 0,
                $"right-drag looks around, right and up: {Heading()}°, {-field.Camera.Basis.Z.Y} up, {orders} orders");
            var sky = new Vector2(field.Size.X / 2, 160);
            Check(field.GroundUnder(sky) is null, "there is no ground under the sky");
            await RightClick(field.GlobalPosition + sky);
            Check(orders == 0, "a right-click on the sky orders nothing");
            KeyPress(Key.T); KeyPress(Key.T); await Frames();
            Check(field.ShoulderMech == mech.Id && Math.Abs(Heading()) < 2, "returning to the view faces the torso again");
            var ahead = mech.Position + mech.TorsoFacing * 60;
            if (field.GroundUnder(field.ScreenPoint(ahead)) is { } seen)
                Check(seen.DistanceTo(ahead) < 25, $"ground picking follows the perspective view: {seen} for {ahead}");
            // A point behind the camera is cut off rather than mirrored onto the screen.
            Vector3 Along(float metres) => field.Camera.Position - field.Camera.Basis.Z * metres;
            Check(field.ScreenLine(Along(-200), Along(-20)) is null && field.ScreenLine(Along(-200) + field.Camera.Basis.Y * 5, Along(200)) is { } cut
                    && cut.To.DistanceTo(field.Size / 2) < 2 && new Rect2(Vector2.Zero, field.Size).Grow(101).HasPoint(cut.From),
                "overlay lines are cut off at the camera and the screen's edge");

            // Selection changes.
            tactical.SelectUnits(Ids(2, 1), false); await Frames();
            Check(field.ShoulderMech == mech.Id, "adding to the selection keeps the followed mech");
            tactical.SelectUnits(Ids(2, 0), false); await Frames();
            Check(field.ShoulderMech == friends[0].Id, "a selection without the followed mech moves the view to its first");
            tactical.SelectUnits([], false); await Frames();
            Check(Overhead(), "clearing the selection restores the overhead camera");

            // Every way of moving the overhead camera leaves the view first.
            tactical.SelectUnits(Ids(0), false);
            async Task Leaves(string what, Action move)
            {
                KeyPress(Key.T); await Frames();
                var entered = field.ShoulderMech is not null;
                move(); await Frames();
                Check(entered && field.ShoulderMech is null && field.Camera.Projection == Camera3D.ProjectionType.Orthogonal, $"{what} leaves the shoulder view");
            }
            await Leaves("panning", () => CameraStep(field, .01, Key.W));
            await Leaves("Home", () => KeyPress(Key.Home));
            Near(field.Camera.Size, 6600, "Home from the shoulder view frames the arena");
            await Leaves("backtick", () => KeyPress(Key.Quoteleft));
            await Leaves("a card focus", () => tactical.PressUnitCard(friends[0].Id, false));
            Check(field.Gliding, "and the card focus glides as usual");
            tactical._Process(CombatViewport.FocusSeconds + .2); tactical.Battlefield._Process(CombatViewport.FocusSeconds + .2); await Frames();

            // A mech out of the fight drops the view.
            tactical.SelectUnits(Ids(0, 1), false); KeyPress(Key.T); await Frames();
            var torso = friends[0].Locations[MechLocation.CenterTorso];
            friends[0].ApplyDamage(MechLocation.CenterTorso, torso.Armor + torso.Structure); await Frames();
            Check(friends[0].Defeated && field.ShoulderMech is null, "the view ends when its mech is out of the fight");
            KeyPress(Key.T); await Frames();
            Check(field.ShoulderMech == friends[1].Id, "a mech out of the fight is skipped");
            tactical.Begin(sim); await Frames();
            Check(field.ShoulderMech is null && field.Camera.Projection == Camera3D.ProjectionType.Orthogonal, "a new battle opens under the overhead camera");
        }
        finally { field.CommandRequested -= OnCommand; _app.SetProcessInput(true); tactical.QueueFree(); await Frames(); }
    }

    /// <summary>Lines from the followed mech to each detected enemy, clear or cut off by a rock, in a hand-built battle.</summary>
    private async Task TestSightLines()
    {
        var roster = ForceRoster.Create("Sight lines", [DraftCatalog.Mech("griffin"), DraftCatalog.Mech("atlas")], TestPilots.Warriors.Take(2));
        for (var i = 0; i < 2; i++) roster.Assign(roster.Mechs[i].Id, roster.Warriors[i].Id);
        var field = new CombatViewport { Size = new Vector2(1440, 900) };
        AddChild(field);
        try
        {
            foreach (var biome in new[] { Biome.Grassland, Biome.Lunar })
            {
                // A rock low enough for the camera to see over, with one enemy behind it and one in the open.
                var terrain = new BattlefieldTerrain(3, [new(TerrainKind.Rock, new Vector2(-40, 100), 20, 9)], [], biome: biome);
                var sim = CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(unit => unit.Id), terrain);
                sim.Paused = true;
                var friends = sim.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
                var enemies = sim.Units.Where(unit => unit.Side == CombatSide.Enemy).ToArray();
                friends[0].Position = new Vector2(0, 200); friends[0].Facing = Vector2.Up; friends[0].TorsoTwist = 0; friends[1].Position = new Vector2(-160, 200);
                // Straight through the rock's centre, and off to the right.
                enemies[0].Position = new Vector2(-80, 0); enemies[1].Position = new Vector2(60, 0);
                sim.RefreshDetection(); field.Display(sim);
                // The other mech keeps the hidden enemy detected.
                Check(field.SightLines.Count == 0, "no sight lines under the overhead camera");
                field.Selection = [friends[0].Id]; field.CycleShoulderView(); await Frames();
                foreach (var line in field.SightLines)
                    Check(line.BlockedAt is null == sim.Sight(friends[0], line.Enemy) && sim.Sight(friends[0], line.Enemy) == sim.Sight(line.Enemy, friends[0]),
                        $"the sight line to {line.Enemy.Spec.Chassis} agrees with the simulation, both ways");
                var clear = field.SightLines.Single(line => line.Enemy == enemies[1]);
                Check(clear.BlockedAt is null && Math.Abs(clear.From.Y - BattlefieldTerrain.EyeHeight) < .01f
                    && clear.From.DistanceTo(CombatViewport.World(friends[0].Position, BattlefieldTerrain.EyeHeight)) < .01f, "an open enemy's line is clear, eye to eye");
                if (sim.Detected(CombatSide.Friendly, enemies[0].Id))
                {
                    var blocked = field.SightLines.Single(line => line.Enemy == enemies[0]);
                    var stop = blocked.From.Lerp(blocked.To, blocked.BlockedAt ?? 1);
                    Check(blocked.BlockedAt is not null && Math.Abs(new Vector2(stop.X, stop.Z).DistanceTo(new Vector2(-40, 100)) - 20) < .5f,
                        $"a line through a rock stops at the rock's near face: {stop}");
                }
                else Check(false, "the enemy behind the rock is detected by the other mech");
                await Delay(.2);
                await Capture($"shoulder-sight-{biome.ToString().ToLowerInvariant()}");
                enemies[1].ApplyDamage(MechLocation.CenterTorso, enemies[1].Locations[MechLocation.CenterTorso].Armor + enemies[1].Locations[MechLocation.CenterTorso].Structure);
                Check(field.SightLines.All(line => line.Enemy != enemies[1]), "a defeated enemy has no sight line");

                // A rock right behind the mech pulls the camera in rather than swallowing it.
                var walled = new BattlefieldTerrain(4, [new(TerrainKind.Rock, new Vector2(0, 230), 20, 60)], [], biome: biome);
                var close = CombatSimulation.DeployOnTerrain(roster, roster.Mechs.Select(unit => unit.Id), walled);
                var backed = close.Units.First(unit => unit.Side == CombatSide.Friendly);
                backed.Position = new Vector2(0, 205); backed.Facing = Vector2.Up; backed.TorsoTwist = 0;
                field.Display(close); field.Selection = [backed.Id]; field.CycleShoulderView(); await Frames();
                var camera = field.Camera.Position;
                Check(new Vector2(camera.X, camera.Z).DistanceTo(new Vector2(0, 230)) > 20 && camera.Y > field.ModelOf(backed.Id).Height,
                    $"the camera stays out of a rock behind the mech: {camera}");
                await Frames(); await Capture($"shoulder-wall-{biome.ToString().ToLowerInvariant()}");
            }
        }
        finally { field.QueueFree(); await Frames(); }
    }
}
