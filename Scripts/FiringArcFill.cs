using System.Threading.Tasks;
using Godot;

namespace Mech;

/// <summary>
/// The firing arc overlay's fill (see docs/combat-design.md): each wedge is hatched in the pattern and colour of every weapon class it
/// holds, but only on ground the mech can see. Each selected mech's sight to the ground around it is worked out off the main thread as a polar field and
/// handed to a shader, which shades one copy of the battlefield's surface per mech; the wedges themselves follow the live facing there.
/// </summary>
public partial class CombatViewport
{
    /// <summary>The most wedges one mech's fill shades, longest first; any beyond keep only their outlines.</summary>
    internal const int MaxFillWedges = 16;
    /// <summary>How opaque a class's hatch lines are.</summary>
    internal const float HatchAlpha = .5f;
    /// <summary>The hatch lines' spacing and width in interface pixels; they keep their size on screen at any zoom.</summary>
    internal const float HatchSpacing = 11, HatchWidth = 1.5f;
    /// <summary>Each weapon class's hatch, in <see cref="HardpointClass"/> order: the angle its lines run at on screen, in degrees
    /// anticlockwise from horizontal. Each class runs its own way, so overlapping classes stay apart.</summary>
    internal static readonly float[] HatchAngles = [45, 135, 0, 90];
    /// <summary>Rays in a full turn, and the spacing of their samples in metres, of each mech's sight field.</summary>
    internal const int SightRays = 360;
    internal const float SightStep = 10;
    /// <summary>A mech that moves or rises this many metres has its sight field worked out again.</summary>
    private const float SightRefreshDistance = 5;

    private static readonly int HatchClasses = Enum.GetValues<HardpointClass>().Length;
    private static readonly string ArcFillShader = $$"""
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
        uniform sampler2D sight : filter_linear, repeat_enable;
        uniform vec2 eye;
        uniform float reach = 1.0;
        uniform vec2 center;
        uniform float limit;
        uniform int count;
        uniform float heading[{{MaxFillWedges}}];
        uniform float arc_from[{{MaxFillWedges}}];
        uniform float arc_to[{{MaxFillWedges}}];
        uniform float range[{{MaxFillWedges}}];
        uniform int classes[{{MaxFillWedges}}];
        uniform vec4 class_tint[{{HatchClasses}}];
        uniform vec2 hatch_normal[{{HatchClasses}}];
        uniform float spacing = 11.0;
        uniform float line_width = 1.5;
        varying vec2 ground;
        void vertex()
        {
            ground = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
            // Ground well beyond the longest wedge is folded away, so only the mech's surroundings reach the fragment stage.
            if (distance(ground, center) > limit + 45.0) VERTEX = vec3(0.0);
        }
        void fragment()
        {
            vec2 offset = ground - center;
            float dist = length(offset);
            if (dist > limit) discard;
            vec2 sighted = ground - eye;
            float seen = smoothstep(0.3, 0.7, texture(sight, vec2(atan(sighted.y, sighted.x) / TAU, length(sighted) / reach)).r);
            if (seen <= 0.0) discard;
            float angle = atan(offset.y, offset.x);
            // Each class is hatched once wherever any of its wedges reaches, however many overlap there.
            int held = 0;
            for (int i = 0; i < count; i++)
            {
                float turn = mod(angle - heading[i] + PI, TAU) - PI;
                if (dist <= range[i] && turn >= arc_from[i] && turn <= arc_to[i]) held |= classes[i];
            }
            if (held == 0) discard;
            vec3 color = vec3(0.0); float alpha = 0.0;
            for (int c = 0; c < {{HatchClasses}}; c++)
            {
                if ((held & (1 << c)) == 0) continue;
                // Distance in pixels from this fragment to the nearest of the class's lines, which are fixed to the screen.
                float across = dot(FRAGCOORD.xy, hatch_normal[c]) / spacing;
                float gap = abs(fract(across + 0.5) - 0.5) * spacing;
                float a = class_tint[c].a * seen * (1.0 - smoothstep(line_width * 0.5 - 0.5, line_width * 0.5 + 0.5, gap));
                color = class_tint[c].rgb * a + color * (1.0 - a); alpha = a + alpha * (1.0 - a);
            }
            if (alpha <= 0.0) discard;
            ALBEDO = color / alpha; ALPHA = alpha;
        }
        """;
    private static Shader? _arcFillShader;
    /// <summary>The battlefield's surface on the simulation's grid, shared by every fill; built when the overlay is first shown.</summary>
    private ArrayMesh? _arcFillMesh;
    private readonly Dictionary<string, ArcFill> _arcFills = [];

