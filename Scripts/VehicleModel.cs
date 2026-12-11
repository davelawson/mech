using System.Text.Json;
using Godot;

namespace Mech;

/// <summary>A combat vehicle on the battlefield: its prepared model (docs/assets/vehicle-preparation.md) with the turret turning to
/// the unit's turret angle, wheels rolling with its speed and hovercraft riding their skirts. The hull locations are markers round
/// the hull for effects; only a lost turret disappears, since a vehicle that loses any other location is destroyed.</summary>
public partial class MechModel
{
    private Node3D? _turret, _hull;
    private Transform3D _turretRest;
    private readonly List<(Node3D Node, Transform3D Home)> _wheels = [];
    private VehicleMotive? _motive;
    private float _wheelSpin, _hoverTime;
    /// <summary>A hovercraft rides this high on its skirt, in model units.</summary>
    private const float HoverLift = .25f;
    public bool IsVehicle => _motive is not null;

    private static MechModel CreateVehicle(MechSpec spec, VehicleTraits vehicle, CombatSide side, int? lance, bool hullOutline)
    {
        var model = new MechModel { Name = "VehicleModel", ChassisId = spec.Id, _motive = vehicle.Motive };
        model.Scale = Vector3.One * MetresPerModelUnit;
        model._teamColor = TeamColor(side, lance);
        if (hullOutline)
        {
            model._outline = new ShaderMaterial { Shader = HullOutlineShader };
            model._outline.SetShaderParameter("team_color", model._teamColor);
            model._outlineWidth = .65f;
            model._outline.SetShaderParameter("outline_width", model._outlineWidth);
        }
        model._hull = new Node3D { Name = "Hull" }; model.AddChild(model._hull);
        var scene = ResourceLoader.Load<PackedScene>($"res://Assets/Models/Vehicles/{vehicle.Model}.glb")
            ?? throw new InvalidOperationException($"The prepared {vehicle.Model} vehicle could not be loaded.");
        model._hull.AddChild(scene.Instantiate<Node3D>());
        if (model._outline is not null)
            foreach (var mesh in model._hull.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                for (var surface = 0; surface < mesh.GetSurfaceOverrideMaterialCount(); surface++)
                    if (mesh.Mesh.SurfaceGetMaterial(surface) is BaseMaterial3D material)
                    { var copy = (BaseMaterial3D)material.Duplicate(); copy.NextPass = model._outline; mesh.SetSurfaceOverrideMaterial(surface, copy); }
        var bounds = model.MeasureBounds() ?? new Aabb(Vector3.Zero, Vector3.One);
        var centre = bounds.GetCenter();
        // Markers sit at the middle of each face of the hull's box; forward is negative Z.
        foreach (var (location, at) in new[]
        {
            (MechLocation.Front, new Vector3(centre.X, centre.Y, bounds.Position.Z)), (MechLocation.Rear, new Vector3(centre.X, centre.Y, bounds.End.Z)),
            (MechLocation.LeftSide, new Vector3(bounds.Position.X, centre.Y, centre.Z)), (MechLocation.RightSide, new Vector3(bounds.End.X, centre.Y, centre.Z))
        })
        {
            var marker = new Node3D { Name = location.ToString(), Position = at };
            model.AddChild(marker); model._locations[location] = marker;
        }
        if (spec.Locations.Any(item => item.Location == MechLocation.Turret) && model._hull.FindChild("Turret", true, false) is Node3D turret)
        { model._turret = turret; model._turretRest = turret.Transform; model._locations[MechLocation.Turret] = turret; }
        else if (spec.Locations.Any(item => item.Location == MechLocation.Turret))
        {
            var marker = new Node3D { Name = "Turret", Position = new(centre.X, bounds.End.Y, centre.Z) };
            model.AddChild(marker); model._locations[MechLocation.Turret] = marker;
        }
        foreach (var node in model._hull.FindChildren("Hull_*", "Node3D", true, false).OfType<Node3D>())
        {
            var name = node.Name.ToString();
            if (name.StartsWith("Hull_Wheel", StringComparison.Ordinal) || name.StartsWith("Hull_Front_Wheel", StringComparison.Ordinal))
                model._wheels.Add((node, node.Transform));
        }
        model.BindVehicleMarkers(spec, vehicle);
        model.RestBounds = model.MeasureBounds() ?? bounds;
        model.Height = model.RestBounds.End.Y * model.Scale.Y;
        return model;
    }

    /// <summary>The catalog lists a vehicle's weapons in its manifest's order, so each binds to the firing markers of the manifest
    /// weapon at the same place.</summary>
    private void BindVehicleMarkers(MechSpec spec, VehicleTraits vehicle)
    {
        var path = $"res://Assets/Models/Vehicles/{vehicle.Model}.json";
        if (!Godot.FileAccess.FileExists(path)) return;
        using var manifest = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
        var weapons = manifest.RootElement.GetProperty("weapons").EnumerateArray().ToArray();
        for (var i = 0; i < spec.Weapons.Length && i < weapons.Length; i++)
        {
            var markers = weapons[i].GetProperty("markers").EnumerateArray()
                .Select(name => _hull!.FindChild(name.GetString()!, true, false)).OfType<Node3D>().ToArray();
            if (markers.Length == 0 && _hull!.FindChild(weapons[i].GetProperty("node").GetString()!, true, false) is Node3D mount) markers = [mount];
            if (markers.Length > 0) _firingMarkers[spec.Weapons[i].Id] = markers;
        }
    }

    /// <summary>Turns the turret to its angle from the hull, positive toward the right as torso twist is.</summary>
    private void TurnTurret(float radians)
    {
        if (_turret is null) return;
        _turret.Transform = new Transform3D(new Basis(Vector3.Up, -radians) * _turretRest.Basis, _turretRest.Origin);
    }

    /// <summary>Wheels roll with the ground speed; a hovercraft rides its skirt with a gentle bob.</summary>
    private void AnimateVehicle(float delta, float speed)
    {
        if (delta <= 0) return;
        if (_motive == VehicleMotive.Hover)
        {
            _hoverTime += delta;
            _hull!.Position = Vector3.Up * (HoverLift + .05f * Mathf.Sin(_hoverTime * 2.3f));
            _hull.Rotation = new(.012f * Mathf.Sin(_hoverTime * 1.7f), 0, .015f * Mathf.Sin(_hoverTime * 1.3f));
            return;
        }
        // Wheels of about half a model unit across turn once per 1.6 model units of travel.
        _wheelSpin = Mathf.Wrap(_wheelSpin - speed / Scale.X * delta / .25f, -Mathf.Tau, Mathf.Tau);
        foreach (var (node, rest) in _wheels) node.Transform = new Transform3D(new Basis(Vector3.Right, _wheelSpin) * rest.Basis, rest.Origin);
    }
}
