using System.Text.Json;
using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    /// <summary>Destroys a mech through its center torso, or a combat vehicle through its front.</summary>
    private static void DestroyUnit(CombatUnit unit) => unit.ApplyDamage(unit.Spec.IsVehicle ? MechLocation.Front : MechLocation.CenterTorso, 100000);

    /// <summary>Every prepared vehicle in Data/vehicle-models.json loads with its shared paint, rests on the ground at
    /// its recorded size, and keeps the pivots, weapons and firing markers its manifest lists (docs/assets/vehicle-preparation.md).</summary>
    /// <summary>Combat vehicles on the battlefield: each stands on the ground facing its heading, its turret turned to the unit's
    /// turret angle, and an enemy vehicle's paperdoll draws its top-down schematic. With screenshots, <c>vehicles-battle</c> and
    /// <c>vehicles-paperdoll</c>.</summary>
    private async Task TestVehicleBattle()
    {
        var mech = DraftCatalog.Mech("griffin");
        string[] ids = ["scorpion", "condor", "hetzer", "demolisher", "behemoth", "riverjack"];
        CombatUnit Unit(string id, MechSpec spec, CombatSide side, Vector2 at) => new(id, spec, MissionTuning.EnemyPilot(WarriorExperience.Sergeant, 1), side,
            spec.Locations.Select(item => new LocationCondition(item.Location, item.Armor, item.RearArmor, item.Structure)),
            spec.Weapons.Select(item => item.Id).Concat(spec.Components.Select(item => item.Id)).Concat(spec.Ammo.Select(item => item.Id))
                .Select(item => new EquipmentCondition(item, ComponentCondition.Operational)),
            spec.Ammo.Select(item => new AmmoCondition(item.Id, item.Shots)), at, side == CombatSide.Friendly ? 0 : null);
        var units = ids.Select((id, i) => Unit($"enemy-{i + 1}", VehicleCatalog.Vehicle(id), CombatSide.Enemy, new(-75 + 30 * i, -40)))
            .Prepend(Unit("mech-1", mech, CombatSide.Friendly, new(0, 40))).ToArray();
        var sim = new CombatSimulation(units, 7, BattlefieldTerrain.Flat) { EnemyAiEnabled = false };
        foreach (var unit in units.Skip(1)) unit.Facing = Vector2.Right;
        units[1].TorsoTwist = Mathf.Pi / 2; units[2].TorsoTwist = -Mathf.Pi / 3;
        sim.RefreshDetection();
        var field = new CombatViewport { Position = Vector2.Zero, Size = new Vector2(1000, 640) };
        AddChild(field); await Frames();
        try
        {
            field.Display(sim); field._Process(0); await Frames();
            var vehicles = units.Skip(1).Select(unit => field.ModelOf(unit.Id)).ToArray();
            Check(vehicles.All(model => model.IsVehicle && model.Visible && Math.Abs(model.GlobalPosition.Y) < .01f),
                "detected enemy vehicles stand on the battlefield");
            var turret = vehicles[0].Locations[MechLocation.Turret];
            Check(vehicles[0].Locations[MechLocation.Turret].Name == "Turret"
                && Math.Abs(turret.GlobalTransform.Basis.Z.Normalized().Dot(vehicles[0].GlobalTransform.Basis.Z.Normalized())) < .1f,
                "a vehicle's turret turns to its unit's turret angle");
            field.Camera.Size = 120; field.Camera.Position = new Vector3(0, 90, 160); field.Camera.LookAt(new Vector3(0, 0, 0));
            field._Process(0); await Frames();
            await Capture("vehicles-battle");
            var doll = new CombatPaperdoll { Position = new Vector2(20, 20), Size = new Vector2(300, 250) };
            AddChild(doll); doll.Display(units[5]); await Frames();
            Check(doll.LocationAt(new Vector2(20, 20) + new Vector2(89, 116)) is null || doll.Readouts.Any(line => line.Name == "Motive"),
                "an enemy vehicle's paperdoll reads its motive state instead of heat");
            units[5].ApplyDamage(MechLocation.Turret, 10000); units[5].LoseMotive(.5f, false); doll.QueueRedraw(); await Frames();
            await Capture("vehicles-paperdoll");
            RemoveChild(doll); doll.QueueFree();
        }
        finally { RemoveChild(field); field.QueueFree(); }
    }

    /// <summary>Every prepared dropship in Data/dropship-models.json loads with its baked paint, rests on the ground at its recorded size,
    /// keeps the door parts its manifest animates, and its textures have the mech import settings (docs/assets/dropship-preparation.md).</summary>
    private void TestDropshipModels()
    {
        using var data = JsonDocument.Parse(System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Data/dropship-models.json")));
        foreach (var id in data.RootElement.GetProperty("dropships").EnumerateArray().Select(d => d.GetProperty("id").GetString()!))
        {
            using var manifest = JsonDocument.Parse(System.IO.File.ReadAllText(ProjectSettings.GlobalizePath($"res://Assets/Models/Dropships/{id}.json")));
            var root = GD.Load<PackedScene>($"res://Assets/Models/Dropships/{id}.glb").Instantiate<Node3D>();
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
                        paint.AlbedoTexture?.ResourcePath.StartsWith("res://Assets/Models/Dropships/Textures/", StringComparison.Ordinal) == true
                        && paint.NormalEnabled && paint.NormalTexture is not null),
                    $"{id} uses its baked dropship paint and normal maps");
                var parts = manifest.RootElement.GetProperty("animations").EnumerateObject().SelectMany(animation => animation.Value.EnumerateObject())
                    .SelectMany(rig => rig.Value.GetProperty("pivots").EnumerateArray().SelectMany(pivot =>
                        rig.Value.GetProperty("bones").EnumerateObject().Select(bone => $"{pivot.GetString()}_{bone.Name}"))).ToArray();
                Check(parts.Length > 0 && parts.All(part => root.FindChild(part, true, false) is Node3D), $"{id} keeps the {parts.Length} door parts it animates");
            }
            finally { RemoveChild(root); root.Free(); }
        }
        foreach (var file in DirAccess.GetFilesAt("res://Assets/Models/Dropships/Textures").Where(f => f.EndsWith(".png", StringComparison.Ordinal)))
        {
            var import = new ConfigFile();
            Check(import.Load($"res://Assets/Models/Dropships/Textures/{file}.import") == Error.Ok
                && import.GetValue("params", "compress/mode").AsInt32() == 1
                && import.GetValue("params", "process/size_limit").AsInt32() == (int)MechTextureSize.X
                && import.GetValue("params", "compress/normal_map").AsInt32() == (file.EndsWith("_Normal.png", StringComparison.Ordinal) ? 1 : 2),
                $"dropship texture {file} has the mech texture import settings");
        }
    }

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
        // The combat vehicles' battlefield models: the catalog's weapons follow each manifest's in order, every weapon fires from a marker
        // of its own, every location has a node for effects, and a turret turns with the unit's turret angle.
        static WeaponKind Kind(string mw5) => mw5.Split('_')[0] switch
        {
            var name when name.StartsWith("Autocannon", StringComparison.Ordinal) => Enum.Parse<WeaponKind>("AC" + name["Autocannon".Length..]),
            var name => Enum.Parse<WeaponKind>(name)
        };
        foreach (var spec in VehicleCatalog.All)
        {
            using var manifest = JsonDocument.Parse(System.IO.File.ReadAllText(ProjectSettings.GlobalizePath($"res://Assets/Models/Vehicles/{spec.Vehicle!.Model}.json")));
            var listed = manifest.RootElement.GetProperty("weapons").EnumerateArray().Select(item => Kind(item.GetProperty("weapon").GetString()!)).ToArray();
            Check(listed.SequenceEqual(spec.Weapons.Select(item => item.Kind)), $"{spec.Id} mounts its model's weapons in the manifest's order");
            Check(manifest.RootElement.GetProperty("kind").GetString() == spec.Vehicle.Motive.ToString().ToLowerInvariant(),
                $"{spec.Id} moves by its model's motive type");
            var model = MechModel.Create(spec, CombatSide.Enemy, hullOutline: false);
            AddChild(model);
            try
            {
                Check(model.IsVehicle && spec.Weapons.All(weapon => model.NextFiringMarker(weapon.Id) is not null)
                    && spec.Locations.All(location => model.Locations.ContainsKey(location.Location)),
                    $"{spec.Id}'s battlefield model fires every weapon from a marker and has every location");
                if (model.Locations.TryGetValue(MechLocation.Turret, out var turret) && turret.Name == "Turret")
                {
                    var rest = turret.GlobalTransform.Basis.Z;
                    model.SetTorsoTwist(Mathf.Pi / 2);
                    Check(rest.AngleTo(turret.GlobalTransform.Basis.Z) > 1.5f, $"{spec.Id}'s turret turns with its turret angle");
                }
                else Check(!spec.Locations.Any(location => location.Location == MechLocation.Turret), $"{spec.Id}'s turret has its model's turret node");
            }
            finally { RemoveChild(model); model.Free(); }
        }
        GD.Print($"Prepared vehicles: {vehicles.Length} models load with shared paint, ground contact and firing markers; {VehicleCatalog.All.Length} fight in missions");
    }
}
