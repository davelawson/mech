using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>Main menu Model Viewer (docs/ui/model-viewer.md): the catalogue groups every model by category, choosing a line shows
    /// its model, right-drag turns it as in the hangar, Space cycles its animations, and every model builds and plays them all.</summary>
    private async Task TestModelViewer()
    {
        var viewer = _app.ModelViewer;
        Check(_app.MainMenu.ModelViewerButton.Visible && !viewer.Visible, "the main menu offers the Model Viewer");
        await Click(_app.MainMenu.ModelViewerButton);
        Check(viewer.Visible && !_app.MainMenu.Visible && _app.Navigation.CurrentScreen == CommandScreen.ModelViewer,
            "Model Viewer opens its own screen over the main menu");
        Check(viewer.Catalogue.HasFocus(), "the catalogue takes focus");

        int Count(ModelCategory category) => viewer.Entries.Count(entry => entry.Category == category);
        Check(Count(ModelCategory.Mechs) == DraftCatalog.AllMechs.Length && Count(ModelCategory.Vehicles) == 49
            && Count(ModelCategory.Dropships) == 1 && Count(ModelCategory.Buildings) == BuildingDesigns.All.Count
            && Count(ModelCategory.TerrainFeatures) == Enum.GetValues<BattlefieldTerrainView.TreeModel>().Length + Enum.GetValues<RockShape>().Length,
            $"the catalogue lists every mech, vehicle, dropship, building, tree and rock formation ({string.Join(", ", Enum.GetValues<ModelCategory>().Select(Count))})");
        var headings = viewer.Catalogue.GetRoot().GetChildren().Select(item => item.GetText(0)).ToArray();
        Check(headings.SequenceEqual(["Mechs", "Vehicles", "DropShips", "Buildings", "Terrain Features"]), $"the catalogue is grouped by category ({string.Join(", ", headings)})");
        var mechGroups = viewer.Catalogue.GetRoot().GetChild(0).GetChildren().Select(item => item.GetText(0)).ToArray();
        Check(mechGroups.SequenceEqual(["Light", "Medium", "Heavy", "Assault"]), "mechs are listed by weight class");
        Check(viewer.Selected == viewer.Entries[0] && viewer.Stage.Subject is MechSubject && viewer.NameLabel.Text == viewer.Entries[0].Name,
            "the lightest mech is on the stage when the viewer first opens");

        // Space cycles the animations, even with the Back button focused, and wraps to the first.
        var animations = viewer.Stage.Subject!.Animations;
        Check(animations.Take(3).SequenceEqual(["Standing", "Walking", "Running"]) && animations[^1] == "Knockdown and stand up",
            $"a mech plays its gaits and knockdown ({string.Join(", ", animations)})");
        viewer.BackButton.GrabFocus(); await Frames();
        await PressKey(Key.Space);
        Check(viewer.Visible && viewer.Stage.Animation == 1 && viewer.AnimationLabel.Text == $"Animation 2 of {animations.Count}: Walking",
            "Space plays the next animation instead of pressing the focused button");
        for (var i = 1; i < animations.Count; i++) await PressKey(Key.Space);
        Check(viewer.Stage.Animation == 0, "after the last animation Space returns to the first");

        // Choosing another line shows its model at rest; one without animations says so and ignores Space.
        var building = viewer.Entries.ToList().FindIndex(entry => entry.Category == ModelCategory.Buildings);
        viewer.Show(building); await Frames();
        Check(viewer.Stage.Subject is BuildingSubject && viewer.Catalogue.GetSelected()?.GetText(0) == viewer.Entries[building].Name
            && viewer.AnimationLabel.Text == "No animations", "a building shows on the stage and has no animations");
        await PressKey(Key.Space);
        Check(viewer.Stage.Animation == 0 && viewer.Visible, "Space does nothing for a model without animations");
        // Vehicles sound on the stage; a model without sounds silences it.
        var tank = viewer.Entries.ToList().FindIndex(entry => entry.Category == ModelCategory.Vehicles && entry.Group == "Tracked");
        viewer.Show(tank); await Frames();
        Check(viewer.Stage.Sounds.Keys.SequenceEqual([Cue.EngineTracked]) && viewer.Stage.Sounds[Cue.EngineTracked].Playing,
            "a tank idles its engine on the stage");
        viewer.Show(building); await Frames();
        Check(viewer.Stage.Sounds.Count == 0, "a model without sounds leaves the stage silent");
        viewer.Show(0); await Frames();

        // The hangar's right-drag turns the model and eases it back to front-on.
        var at = viewer.Stage.GetGlobalRect().GetCenter();
        MouseMotion(at, Vector2.Zero);
        MouseButton(at, Godot.MouseButton.Right, true); await Frames();
        MouseMotion(at + new Vector2(43, 4), new Vector2(43, 4)); await Frames();
        Check(viewer.Visible && Math.Abs(Mathf.RadToDeg(viewer.Stage.Yaw) - 21.5f) < .01f, "right drag turns the model half a degree per pixel");
        MouseButton(at + new Vector2(43, 4), Godot.MouseButton.Right, false); await Frames();
        Check(viewer.Visible, "releasing a drag stays in the viewer");
        viewer.Stage._Process(.35);
        Check(viewer.Stage.Yaw == 0, "the model is front-on again within 0.3 seconds");

        // Every model builds, frames and plays each of its animations from start to finish.
        var failures = new List<string>();
        foreach (var entry in viewer.Entries)
        {
            var subject = entry.Build();
            var holder = new Node3D(); AddChild(holder); holder.AddChild(subject.Root);
            var bounds = subject.FrameBounds;
            if (!(bounds.Size.X > .5f && bounds.Size.Y > .5f && bounds.Size.Z > .5f && bounds.End.Y < 200)) failures.Add($"{entry.Name} frames {bounds}");
            for (var animation = 0; animation < subject.Animations.Count; animation++)
            {
                subject.Begin(animation);
                for (var time = 0f; time < 12; time += .25f) subject.Animate(animation, time, .25f);
                var position = subject.Root.Position;
                if (!float.IsFinite(position.Y) || position.Y < -5 * MechModel.MetresPerModelUnit) failures.Add($"{entry.Name} {subject.Animations[animation]} at {position}");
            }
            if (subject.Animations.Count > 0) subject.Begin(0);
            holder.QueueFree();
        }
        Check(failures.Count == 0, $"every model builds and plays its animations ({string.Join("; ", failures.Take(5))})");
        var vehicles = viewer.Entries.Where(entry => entry.Category == ModelCategory.Vehicles).Select(entry => entry.Build()).ToArray();
        Check(vehicles.All(vehicle => vehicle.Animations.Count >= 2), "every vehicle has an animation beyond standing still");
        foreach (var vehicle in vehicles) vehicle.Root.Free();
        // The Leopard's bay doors open from shut and close again over the cycle.
        var leopard = viewer.Entries.Single(entry => entry.Category == ModelCategory.Dropships).Build();
        var doors = leopard.Root.FindChildren("*BayDoor*_*", "Node3D", true, false).OfType<Node3D>().ToArray();
        var shut = doors.Select(door => door.Transform).ToArray();
        leopard.Begin(1); leopard.Animate(1, 9, 0);
        var moved = doors.Where((door, i) => !door.Transform.IsEqualApprox(shut[i])).Count();
        leopard.Animate(1, 0, 0);
        Check(leopard.Animations.SequenceEqual(["Landed", "Bay doors"]) && moved >= 16 && doors.Select((door, i) => door.Transform.IsEqualApprox(shut[i])).All(same => same),
            $"the Leopard's side and bomb bay doors open and close ({moved} parts move)");
        leopard.Root.Free();
        await CaptureModelViewer(viewer);

        await PressKey(Key.Escape);
        Check(_app.MainMenu.Visible && !viewer.Visible && _app.MainMenu.ModelViewerButton.HasFocus(), "Escape returns to the main menu");
        await Click(_app.MainMenu.ModelViewerButton);
        Check(viewer.Visible && viewer.Selected == viewer.Entries[0], "reopening keeps the model last on the stage");
        await RightClick(viewer.Stage.GetGlobalRect().GetCenter());
        Check(_app.MainMenu.Visible && !viewer.Visible, "a still right click returns to the main menu");
    }

    /// <summary>With --screenshots, saves the viewer showing one model of each category (`model-viewer-*` screenshots).</summary>
    private async Task CaptureModelViewer(ModelViewerScreen viewer)
    {
        if (!_screenshots || DisplayServer.GetName() == "headless") return;
        foreach (var name in new[] { "Atlas AS7-D", "Manticore", "Warrior", "Leopard", "Oak", "Mesa" })
        {
            var index = viewer.Entries.ToList().FindIndex(entry => entry.Name == name);
            if (index < 0) continue;
            // The Leopard's bay doors take 6.5 seconds to open fully.
            viewer.Show(index); viewer.NextAnimation(); await Delay(name == "Leopard" ? 7 : .6);
            await Capture($"model-viewer-{name.Split(' ')[0].ToLowerInvariant()}");
        }
        var building = viewer.Entries.ToList().FindIndex(entry => entry.Category == ModelCategory.Buildings);
        viewer.Show(building); await Frames(); await Capture("model-viewer-building");
        viewer.Show(0); await Frames();
    }
}