    /// <summary>Where a sight field was taken from, and how far out it reaches in samples.</summary>
    private readonly record struct SightRequest(Vector2 Eye, float Altitude, int Samples);
    private sealed class ArcFill(MeshInstance3D mesh, ShaderMaterial material)
    {
        public MeshInstance3D Mesh { get; } = mesh;
        public ShaderMaterial Material { get; } = material;
        public ImageTexture? Texture;
        /// <summary>The field the shader reads now; null until the first one is ready.</summary>
        public SightRequest? Shown;
        public Task<byte[]>? Pending;
        public SightRequest PendingRequest;
        public int Wedges;
    }

    /// <summary>Each fill drawn now: whose it is, whether its sight field is ready, and how many wedges it shades. For checks.</summary>
    internal IReadOnlyList<(string UnitId, bool Ready, int Wedges)> ArcFills =>
        _arcFills.Select(pair => (pair.Key, pair.Value.Shown is not null && pair.Value.Mesh.Visible, pair.Value.Wedges)).ToArray();

    private void ClearArcFills()
    {
        foreach (var fill in _arcFills.Values) { _world.RemoveChild(fill.Mesh); fill.Mesh.QueueFree(); }
        _arcFills.Clear(); _arcFillMesh = null;
    }

    private void UpdateArcFills()
    {
        if (Simulation is null) return;
        var units = FiringArcWedges.GroupBy(wedge => wedge.Unit).ToDictionary(group => group.Key.Id, group => group.ToArray());
        foreach (var id in _arcFills.Keys.Where(id => !units.ContainsKey(id)).ToArray())
        {
            var gone = _arcFills[id]; _world.RemoveChild(gone.Mesh); gone.Mesh.QueueFree(); _arcFills.Remove(id);
        }
        foreach (var (id, wedges) in units)
        {
            var unit = wedges[0].Unit;
            if (!_arcFills.TryGetValue(id, out var fill)) _arcFills[id] = fill = CreateArcFill();
            var limit = wedges.Max(wedge => wedge.Range);
            // Two spare samples keep the far edge clear of the texture wrapping back to the eye.
            var wanted = new SightRequest(unit.Position, unit.Altitude, Mathf.CeilToInt(limit / SightStep) + 2);
            if (fill.Pending is { IsCompleted: true } done)
            {
                if (done.IsCompletedSuccessfully) ShowSightField(fill, fill.PendingRequest, done.Result);
                else GD.PushError($"Sight field failed: {done.Exception?.GetBaseException().Message}");
                fill.Pending = null;
            }
            if (fill.Pending is null && SightStale(fill.Shown, wanted))
            {
                var terrain = Simulation.Terrain; fill.PendingRequest = wanted;
                fill.Pending = Task.Run(() => terrain.SightField(wanted.Eye, wanted.Altitude, 0, SightRays, SightStep, wanted.Samples));
            }
            SetArcFillWedges(fill, unit, wedges, limit);
            fill.Material.SetShaderParameter("spacing", HatchSpacing * _surface.Density);
            fill.Material.SetShaderParameter("line_width", HatchWidth * _surface.Density);
            fill.Mesh.Visible = fill.Shown is not null;
        }
    }
    private static bool SightStale(SightRequest? shown, SightRequest wanted) => shown is not { } field || field.Samples < wanted.Samples
        || field.Eye.DistanceTo(wanted.Eye) > SightRefreshDistance || Math.Abs(field.Altitude - wanted.Altitude) > SightRefreshDistance;

