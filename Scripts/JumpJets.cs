using Godot;

namespace Mech;

public partial class MechModel
{
    // One exhaust per location holding jets, placed from the rest pose in the space of the node that carries it through the jump poses.
    private sealed record JetMount(MechLocation Location, int Jets, Node3D Parent, Vector3 At, float Tilt);
    private sealed record Nozzle(JetMount Mount, RocketExhaust Exhaust);
    private readonly List<JetMount> _jetMounts = [];
    private readonly List<Nozzle> _nozzles = [];
    private readonly HashSet<Node3D> _nozzleRoots = [];
    private static readonly float TorsoJetTilt = Mathf.DegToRad(-20);

    /// <summary>Finds where each location's jets fire from: torso jets from low on the back, leg jets from the soles.</summary>
    private void PlaceJumpJets(MechSpec spec)
    {
        foreach (var group in spec.Components.Where(item => item.Kind == ComponentKind.JumpJet).GroupBy(item => item.Location))
        {
            var jets = group.Sum(item => item.Slots);
            var leg = group.Key is MechLocation.LeftLeg or MechLocation.RightLeg;
            if (leg && _rig is not null && _legs.FirstOrDefault(item => item.Side == (group.Key == MechLocation.LeftLeg ? -1 : 1)) is { } rigged)
            {
                _jetMounts.Add(new(group.Key, jets, rigged.Ankle, new(0, -_rig.Ankle.Y, 0), 0));
                continue;
            }
            var root = _locations[group.Key];
            if (LocalBounds(root) is not { } box) continue;
            var center = box.GetCenter();
            // Local forward is -Z, so the back of a torso is its largest Z.
            _jetMounts.Add(leg ? new(group.Key, jets, root, new(center.X, box.Position.Y, center.Z), 0)
                : new(group.Key, jets, root, new(center.X, box.Position.Y + box.Size.Y * .3f, box.End.Z - box.Size.Z * .05f), TorsoJetTilt));
        }
    }
    private static Aabb? LocalBounds(Node3D root)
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
        foreach (var child in root.GetChildren().OfType<Node3D>()) Visit(child, child.Transform);
        return bounds;
    }
    private bool IsJetEffect(Node node) => _nozzleRoots.Any(root => root == node || root.IsAncestorOf(node));

    /// <summary>Rocket exhaust from every location holding jump jets: strength 0 hides it. Width follows the location's working jets
    /// (all installed jets unless given), so lost and destroyed jets go dark. The clock drives the flicker, so it freezes on pause.</summary>
    public void SetJetting(float strength, double clock, Func<MechLocation, int>? activeJets = null)
    {
        if (strength <= 0 && _nozzles.Count == 0) return;
        if (_nozzles.Count == 0) foreach (var mount in _jetMounts) _nozzles.Add(BuildNozzle(mount));
        var time = (float)clock;
        for (var i = 0; i < _nozzles.Count; i++)
        {
            var nozzle = _nozzles[i];
            var working = Math.Clamp(activeJets?.Invoke(nozzle.Mount.Location) ?? nozzle.Mount.Jets, 0, nozzle.Mount.Jets);
            nozzle.Exhaust.Visible = strength > 0 && working > 0;
            if (!nozzle.Exhaust.Visible) continue;
            var flicker = RocketExhaust.Flicker(time, i);
            var radius = .045f * Mathf.Sqrt(working) * (.85f + .15f * strength) * (1 + .4f * (flicker - 1));
            var length = (.8f + .2f * Mathf.Sqrt(nozzle.Mount.Jets)) * strength * flicker;
            nozzle.Exhaust.Pose(radius, length, strength, time, i);
        }
    }
    private Nozzle BuildNozzle(JetMount mount)
    {
        var exhaust = new RocketExhaust { Name = $"JumpJet_{mount.Location}", Position = mount.At, Rotation = new(mount.Tilt, 0, 0) };
        mount.Parent.AddChild(exhaust); _nozzleRoots.Add(exhaust);
        return new(mount, exhaust);
    }
    /// <summary>Exhaust strength over the flight: full at takeoff, idling through the apex, braking before touchdown.</summary>
    public static float JetStrength(float phase) => phase >= 1 ? 0 : phase < .5f ? 1 - 1.3f * phase : .35f + .9f * (phase - .5f);
}
