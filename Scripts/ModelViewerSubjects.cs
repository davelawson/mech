using System.Text.Json;
using Godot;

namespace Mech;

public enum ModelCategory { Mechs, Vehicles, Dropships, Buildings, TerrainFeatures }

/// <summary>One catalogue line in the model viewer: its category, the group it is listed under, its name and how to build it.</summary>
public sealed record ModelViewerEntry(ModelCategory Category, string Group, string Name, string Detail, Func<ModelViewerSubject> Build);

/// <summary>A model shown in the model viewer, standing on its origin, with the looping animations it can play. The viewer
/// turns its parent, so a subject may move and pitch its own root.</summary>
public abstract class ModelViewerSubject
{
    public abstract Node3D Root { get; }
    /// <summary>The animations Space cycles through; the first is the model at rest. Empty when the model has none.</summary>
    public abstract IReadOnlyList<string> Animations { get; }
    /// <summary>The volume the camera frames, in metres about the turntable's centre, covering every animation.</summary>
    public virtual Aabb FrameBounds => Measure(Root);
    /// <summary>Starts an animation from its beginning, clearing what the last one left behind.</summary>
    public virtual void Begin(int animation) { }
    /// <summary>Advances the current animation; <paramref name="time"/> is the seconds since it began.</summary>
    public virtual void Animate(int animation, float time, float delta) { }
    /// <summary>The loops the model sounds at this moment of an animation, each with its pitch and its level in dB from the cue's own.</summary>
    public virtual IEnumerable<(Cue Cue, float Pitch, float VolumeDb)> Sounds(int animation, float time) => [];

    /// <summary>The bounds of every mesh under <paramref name="root"/>, in its parent's space.</summary>
    public static Aabb Measure(Node3D root)
    {
        Aabb? bounds = null;
        void Visit(Node3D node, Transform3D transform)
        {
            if (node is MeshInstance3D { Mesh: { } mesh })
            {
                var box = transform * mesh.GetAabb();
                bounds = bounds is { } previous ? previous.Merge(box) : box;
            }
            foreach (var child in node.GetChildren().OfType<Node3D>()) Visit(child, transform * child.Transform);
        }
        Visit(root, root.Transform);
        return bounds ?? new Aabb(new Vector3(-1, 0, -1), new Vector3(2, 2, 2));
    }

    /// <summary>"SplitBoulder" as "Split boulder".</summary>
    internal static string Words(string name) =>
        string.Concat(name.Select((letter, i) => i > 0 && char.IsUpper(letter) ? " " + char.ToLowerInvariant(letter) : letter.ToString()));

    /// <summary>Every model the game draws, grouped by category: mechs by weight class, vehicles by motive type, dropships by hull
    /// form, buildings by settlement tier, and trees and rock formations as terrain features.</summary>
    public static IReadOnlyList<ModelViewerEntry> Catalogue()
    {
        var entries = new List<ModelViewerEntry>();
        foreach (var spec in DraftCatalog.AllMechs.OrderBy(spec => spec.Tonnage).ThenBy(spec => spec.Chassis, StringComparer.Ordinal))
            entries.Add(new(ModelCategory.Mechs, spec.WeightClass.ToString(), spec.DisplayName,
                $"{spec.Tonnage} t {spec.WeightClass.ToString().ToLowerInvariant()} mech · {spec.Role}", () => new MechSubject(spec)));
        foreach (var vehicle in VehicleSubject.List())
            entries.Add(new(ModelCategory.Vehicles, VehicleSubject.KindName(vehicle.Kind), vehicle.Name, vehicle.Detail, () => new VehicleSubject(vehicle)));
        foreach (var dropship in DropshipSubject.List())
            entries.Add(new(ModelCategory.Dropships, dropship.Hull, dropship.Name, dropship.Detail, () => new DropshipSubject(dropship)));
        foreach (var tier in Enum.GetValues<BuildingTier>())
            foreach (var design in BuildingDesigns.All.Where(design => design.Tier == tier).OrderBy(design => design.Name, StringComparer.Ordinal))
                entries.Add(new(ModelCategory.Buildings, tier.ToString(), design.Name,
                    $"{tier} building · {design.Height:0} m tall · {string.Join(", ", design.Biomes)}", () => new BuildingSubject(design)));
        foreach (var tree in Enum.GetValues<BattlefieldTerrainView.TreeModel>())
            entries.Add(new(ModelCategory.TerrainFeatures, "Trees", Words(tree.ToString()), $"Tree · {TreeSubject.Biomes(tree)}", () => new TreeSubject(tree)));
        foreach (var shape in Enum.GetValues<RockShape>())
            entries.Add(new(ModelCategory.TerrainFeatures, "Rock formations", Words(shape.ToString()), "Rock formation", () => new RockSubject(shape)));
        return entries;
    }

