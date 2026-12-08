using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>Every rock formation builds a model that stays inside its simulated footprint and reaches its simulated top, on level
    /// ground and on a slope, two rocks of one shape differ and the same terrain draws the same rocks. Rendered runs save a gallery of
    /// every shape in three biomes.</summary>
    private async Task TestRockModels()
    {
        var shapes = Enum.GetValues<RockShape>();
        // Every shape twice, one behind the other, in rows of seven running onto a hillside.
        TerrainPatch[] Gallery() => [.. shapes.SelectMany((shape, i) =>
        {
            var size = BattlefieldTerrain.SizeOf(shape);
            var radius = (size.MinMetres + size.MaxMetres) / 2; var height = radius * (size.MinAspect + size.MaxAspect) / 2;
            return new[] { 0, 1 }.Select(twin => new TerrainPatch(TerrainKind.Rock, new((i % 7 - 3) * 65, (i / 7 * 2 + twin) * 60 - 90), radius, height, shape));
        })];
        foreach (var biome in new[] { Biome.Valley, Biome.Desert, Biome.Arctic })
        {
            var terrain = new BattlefieldTerrain(5, Gallery(), [new(new Vector2(0, 260), 420, 60)], biome: biome);
            var scene = BattlefieldTerrainView.Create(terrain); AddChild(scene);
            var rocks = scene.GetChildren().OfType<MeshInstance3D>().Where(node => node.Name.ToString().StartsWith("Rock", StringComparison.Ordinal)).ToArray();
            var fitted = rocks.Length == terrain.Patches.Count && rocks.All(node =>
            {
                var patch = terrain.Patches[int.Parse(node.Name.ToString()["Rock".Length..])];
                var vertices = node.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var top = terrain.HeightAt(patch.Center) + patch.Height;
                return node.GetMeta(BattlefieldTerrainView.RockShapeMeta).AsInt32() == (int)patch.Shape && vertices.Length >= 60
                    && vertices.All(vertex => new Vector2(vertex.X, vertex.Z).DistanceTo(patch.Center) <= patch.Radius + .01f && vertex.Y <= top + .01f)
                    && Math.Abs(vertices.Max(vertex => vertex.Y) - top) < .01f;
            });
            Check(fitted, $"every {biome} rock formation stays inside its footprint and reaches its top ({rocks.Length} of {terrain.Patches.Count})");
            await CaptureRocks(scene, biome);
            scene.QueueFree(); await Frames();
        }
        // On level ground, measured from each rock's own centre, two rocks of one shape differ, and the same terrain draws the same rocks.
        var level = new BattlefieldTerrain(5, Gallery(), []);
        Vector3[][] Models(Node3D scene) => [.. level.Patches.Select((patch, i) => scene.GetNode<MeshInstance3D>($"Rock{i}").Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex]
            .AsVector3Array().Select(vertex => vertex - new Vector3(patch.Center.X, 0, patch.Center.Y)).ToArray())];
        var first = BattlefieldTerrainView.Create(level); var again = BattlefieldTerrainView.Create(level);
        var models = Models(first); var repeated = Models(again);
        Check(shapes.Select((_, i) => !models[2 * i].SequenceEqual(models[2 * i + 1])).All(differ => differ),
            "two rocks of one shape are not the same model");
        Check(models.Zip(repeated).All(pair => pair.First.SequenceEqual(pair.Second)), "the same terrain draws the same rocks");
        first.Free(); again.Free();
    }

    private async Task CaptureRocks(Node3D terrain, Biome biome)
    {
        if (!_screenshots || DisplayServer.GetName() == "headless") return;
        var layer = new CanvasLayer { Layer = 100 }; AddChild(layer);
        var container = new SubViewportContainer { Stretch = true }; container.SetAnchorsPreset(Control.LayoutPreset.FullRect); layer.AddChild(container);
        var view = new SubViewport { OwnWorld3D = true }; container.AddChild(view);
        var palette = BattlefieldTerrainView.For(biome);
        view.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = palette.Sky,
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = palette.Ambient, AmbientLightEnergy = palette.AmbientEnergy } });
        view.AddChild(new DirectionalLight3D { RotationDegrees = palette.Sun, LightColor = palette.SunColor, LightEnergy = palette.SunEnergy, ShadowEnabled = true });
        terrain.GetParent().RemoveChild(terrain); view.AddChild(terrain);
        var camera = new Camera3D { Current = true, Fov = 50 }; view.AddChild(camera);
        var name = $"rock-models-{biome.ToString().ToLowerInvariant()}";
        camera.Position = new(0, 210, -330); camera.LookAt(new(0, 10, 10));
        await Frames(); await Capture(name);
        foreach (var (side, x) in new[] { ("left", -130), ("right", 130) })
        {
            camera.Position = new(x, 55, -190); camera.LookAt(new(x, 12, -40));
            await Frames(); await Capture($"{name}-{side}");
        }
        view.RemoveChild(terrain); AddChild(terrain);
        layer.QueueFree();
    }
}
