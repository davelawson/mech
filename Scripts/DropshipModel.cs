using System.Text.Json;
using Godot;

namespace Mech;

/// <summary>A prepared DropShip (see docs/assets/dropship-preparation.md) in metres, its bay doors posed by how far open they are and its
/// thrusters firing as hard as it flies. The battlefield flies it in at the start of a battle; the Model Viewer shows it standing.</summary>
public sealed partial class DropshipModel : Node3D
{
    /// <summary>Lift thrusters fire down to hold it up as it slows and hovers; drive thrusters fire back to fly it along.</summary>
    public enum ThrusterRole { Lift, Drive }
    private sealed record Thruster(ThrusterRole Role, float Radius, RocketExhaust Exhaust);
    /// <summary>A thruster's plume at full thrust is this many nozzle radii long.</summary>
    private const float LiftPlumeRadii = 12, DrivePlumeRadii = 14;
    private readonly List<Thruster> _thrusters = [];
    /// <summary>The DropShip every lance drops from.</summary>
    public const string Leopard = "Leopard";
    private sealed record Track(Node3D Node, Transform3D Rest, Vector3[] Positions, Quaternion[] Rotations);
    private readonly Node3D _scaled = new() { Name = "Model", Scale = Vector3.One * MechModel.MetresPerModelUnit };
    private readonly Dictionary<string, List<Track>> _doors = [];
    /// <summary>Whether it has any bay doors that open.</summary>
    public bool HasDoors => _doors.Count > 0;
    /// <summary>The landing gear, shown on the ground and retracted in flight.</summary>
    public Node3D? LandingGear { get; private set; }