    public static string CategoryName(ModelCategory category) => category switch
    {
        ModelCategory.Dropships => "DropShips",
        ModelCategory.TerrainFeatures => "Terrain Features",
        _ => category.ToString(),
    };
}

/// <summary>A stock mech on its prepared model, with the gaits, jump, torso twist and knockdown it shows in battle.</summary>
internal sealed class MechSubject : ModelViewerSubject
{
    private const float JumpSeconds = 2.4f, JumpHoldSeconds = .7f, TwistSeconds = 4;
    private readonly MechSpec _spec;
    private readonly MechModel _model;
    private readonly string[] _animations;
    private readonly float _walk, _run;
    public override Node3D Root => _model;
    public override IReadOnlyList<string> Animations => _animations;
    /// <summary>The jump's highest point, in metres: a little under the mech's height.</summary>
    private float JumpHeight => _model.Height * .8f;

    public MechSubject(MechSpec spec)
    {
        _spec = spec;
        _model = MechModel.Create(spec, CombatSide.Friendly);
        _walk = CombatRules.MovementSpeed(spec, MovementMode.Walk);
        _run = CombatRules.MovementSpeed(spec, MovementMode.Run);
        _animations = [.. new[] { "Standing", "Walking", "Running", "Torso twist" }
            .Concat(spec.Jump > 0 ? ["Jump"] : []).Append("Knockdown and stand up")];
    }

    public override Aabb FrameBounds
    {
        get
        {
            var rest = new Aabb(_model.RestBounds.Position * _model.Scale, _model.RestBounds.Size * _model.Scale);
            return _spec.Jump > 0 ? rest.Merge(new Aabb(rest.Position + Vector3.Up * JumpHeight, rest.Size)) : rest;
        }
    }

    public override void Begin(int animation)
    {
        _model.Position = Vector3.Zero; _model.Rotation = Vector3.Zero;
        _model.SetTorsoTwist(0); _model.SetJetting(0, 0);
        // Settle the gait at rest so a new animation never starts mid-stride.
        _model.AnimateLocomotion(10, 0, _walk, _run);
    }

    public override void Animate(int animation, float time, float delta)
    {
        switch (_animations[animation])
        {
            case "Walking": _model.AnimateLocomotion(delta, _walk, _walk, _run); break;
            case "Running": _model.AnimateLocomotion(delta, _run, _walk, _run); break;
            case "Torso twist":
                _model.AnimateLocomotion(delta, 0, _walk, _run);
                _model.SetTorsoTwist(Mathf.Sin(time * Mathf.Tau / TwistSeconds) * CombatRules.MaxTorsoTwist);
                break;
            case "Jump": AnimateJump(time % (JumpSeconds + MechModel.LandingSeconds + JumpHoldSeconds), delta); break;
            case "Knockdown and stand up": AnimateKnockdown(time % MechPreview.StandUpCycleSeconds); break;
            default: _model.AnimateLocomotion(delta, 0, _walk, _run); break;
        }
    }

    private void AnimateJump(float time, float delta)
    {
        if (time < JumpSeconds)
        {
            var phase = time / JumpSeconds;
            _model.AnimateJump(phase);
            _model.Position = Vector3.Up * JumpHeight * 4 * phase * (1 - phase);
            _model.SetJetting(MechModel.JetStrength(phase), time);
            return;
        }
        _model.Position = Vector3.Zero; _model.SetJetting(0, time);
        _model.AnimateLocomotion(delta, 0, _walk, _run);
        _model.AnimateLanding(time - JumpSeconds);
    }

    /// <summary>The hangar's knockdown loop: topple forward, lie face down, get up through the rig, stand a moment.</summary>
    private void AnimateKnockdown(float time)
    {
        var rise = time - CombatViewport.FallSeconds - MechPreview.StandUpLieSeconds;
        var fall = Math.Clamp(time / CombatViewport.FallSeconds, 0, 1);
        var posture = rise <= 0 ? _model.PoseProne(fall * fall) : _model.AnimateStandUp(Math.Clamp(rise / CombatViewport.RiseSeconds, 0, 1));
        _model.Rotation = new(posture.Pitch, 0, 0);
        _model.Position = posture.Offset * _model.Scale.X;
    }
}

