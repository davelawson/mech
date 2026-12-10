using System.Text.Json;
using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>Every prepared vehicle in Data/vehicle-models.json loads with its shared paint, rests on the ground at
    /// its recorded size, and keeps the pivots, weapons and firing markers its manifest lists (docs/assets/vehicle-preparation.md).</summary>
    private void TestVehicleModels()
    {
        using var data = JsonDocument.Parse(System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Data/vehicle-models.json")));
        var vehicles = data.RootElement.GetProperty("vehicles").EnumerateArray().Select(v => v.GetProperty("id").GetString()!).ToArray();
        Check(vehicles.Length == 49, $"49 prepared vehicles are listed, not {vehicles.Length}");
        foreach (var id in vehicles)
        {
            using var manifest = JsonDocument.Parse(System.IO.File.ReadAllText(ProjectSettings.GlobalizePath($"res://Assets/Models/Vehicles/{id}.json")));
            var root = GD.Load<PackedScene>($"res://Assets/Models/Vehicles/{id}.glb").Instantiate<Node3D>();
            AddChild(root);
            try
            {
                var meshes = root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToArray();
                var points = meshes.SelectMany(mesh => mesh.Mesh.GetFaces().Select(point => mesh.GlobalTransform * point)).ToArray();
                var low = new Vector3(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z));
                var high = new Vector3(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z));
                var size = manifest.RootElement.GetProperty("size_metres");
                var expected = new Vector3(size.GetProperty("width").GetSingle(), size.GetProperty("height").GetSingle(),
                    size.GetProperty("length").GetSingle()) / MechModel.MetresPerModelUnit;
                var error = ((high - low) - expected).Abs();
                Check(Math.Abs(low.Y) < .005f && Math.Max(error.X, Math.Max(error.Y, error.Z)) < .01f,
                    $"{id} rests on the ground at its recorded {expected * MechModel.MetresPerModelUnit} metres, not {(high - low) * MechModel.MetresPerModelUnit} from {low.Y}");

                var materials = meshes.SelectMany(mesh => Enumerable.Range(0, mesh.Mesh.GetSurfaceCount()).Select(mesh.Mesh.SurfaceGetMaterial)).ToArray();
                Check(materials.All(material => material is StandardMaterial3D) && materials.OfType<StandardMaterial3D>().Any(paint =>
                        paint.AlbedoTexture?.ResourcePath.StartsWith("res://Assets/Models/Vehicles/Textures/", StringComparison.Ordinal) == true
                        && paint.NormalEnabled && paint.NormalTexture is not null),
                    $"{id} uses the shared baked vehicle paint and normal maps");

                foreach (var pivot in manifest.RootElement.GetProperty("pivots").EnumerateObject())
                    Check(root.FindChild(pivot.Name, true, false) is Node3D, $"{id} keeps its {pivot.Name} pivot");
                var markerCount = 0;
                foreach (var weapon in manifest.RootElement.GetProperty("weapons").EnumerateArray())
                {
                    var node = root.FindChild(weapon.GetProperty("node").GetString()!, true, false) as Node3D;
                    var markers = weapon.GetProperty("markers").EnumerateArray().Select(m => m.GetString()!).ToArray();
                    markerCount += markers.Length;
                    Check(node is not null && markers.All(marker => node.FindChild(marker, false, false) is Node3D),
                        $"{id} {weapon.GetProperty("weapon").GetString()} keeps its mount and {markers.Length} firing markers");
                }
                Check(markerCount > 0, $"{id} has firing markers");
            }
            finally { RemoveChild(root); root.Free(); }
        }

        foreach (var file in DirAccess.GetFilesAt("res://Assets/Models/Vehicles/Textures").Where(f => f.EndsWith(".png", StringComparison.Ordinal)))
        {
            var import = new ConfigFile();
            Check(import.Load($"res://Assets/Models/Vehicles/Textures/{file}.import") == Error.Ok
                && import.GetValue("params", "compress/mode").AsInt32() == 1
                && import.GetValue("params", "process/size_limit").AsInt32() == (int)MechTextureSize.X
                && import.GetValue("params", "compress/normal_map").AsInt32() == (file.EndsWith("_Normal.png", StringComparison.Ordinal) ? 1 : 2),
                $"vehicle texture {file} has the mech texture import settings");
        }
        GD.Print($"Prepared vehicles: {vehicles.Length} models load with shared paint, ground contact and firing markers");
    }
}
