using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>Every premade building builds its mesh within its solid blocks, and generated settlements render every building and
    /// their streets. With --screenshots, contact sheets of all 50 designs and views of settlements in each biome go to TestResults/.</summary>
    private async Task TestBuildingVisuals()
    {
        GetWindow().Size = new Vector2I(1440, 900);
        // The battlefield renders in its own viewport, as in battle, so colours and light match the game's.
        var container = new SubViewportContainer { Name = "BuildingStage", Stretch = true, Size = new Vector2(1440, 900) };
        var viewport = new SubViewport { OwnWorld3D = true, Size = new Vector2I(1440, 900) };
        var stage = new Node3D();
        container.AddChild(viewport); viewport.AddChild(stage);
        AddChild(container);
        var camera = new Camera3D { Current = true, Fov = 40, Far = 8000 };
        stage.AddChild(camera);
        Node? lighting = null;
        void Light(Biome biome)
        {
            lighting?.QueueFree();
            var (sun, environment) = BattlefieldTerrainView.Lighting(biome);
            sun.ShadowEnabled = true;
            lighting = new Node3D { Name = "Lighting" };
            lighting.AddChild(sun); lighting.AddChild(new WorldEnvironment { Environment = environment });
            BattlefieldTerrainView.SetPerspectiveSky(environment, true);
            stage.AddChild(lighting);
        }
        try
        {
            foreach (var design in BuildingDesigns.All)
            {
                var mesh = BattlefieldTerrainView.BuildingMesh(design, design.Biomes[0], design.Index * 7919, 0);
                var bounds = mesh.GetAabb();
                Check(mesh.GetSurfaceCount() > 0 && bounds.End.Y <= design.Height + .01f && bounds.Position.Y >= -1.01f
                    && Math.Max(Math.Max(-bounds.Position.X, bounds.End.X), Math.Max(-bounds.Position.Z, bounds.End.Z)) <= design.Reach + 1.2f,
                    $"{design.Name} is drawn within its blocks: {bounds}");
            }

            // Contact sheets: 25 designs each, in their first biome's colours, on a plain ground.
            Light(Biome.Valley);
            const int perSheet = 25; const float spacing = 34;
            for (var sheet = 0; sheet * perSheet < BuildingDesigns.All.Count; sheet++)
            {
                var holder = new Node3D { Name = $"Sheet{sheet}" };
                stage.AddChild(holder);
                holder.AddChild(new MeshInstance3D
                {
                    Mesh = new PlaneMesh { Size = new Vector2(spacing * 6, spacing * 6) }, Position = new Vector3(0, -.05f, 0),
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("47522f"), Roughness = 1 },
                });
                foreach (var (design, index) in BuildingDesigns.All.Skip(sheet * perSheet).Take(perSheet).Select((design, index) => (design, index)))
                {
                    var at = new Vector3((index % 5 - 2) * spacing, 0, (index / 5 - 2) * spacing);
                    holder.AddChild(new MeshInstance3D { Mesh = BattlefieldTerrainView.BuildingMesh(design, design.Biomes[0], design.Index * 7919, 0), Position = at });
                    holder.AddChild(new Label3D
                    {
                        Text = design.Name, Position = at + new Vector3(0, .3f, spacing * .42f), RotationDegrees = new Vector3(-90, 0, 0),
                        FontSize = 96, PixelSize = .032f, Modulate = Colors.White, OutlineSize = 20,
                    });
                }
                // Orthographic, looking down at 60°, so every row and its label fits the frame.
                camera.Projection = Camera3D.ProjectionType.Orthogonal; camera.Size = 158;
                camera.Position = new Vector3(0, 300 * MathF.Sin(Mathf.Pi / 3), 300 * MathF.Cos(Mathf.Pi / 3)); camera.LookAt(new Vector3(0, 0, 4));
                await Frames();
                var frame = viewport.GetVisibleRect();
                Check(holder.GetChildren().OfType<Label3D>().All(label => frame.HasPoint(camera.UnprojectPosition(label.Position))
                        && frame.HasPoint(camera.UnprojectPosition(label.Position - new Vector3(0, 0, spacing * .42f) + Vector3.Up * 14))),
                    $"contact sheet {sheet + 1} frames every design and its label");
                await Capture($"buildings-{sheet + 1}");
                holder.QueueFree();
            }

            // Settlements on generated battlefields, the largest of each seen from above and to one side.
            (int Seed, Biome Biome)[] maps = [(183, Biome.Valley), (7, Biome.Highlands), (183, Biome.Desert), (-41, Biome.Tropical), (183, Biome.Arctic),
                (183, Biome.Lunar), (7, Biome.Archipelago), (183, Biome.Volcanic), (183, Biome.Toxic), (7, Biome.Grassland)];
            foreach (var (seed, biome) in _screenshots ? maps : maps.Take(1))
            {
                var terrain = BattlefieldTerrain.Generate(seed, biome);
                var view = BattlefieldTerrainView.Create(terrain);
                stage.AddChild(view);
                Light(biome);
                Check(view.GetChildren().Count(node => node.Name.ToString().StartsWith("Building")) == terrain.Buildings.Count
                    && view.GetNodeOrNull("Streets") is not null, $"{biome} renders every building and its streets");
                foreach (var settlement in terrain.Buildings.GroupBy(building => building.Cluster).OrderByDescending(group => group.Count()).Take(2))
                {
                    var middle = settlement.Aggregate(Vector2.Zero, (sum, building) => sum + building.Center) / settlement.Count();
                    var radius = settlement.Max(building => building.Center.DistanceTo(middle) + building.Reach);
                    var focus = new Vector3(middle.X, terrain.HeightAt(middle), middle.Y);
                    camera.Projection = Camera3D.ProjectionType.Perspective;
                    camera.Position = focus + new Vector3(radius * .35f, radius * .9f + 30, radius * 1.1f + 40); camera.LookAt(focus);
                    await Frames(); await Capture($"settlement-{biome}-{seed}-{settlement.Key}".ToLowerInvariant());
                }
                view.QueueFree(); await Frames();
            }
        }
        finally
        {
            container.QueueFree(); await Frames();
        }
    }
}