/// <summary>A prepared combat vehicle (docs/assets/vehicle-preparation.md). Turrets traverse and guns elevate within their recorded
/// limits; wheels roll, hovercraft ride their skirts and VTOLs lift off with their rotors turning.</summary>
internal sealed class VehicleSubject : ModelViewerSubject
{
    internal sealed record Listing(string Id, string Name, string Kind, string Detail);
    private sealed record Pivot(Node3D Node, Transform3D Rest, float? MinYaw, float? MaxYaw, float MinPitch, float MaxPitch, bool FullTurret);
    private const float FlightHeight = 4, HoverLift = .25f;
    /// <summary>A flight spins up, lifts off, hovers and sets down again over this many seconds.</summary>
    private const float FlightCycle = 9;
    private readonly Node3D _root;
    private readonly string _kind;
    private readonly string[] _animations;
    private readonly List<Pivot> _pivots = [];
    private readonly List<(Node3D Node, Transform3D Home)> _wheels = [], _rotors = [];
    public override Node3D Root => _root;
    public override IReadOnlyList<string> Animations => _animations;

    public static string KindName(string kind) => kind switch { "vtol" => "VTOL", "hover" => "Hovercraft", _ => kind[..1].ToUpperInvariant() + kind[1..] };

    /// <summary>Every vehicle in Data/vehicle-models.json, with the motive type and size its manifest records.</summary>
    internal static IReadOnlyList<Listing> List()
    {
        if (Read("res://Data/vehicle-models.json") is not { } data) return [];
        using (data)
        {
            var listings = new List<Listing>();
            foreach (var vehicle in data.RootElement.GetProperty("vehicles").EnumerateArray())
            {
                var id = vehicle.GetProperty("id").GetString()!;
                using var manifest = Read($"res://Assets/Models/Vehicles/{id}.json");
                if (manifest is null) continue;
                var kind = manifest.RootElement.GetProperty("kind").GetString()!;
                var size = manifest.RootElement.GetProperty("size_metres");
                listings.Add(new(id, vehicle.GetProperty("name").GetString()!, kind,
                    $"{KindName(kind)} · {size.GetProperty("length").GetSingle():0.0} × {size.GetProperty("width").GetSingle():0.0} × {size.GetProperty("height").GetSingle():0.0} m"));
            }
            return [.. listings.OrderBy(item => Array.IndexOf(Kinds, item.Kind)).ThenBy(item => item.Name, StringComparer.Ordinal)];
        }
    }
    private static readonly string[] Kinds = ["tracked", "wheeled", "hover", "vtol"];