    private ArcFill CreateArcFill()
    {
        _arcFillShader ??= new Shader { Code = ArcFillShader };
        _arcFillMesh ??= SurfaceMesh(Simulation!.Terrain);
        var material = new ShaderMaterial { Shader = _arcFillShader };
        var classes = Enum.GetValues<HardpointClass>();
        material.SetShaderParameter("class_tint", classes.Select(HatchColor).ToArray());
        // Screen y runs down, so a line drawn anticlockwise on screen has its normal turned the other way.
        material.SetShaderParameter("hatch_normal", classes.Select(type => Vector2.FromAngle(-Mathf.DegToRad(HatchAngles[(int)type] + 90))).ToArray());
        var mesh = new MeshInstance3D { Name = "ArcFill", Mesh = _arcFillMesh, MaterialOverride = material, Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        _world.AddChild(mesh);
        return new ArcFill(mesh, material);
    }

    private static void ShowSightField(ArcFill fill, SightRequest request, byte[] field)
    {
        var image = Image.CreateFromData(SightRays, request.Samples, false, Image.Format.R8, field);
        if (fill.Texture is not null && fill.Shown?.Samples == request.Samples) fill.Texture.Update(image);
        else { fill.Texture = ImageTexture.CreateFromImage(image); fill.Material.SetShaderParameter("sight", fill.Texture); }
        fill.Material.SetShaderParameter("eye", request.Eye);
        fill.Material.SetShaderParameter("reach", request.Samples * SightStep);
        fill.Shown = request;
    }

    private static void SetArcFillWedges(ArcFill fill,
        CombatUnit unit, IReadOnlyList<(CombatUnit Unit, FiringArcDirection Direction, float Range, HardpointClass[] Classes)> wedges, float limit)
    {
        var heading = new float[MaxFillWedges]; var from = new float[MaxFillWedges]; var to = new float[MaxFillWedges];
        var range = new float[MaxFillWedges]; var classes = new int[MaxFillWedges];
        var count = Math.Min(wedges.Count, MaxFillWedges);
        for (var i = 0; i < count; i++)
        {
            var (facing, start, end) = CombatRules.FiringArc(unit, wedges[i].Direction);
            heading[i] = facing.Angle(); from[i] = start; to[i] = end; range[i] = wedges[i].Range;
            classes[i] = wedges[i].Classes.Aggregate(0, (mask, type) => mask | 1 << (int)type);
        }
        var material = fill.Material;
        material.SetShaderParameter("center", unit.Position); material.SetShaderParameter("limit", limit);
        material.SetShaderParameter("count", count);
        material.SetShaderParameter("heading", heading); material.SetShaderParameter("arc_from", from);
        material.SetShaderParameter("arc_to", to); material.SetShaderParameter("range", range);
        material.SetShaderParameter("classes", classes);
        fill.Wedges = count;
    }
    /// <summary>A class's hatch: its hangar colour, linear as the shader expects, at the hatch's opacity.</summary>
    internal static Color HatchColor(HardpointClass type) => HangarLocationPanel.MountColor(type).SrgbToLinear() with { A = HatchAlpha };

    /// <summary>The surface mechs stand on, one quad per simulation cell, as the overlays' outlines follow it.</summary>
    private static ArrayMesh SurfaceMesh(BattlefieldTerrain terrain)
    {
        const float cell = BattlefieldTerrain.CellSize;
        var side = BattlefieldTerrain.GridSize; var halfCells = (side - 1) / 2;
        var vertices = new Vector3[side * side];
        for (var z = 0; z < side; z++) for (var x = 0; x < side; x++)
        {
            var point = new Vector2(x - halfCells, z - halfCells) * cell;
            vertices[z * side + x] = World(point, terrain.HeightAt(point));
        }
        var indices = new int[(side - 1) * (side - 1) * 6]; var next = 0;
        for (var z = 0; z < side - 1; z++) for (var x = 0; x < side - 1; x++)
        {
            int a = z * side + x, b = a + 1, c = a + side, d = c + 1;
            indices[next++] = a; indices[next++] = b; indices[next++] = c;
            indices[next++] = d; indices[next++] = c; indices[next++] = b;
        }
        var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices; arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
