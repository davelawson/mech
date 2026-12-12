using Godot;

namespace Mech;

/// <summary>A rocket plume firing down its local -Y from its origin: white-hot at the nozzle, flaring, then narrowing through yellow and
/// orange to nothing, with a blue-white core, shock diamonds and a glow at the nozzle. Mech jump jets and DropShip thrusters use it.
/// Hidden until its owner shows it.</summary>
public sealed partial class RocketExhaust : Node3D
{
    private static readonly float[] DiamondAt = [.12f, .23f, .34f];
    private readonly Node3D _exhaust = new() { Name = "Exhaust" };
    private readonly MeshInstance3D _glow;
    private readonly MeshInstance3D[] _diamonds;
    private readonly List<(StandardMaterial3D Material, float Alpha)> _materials = [];

    public RocketExhaust()
    {
        Visible = false;
        // Everything in the exhaust is authored one unit long down -Y with unit nozzle radius, then scaled to the thrust.
        AddChild(_exhaust);
        Part("Plume", PlumeMesh, _exhaust);
        Part("Core", CoreMesh, _exhaust);
        _diamonds = [.. DiamondAt.Select((_, d) =>
        {
            var diamond = Part($"ShockDiamond{d + 1}", DiamondMesh, _exhaust, new Color(1, .93f, .78f, .7f - .2f * d));
            diamond.Scale = new Vector3(.55f, .045f, .55f) * (1 - .2f * d);
            return diamond;
        })];
        _glow = Part("NozzleGlow", DiamondMesh, this, new Color(1, .95f, .85f));
    }

    private MeshInstance3D Part(string name, Mesh mesh, Node3D parent, Color? color = null)
    {
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            VertexColorUseAsAlbedo = color is null, AlbedoColor = color ?? Colors.White
        };
        _materials.Add((material, material.AlbedoColor.A));
        var part = new MeshInstance3D { Name = name, Mesh = mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(part); return part;
    }

    /// <summary>The flame's flicker about 1 at <paramref name="time"/>: each exhaust gets its own by <paramref name="seed"/>. The battle
    /// clock drives it, so it freezes on pause.</summary>
    public static float Flicker(float time, int seed) => 1 + .12f * Mathf.Sin(time * 47 + seed * 1.7f) + .08f * Mathf.Sin(time * 89 + seed * 2.9f);

    /// <summary>Sizes the plume to <paramref name="radius"/> at the nozzle and <paramref name="length"/>, in its parent's units, and
    /// brightens it with <paramref name="strength"/> (0 to 1).</summary>
    public void Pose(float radius, float length, float strength, float time, int seed)
    {
        var flicker = Flicker(time, seed);
        _exhaust.Scale = new(radius, Math.Max(.001f, length), radius);
        _glow.Scale = Vector3.One * radius * (.8f + .2f * (flicker - 1));
        for (var d = 0; d < _diamonds.Length; d++)
            _diamonds[d].Position = new(0, -(DiamondAt[d] + .015f * Mathf.Sin(time * 61 + d * 2.3f + seed)), 0);
        var brightness = Math.Clamp(.55f + .45f * strength * flicker, 0, 1);
        foreach (var (material, alpha) in _materials) material.AlbedoColor = material.AlbedoColor with { A = alpha * brightness };
    }

    private static readonly SphereMesh DiamondMesh = new() { Radius = 1, Height = 2, RadialSegments = 10, Rings = 5 };
    // Declared before the meshes built from them: static fields initialize in order.
    private static readonly Color PlumeWhite = new(1, .96f, .85f), PlumeYellow = new(1, .78f, .3f), PlumeOrange = new(1, .42f, .08f), PlumeRed = new(.6f, .1f, .03f);
    // The plume leaves the nozzle white-hot, flares, then narrows through yellow and orange to a dull red nothing.
    private static readonly ArrayMesh PlumeMesh = Lathe([0, .05f, .12f, .2f, .3f, .45f, .6f, .75f, .9f, 1],
        t => t < .2f ? Mathf.Lerp(1, 1.4f, Mathf.SmoothStep(0, 1, t / .2f)) : Mathf.Lerp(1.4f, .15f, Mathf.Pow((t - .2f) / .8f, .8f)),
        PlumeColor);
    private static Color PlumeColor(float t) => (t < .12f ? PlumeWhite.Lerp(PlumeYellow, t / .12f)
        : t < .4f ? PlumeYellow.Lerp(PlumeOrange, (t - .12f) / .28f) : PlumeOrange.Lerp(PlumeRed, (t - .4f) / .6f)) with { A = .75f * Mathf.Pow(1 - t, 1.4f) };
    // A short blue-white cone of unburnt jet inside the plume.
    private static readonly ArrayMesh CoreMesh = Lathe([0, .1f, .22f, .35f],
        t => .4f * (1 - t / .35f) + .03f, t => new Color(.8f, .88f, 1, .85f * (1 - t / .4f)));
    private static ArrayMesh Lathe(float[] rings, Func<float, float> radius, Func<float, Color> color)
    {
        const int sides = 14;
        var vertices = new List<Vector3>(); var colors = new List<Color>(); var indices = new List<int>();
        for (var r = 0; r < rings.Length; r++)
            for (var s = 0; s < sides; s++)
            {
                var angle = Mathf.Tau * s / sides;
                vertices.Add(new(radius(rings[r]) * Mathf.Cos(angle), -rings[r], radius(rings[r]) * Mathf.Sin(angle)));
                colors.Add(color(rings[r]));
            }
        for (var r = 0; r < rings.Length - 1; r++)
            for (var s = 0; s < sides; s++)
            {
                int a = r * sides + s, b = r * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                indices.AddRange([a, c, b, b, c, d]);
            }
        var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