    private static JsonDocument? Read(string path) =>
        Godot.FileAccess.FileExists(path) ? JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path)) : null;

    public VehicleSubject(Listing vehicle)
    {
        _kind = vehicle.Kind;
        var scene = ResourceLoader.Load<PackedScene>($"res://Assets/Models/Vehicles/{vehicle.Id}.glb")
            ?? throw new InvalidOperationException($"The prepared {vehicle.Id} vehicle could not be loaded.");
        // Models are written in the mechs' authored units.
        _root = new Node3D { Name = vehicle.Id, Scale = Vector3.One * MechModel.MetresPerModelUnit };
        _root.AddChild(scene.Instantiate<Node3D>());
        using var manifest = Read($"res://Assets/Models/Vehicles/{vehicle.Id}.json");
        if (manifest is not null)
            foreach (var pivot in manifest.RootElement.GetProperty("pivots").EnumerateObject())
            {
                if (_root.FindChild(pivot.Name, true, false) is not Node3D node) continue;
                static (float Min, float Max)? Limits(JsonElement limits) => limits.ValueKind == JsonValueKind.Array
                    ? (Mathf.DegToRad(limits[0].GetSingle()), Mathf.DegToRad(limits[1].GetSingle())) : null;
                var yaw = Limits(pivot.Value.GetProperty("yaw"));
                var pitch = Limits(pivot.Value.GetProperty("pitch")) ?? (0, 0);
                // A tank's turret actor records no limits of its own: it turns all the way round. A fixed gun mount named Turret
                // (the Hetzer's) does not.
                var turret = pivot.Name == "Turret" && pivot.Value.GetProperty("blueprint").GetString()!.Contains("Turret", StringComparison.Ordinal);
                _pivots.Add(new(node, node.Transform, yaw?.Min, yaw?.Max, pitch.Min, pitch.Max, turret || yaw is null));
            }
        foreach (var node in _root.FindChildren("Hull_*", "Node3D", true, false).OfType<Node3D>())
        {
            var name = node.Name.ToString();
            if (name.StartsWith("Hull_Wheel", StringComparison.Ordinal) || name.StartsWith("Hull_Front_Wheel", StringComparison.Ordinal))
                _wheels.Add((node, node.Transform));
            else if (name.StartsWith("Hull_Rotor", StringComparison.Ordinal) || name == "Hull_Propeller") _rotors.Add((node, node.Transform));
        }
        var animations = new List<string> { _kind == "vtol" ? "Landed" : "Still" };
        if (_pivots.Any(Moves)) animations.Add("Turret traverse");
        if (_kind == "wheeled") animations.Add("Driving");
        if (_kind == "hover") animations.Add("Hovering");
        if (_kind == "vtol") animations.Add("Flying");
        _animations = [.. animations];
    }

    private static bool Moves(Pivot pivot) => pivot.FullTurret || pivot.MaxYaw > pivot.MinYaw || pivot.MaxPitch > pivot.MinPitch;

    public override Aabb FrameBounds
    {
        get
        {
            var rest = Measure(_root);
            return _kind == "vtol" ? rest.Merge(new Aabb(rest.Position + Vector3.Up * FlightHeight, rest.Size)) : rest;
        }
    }

    public override void Begin(int animation)
    {
        _root.Position = Vector3.Zero; _root.Rotation = Vector3.Zero;
        foreach (var pivot in _pivots) pivot.Node.Transform = pivot.Rest;
        foreach (var (node, rest) in _wheels.Concat(_rotors)) node.Transform = rest;
    }

    public override void Animate(int animation, float time, float delta)
    {
        switch (_animations[animation])
        {
            case "Turret traverse": Traverse(time); break;
            case "Driving":
                Spin(_wheels, Vector3.Right, -time * 6);
                _root.Position = Vector3.Up * .03f * Mathf.Sin(time * 11);
                break;
            case "Hovering":
                _root.Position = Vector3.Up * (HoverLift + .06f * Mathf.Sin(time * 2.3f));
                _root.Rotation = new(.015f * Mathf.Sin(time * 1.7f), 0, .02f * Mathf.Sin(time * 1.3f));
                break;
            case "Flying":
                // Spin up on the ground, lift off, hold a hover and set down again.
                var t = time % FlightCycle;
                var lift = Mathf.SmoothStep(1.5f, 3.5f, t) * (1 - Mathf.SmoothStep(6.5f, 8.5f, t));
                _root.Position = Vector3.Up * (FlightHeight * lift + .12f * lift * Mathf.Sin(time * 1.9f));
                _root.Rotation = new(.03f * lift * Mathf.Sin(time * 1.1f), 0, .025f * lift * Mathf.Sin(time * .8f));
                var speed = 30 * RotorSpeed(time);
                foreach (var (node, rest) in _rotors)
                {
                    var spin = node.GetMeta("spin", 0f).AsSingle() + speed * delta;
                    node.SetMeta("spin", spin);
                    // The main rotors turn about the vertical; a pusher propeller about the fore-and-aft axis.
                    node.Transform = new Transform3D(new Basis(node.Name == "Hull_Propeller" ? Vector3.Back : Vector3.Up, spin) * rest.Basis, rest.Origin);
                }
                break;
        }
    }

    /// <summary>The rotors' share of full speed through a flight: spinning up over its first 1.5 s and down over its last.</summary>
    private static float RotorSpeed(float time)
    {
        var t = time % FlightCycle;
        return Math.Clamp(Math.Min(t, FlightCycle - t) / 1.5f, 0, 1);
    }

    /// <summary>Engines idle at rest and while turrets traverse, and work harder driving or hovering; a VTOL is silent on the ground and its
    /// rotors beat faster and louder as they spin up.</summary>
    public override IEnumerable<(Cue Cue, float Pitch, float VolumeDb)> Sounds(int animation, float time)
    {
        var name = _animations[animation];
        switch (_kind)
        {
            case "vtol":
                var spin = name == "Flying" ? RotorSpeed(time) : 0;
                if (spin > 0) yield return (Cue.Rotor, .45f + .55f * spin, Mathf.LinearToDb(spin));
                break;
            case "wheeled":
                var driving = name == "Driving";
                yield return (Cue.EngineWheeled, driving ? 1.15f : .85f, driving ? 0 : -3);
                if (driving) yield return (Cue.Wheels, 1, 0);
                break;
            case "hover":
                var hovering = name == "Hovering";
                yield return (Cue.EngineHover, hovering ? 1.05f : .75f, hovering ? 0 : -5);
                break;
            default: yield return (Cue.EngineTracked, .85f, -2); break;
        }
    }

    /// <summary>Turrets sweep round and back; limited mounts swing between their limits; guns elevate and depress in their own time.</summary>
    private void Traverse(float time)
    {
        foreach (var pivot in _pivots)
        {
            var yaw = pivot.FullTurret ? Mathf.Sin(time * .45f) * Mathf.DegToRad(150)
                : pivot.MaxYaw > pivot.MinYaw ? Swing(pivot.MinYaw!.Value, pivot.MaxYaw!.Value, time * .7f) : 0;
            var pitch = pivot.MaxPitch > pivot.MinPitch ? Swing(pivot.MinPitch, pivot.MaxPitch, time * .55f + 1) : 0;
            pivot.Node.Transform = new Transform3D(new Basis(Vector3.Up, yaw) * pivot.Rest.Basis * new Basis(Vector3.Right, pitch), pivot.Rest.Origin);
        }
    }

    /// <summary>Between two limits, starting from whichever is nearer rest (zero) when zero is outside them.</summary>
    private static float Swing(float min, float max, float time)
    {
        var rest = Math.Clamp(0, min, max);
        var swing = Mathf.Sin(time);
        return swing >= 0 ? Mathf.Lerp(rest, max, swing) : Mathf.Lerp(rest, min, -swing);
    }

    private static void Spin(List<(Node3D Node, Transform3D Home)> parts, Vector3 axis, float angle)
    {
        foreach (var (node, rest) in parts) node.Transform = new Transform3D(new Basis(axis, angle) * rest.Basis, rest.Origin);
    }
}