    internal static JsonDocument? Read(string path) =>
        Godot.FileAccess.FileExists(path) ? JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path)) : null;

    private static readonly Dictionary<string, PackedScene> Scenes = [];
    /// <summary>Loads a DropShip's model ahead of its first use and keeps it loaded: a battle does so as it opens, so its DropShips
    /// appear without a pause when the drop phase ends.</summary>
    public static PackedScene Preload(string id)
    {
        if (Scenes.TryGetValue(id, out var cached)) return cached;
        return Scenes[id] = ResourceLoader.Load<PackedScene>($"res://Assets/Models/Dropships/{id}.glb")
            ?? throw new InvalidOperationException($"The prepared {id} dropship could not be loaded.");
    }

    public static DropshipModel Create(string id)
    {
        var scene = Preload(id);
        var model = new DropshipModel { Name = id };
        // Models are written in the mechs' authored units.
        model.AddChild(model._scaled); model._scaled.AddChild(scene.Instantiate<Node3D>());
        model.LandingGear = model._scaled.FindChild("LandingGear", true, false) as Node3D;
        using var manifest = Read($"res://Assets/Models/Dropships/{id}.json");
        if (manifest is not null && manifest.RootElement.GetProperty("animations").TryGetProperty("Bay doors", out var doors))
            foreach (var rig in doors.EnumerateObject())
                foreach (var pivot in rig.Value.GetProperty("pivots").EnumerateArray().Select(item => item.GetString()!))
                    foreach (var bone in rig.Value.GetProperty("bones").EnumerateObject())
                    {
                        if (model._scaled.FindChild($"{pivot}_{bone.Name}", true, false) is not Node3D node) continue;
                        var keys = bone.Value.EnumerateArray().Select(key => key.EnumerateArray().Select(value => value.GetSingle()).ToArray()).ToArray();
                        if (!model._doors.TryGetValue(pivot, out var tracks)) model._doors[pivot] = tracks = [];
                        tracks.Add(new(node, node.Transform, [.. keys.Select(k => new Vector3(k[0], k[1], k[2]))],
                            [.. keys.Select(k => new Quaternion(k[3], k[4], k[5], k[6]).Normalized())]));
                    }
        model.PlaceThrusters(id);
        return model;
    }

    /// <summary>Mounts an exhaust on each thruster Data/dropship-models.json lists for the DropShip, at its nozzle in metres in the
    /// model's space: lift thrusters fire down, drive thrusters back (+Z, as the model faces -Z).</summary>
    private void PlaceThrusters(string id)
    {
        using var data = Read("res://Data/dropship-models.json");
        if (data is null) return;
        var entry = data.RootElement.GetProperty("dropships").EnumerateArray().FirstOrDefault(item => item.GetProperty("id").GetString() == id);
        if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("thrusters", out var groups)) return;
        foreach (var group in groups.EnumerateArray())
        {
            var role = group.GetProperty("role").GetString() == "drive" ? ThrusterRole.Drive : ThrusterRole.Lift;
            var radius = group.GetProperty("radius").GetSingle();
            foreach (var at in group.GetProperty("at").EnumerateArray())
            {
                var exhaust = new RocketExhaust
                {
                    Name = $"{role}Thruster{_thrusters.Count + 1}", Position = new(at[0].GetSingle(), at[1].GetSingle(), at[2].GetSingle()),
                    Rotation = role == ThrusterRole.Drive ? new(-Mathf.Pi / 2, 0, 0) : Vector3.Zero
                };
                AddChild(exhaust); _thrusters.Add(new(role, radius, exhaust));
            }
        }
    }

    /// <summary>The exhausts of every thruster in <paramref name="role"/>.</summary>
    public IEnumerable<RocketExhaust> Thrusters(ThrusterRole role) => _thrusters.Where(item => item.Role == role).Select(item => item.Exhaust);

    /// <summary>Fires the drive and lift thrusters at 0 (out) to 1 (full). The clock drives the flicker, so it freezes on pause.</summary>
    public void SetThrust(float drive, float lift, double clock)
    {
        var time = (float)clock;
        for (var i = 0; i < _thrusters.Count; i++)
        {
            var (role, radius, exhaust) = _thrusters[i];
            var strength = Math.Clamp(role == ThrusterRole.Drive ? drive : lift, 0, 1);
            exhaust.Visible = strength > 0;
            if (strength <= 0) continue;
            var flicker = RocketExhaust.Flicker(time, i);
            exhaust.Pose(radius * (.85f + .15f * strength) * (1 + .4f * (flicker - 1)),
                radius * (role == ThrusterRole.Drive ? DrivePlumeRadii : LiftPlumeRadii) * strength * flicker, strength, time, i);
        }
    }

    /// <summary>Poses the doors whose pivot names start with <paramref name="prefix"/> (every door for an empty prefix), 0 shut to 1 open.</summary>
    public void SetDoors(float open, string prefix = "")
    {
        open = Math.Clamp(open, 0, 1);
        foreach (var (pivot, tracks) in _doors)
            if (pivot.StartsWith(prefix, StringComparison.Ordinal))
                foreach (var door in tracks) door.Node.Transform = open > 0 ? Pose(door, open) : door.Rest;
    }

    /// <summary>Where a mech stands in bomb bay <paramref name="bay"/> (1–4), on its shut doors, in this model's own space.</summary>
    public Vector3 BayFloor(int bay)
    {
        if (_scaled.FindChild($"BombBayDoor{bay}", true, false) is not Node3D pivot) return Vector3.Zero;
        var transform = Transform3D.Identity;
        for (Node node = pivot; node != this; node = node.GetParent()) if (node is Node3D spatial) transform = spatial.Transform * transform;
        return transform.Origin;
    }

    /// <summary>A door part at a fraction of its opening, between the recorded keys.</summary>
    private static Transform3D Pose(Track door, float open)
    {
        var at = open * (door.Positions.Length - 1);
        var i = Math.Min((int)at, door.Positions.Length - 2);
        var f = at - i;
        return new Transform3D(new Basis(door.Rotations[i].Slerp(door.Rotations[i + 1], f)), door.Positions[i].Lerp(door.Positions[i + 1], f));
    }
}