/// <summary>A prepared dropship (docs/assets/dropship-preparation.md), landed on its gear, whose bay doors open and close along the
/// tracks MW5's door animations record.</summary>
internal sealed class DropshipSubject : ModelViewerSubject
{
    internal sealed record Listing(string Id, string Name, string Hull, string Detail);
    /// <summary>The bay doors stay shut, open over <see cref="DoorSeconds"/>, stay open, then close over the same time.</summary>
    private const float ShutSeconds = 1.5f, DoorSeconds = 5, OpenSeconds = 3;
    private const float DoorCycle = ShutSeconds + DoorSeconds + OpenSeconds + DoorSeconds;
    private readonly DropshipModel _model;
    private readonly string[] _animations;
    public override Node3D Root => _model;
    public override IReadOnlyList<string> Animations => _animations;

    /// <summary>Every dropship in Data/dropship-models.json, with the hull form it lists and the size its manifest records.</summary>
    internal static IReadOnlyList<Listing> List()
    {
        if (DropshipModel.Read("res://Data/dropship-models.json") is not { } data) return [];
        using (data)
        {
            var listings = new List<Listing>();
            foreach (var dropship in data.RootElement.GetProperty("dropships").EnumerateArray())
            {
                var id = dropship.GetProperty("id").GetString()!;
                using var manifest = DropshipModel.Read($"res://Assets/Models/Dropships/{id}.json");
                if (manifest is null) continue;
                var hull = dropship.GetProperty("hull").GetString()!;
                var size = manifest.RootElement.GetProperty("size_metres");
                listings.Add(new(id, dropship.GetProperty("name").GetString()!, hull,
                    $"{hull} DropShip · {size.GetProperty("length").GetSingle():0.0} × {size.GetProperty("width").GetSingle():0.0} × {size.GetProperty("height").GetSingle():0.0} m"));
            }
            return [.. listings.OrderBy(item => item.Hull, StringComparer.Ordinal).ThenBy(item => item.Name, StringComparer.Ordinal)];
        }
    }

    public DropshipSubject(Listing dropship)
    {
        _model = DropshipModel.Create(dropship.Id);
        _animations = _model.HasDoors ? ["Landed", "Bay doors"] : ["Landed"];
    }

    public override void Begin(int animation) => _model.SetDoors(0);

    public override void Animate(int animation, float time, float delta)
    {
        if (_animations[animation] != "Bay doors") return;
        var t = time % DoorCycle;
        _model.SetDoors(Math.Clamp((t - ShutSeconds) / DoorSeconds, 0, 1) - Math.Clamp((t - ShutSeconds - DoorSeconds - OpenSeconds) / DoorSeconds, 0, 1));
    }
}

/// <summary>A premade building drawn as the battlefield draws it, in the first biome it appears in, on a shallow foundation.</summary>
internal sealed class BuildingSubject(BuildingDesign design) : ModelViewerSubject
{
    private readonly MeshInstance3D _mesh = new()
    {
        Name = design.Name, Mesh = BattlefieldTerrainView.BuildingMesh(design, design.Biomes.Count > 0 ? design.Biomes[0] : null, 0, 0)
    };
    public override Node3D Root => _mesh;
    public override IReadOnlyList<string> Animations => [];
    /// <summary>The foundation reaches a metre below the floor; frame what stands above it.</summary>
    public override Aabb FrameBounds
    {
        get
        {
            var bounds = Measure(_mesh);
            return new Aabb(bounds.Position with { Y = 0 }, bounds.Size with { Y = bounds.End.Y });
        }
    }
}

/// <summary>One tree shape in the colours of a biome whose forests grow it, which can be knocked down as a mech fells it.</summary>
internal sealed class TreeSubject : ModelViewerSubject
{
    private const float StandSeconds = 1.2f, LieSeconds = 1.8f;
    private readonly MeshInstance3D _mesh;
    public override Node3D Root => _mesh;
    public override IReadOnlyList<string> Animations => ["Standing", "Knocked down"];

    /// <summary>The biomes whose forests mix this tree shape, or the default palette's name when none do.</summary>
    internal static string Biomes(BattlefieldTerrainView.TreeModel tree)
    {
        var biomes = Enum.GetValues<Biome>().Where(biome => BattlefieldTerrainView.TreeMix(biome).Any(entry => entry.Model == tree)).ToArray();
        return biomes.Length > 0 ? string.Join(", ", biomes) : "Temperate";
    }

    public TreeSubject(BattlefieldTerrainView.TreeModel tree)
    {
        var biome = Enum.GetValues<Biome>().Cast<Biome?>().FirstOrDefault(biome => BattlefieldTerrainView.TreeMix(biome).Any(entry => entry.Model == tree));
        _mesh = new MeshInstance3D { Name = tree.ToString(), Mesh = BattlefieldTerrainView.TreeMesh(tree, BattlefieldTerrainView.For(biome), []) };
    }

    public override Aabb FrameBounds
    {
        get
        {
            // A felled tree lies along the ground: frame its length lying in any direction.
            var bounds = Measure(_mesh);
            var reach = Math.Max(bounds.End.Y, Math.Max(bounds.Size.X, bounds.Size.Z) / 2);
            return bounds.Merge(new Aabb(new Vector3(-reach, 0, -reach), new Vector3(reach * 2, 1, reach * 2)));
        }
    }

    public override void Begin(int animation) => _mesh.Rotation = Vector3.Zero;

    /// <summary>The battlefield's fall: tips over about its base like a falling pole, quickening as it goes, lies a while and stands again.</summary>
    public override void Animate(int animation, float time, float delta)
    {
        if (animation == 0) return;
        var t = time % (StandSeconds + CombatViewport.TreeFallSeconds + LieSeconds);
        var progress = Math.Clamp((t - StandSeconds) / CombatViewport.TreeFallSeconds, 0, 1);
        _mesh.Rotation = new(0, 0, -CombatViewport.FallenTilt * progress * progress);
    }
}

/// <summary>A rock formation of one shape, at the middle of its size range, as a battlefield draws it on level ground.</summary>
internal sealed class RockSubject(RockShape shape) : ModelViewerSubject
{
    private readonly MeshInstance3D _mesh = BattlefieldTerrainView.RockModel(shape, null, 3025 + (int)shape);
    public override Node3D Root => _mesh;
    public override IReadOnlyList<string> Animations => [];
    /// <summary>The formation is buried a little: frame what stands above ground.</summary>
    public override Aabb FrameBounds
    {
        get
        {
            var bounds = Measure(_mesh);
            return new Aabb(bounds.Position with { Y = 0 }, bounds.Size with { Y = bounds.End.Y });
        }
    }
}
