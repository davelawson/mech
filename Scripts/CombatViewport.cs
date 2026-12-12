using Godot;

namespace Mech;

/// <summary>The battlefield range overlay R cycles through, in order.</summary>
public enum RangeOverlay { Sensors, WeaponRanges, FiringArcs }

/// <summary>Location-owned chassis models with a screen-space command/visibility overlay.</summary>
public partial class CombatViewport : Control
{
    public event Action<IReadOnlyList<string>, bool>? SelectionRequested;
    /// <summary>Ground point, picked mech and the movement mode an Alt (Walk) or Ctrl (Run) modifier sets.</summary>
    public event Action<Vector2, string?, MovementMode?, bool>? CommandRequested;
    /// <summary>A left-click on the ground while choosing a drop site.</summary>
    public event Action<Vector2>? DropRequested;
    /// <summary>The local player is choosing a drop site: a left-click places it, and the site under the pointer is previewed.</summary>
    public bool DropPlacing { get; set; }
    /// <summary>Why the local player's lance cannot drop at a point, or null when it can.</summary>
    public Func<Vector2, string?>? DropSiteProblem { get; set; }
    /// <summary>The name shown on a lance's drop site.</summary>
    public Func<int, string>? LanceLabel { get; set; }
    /// <summary>The local player's lance, whose drop site is previewed in its colour.</summary>
    public int Slot { get; set; }
    public const float FastPanMultiplier = 5;
    public CombatSimulation? Simulation { get; private set; }
    public IReadOnlyCollection<string> Selection { get; set; } = Array.Empty<string>();
    public string? InspectedEnemy { get; set; }
    /// <summary>Which rings the selected friendlies show. A view setting only: each battle starts on sensors.</summary>
    public RangeOverlay Overlay { get; set; } = RangeOverlay.Sensors;
    public string? HoveredMech { get; private set; }
    /// <summary>Jump targeting is armed: draw selected range circles and the landing point under the pointer.</summary>
    public bool JumpArmed { get; set; }
    public bool CommandsEnabled
    {
        get => _commandsEnabled;
        set { _commandsEnabled = value; if (!value) CancelDrag(); }
    }
    public Camera3D Camera { get; private set; } = null!;
    private SoundPlayer? _sound;
    /// <summary>Plays the battlefield's sounds: the app's player by default, or one a standalone view is given.</summary>
    public SoundPlayer? Sound { get => _sound ??= SoundPlayer.For(this); set => _sound = value; }
    private CombatAudio _audio = null!;
    internal CombatAudio Audio => _audio;
    private static long SoundKey(ShotEffect effect, int part) => effect.Shot.Sequence * 128 + part;
    private SubViewport _viewport = null!;
    private NativeViewportContainer _surface = null!;
    private Node3D _world = null!;
    private Node3D? _terrainView;
    private DirectionalLight3D? _sun;
    private WorldEnvironment? _environment;
    private readonly Dictionary<string, MechModel> _models = [];
    internal MechModel ModelOf(string unitId) => _models[unitId];
    private readonly Dictionary<string, Aabb> _pickBounds = [];
    private readonly List<ShotEffect> _effects = [];
    private const float ShotLife = .45f;
    private const float BeamReach = .1f;
    private const float BeamFade = .15f;
    private static readonly CylinderMesh BeamMesh = new() { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 10, Rings = 1 };
    // A missed laser stays solid to maximum range, then loses coherence until it vanishes at this multiple of it.
    internal const float LaserMissReach = 1.5f;
    // The fading continuation's alpha runs linearly along the beam from 1 at its base to end_alpha at its tip,
    // so terrain can cut it short at its true partial intensity.
    private static readonly Shader TailShader = new() { Code = """
        shader_type spatial;
        render_mode unshaded, blend_add, cull_disabled, shadows_disabled;
        uniform vec4 albedo : source_color;
        uniform float end_alpha = 0.0;
        varying float along;
        void vertex() { along = VERTEX.y + 0.5; }
        void fragment() { ALBEDO = albedo.rgb; ALPHA = albedo.a * mix(1.0, end_alpha, along); }
        """ };
    // Where a missed laser strikes the ground it scorches a mark that fades after the burn.
    internal const float BurnMarkFadeSeconds = 5;
    internal const float BurnMarkScale = 6;
    private const float BurnMarkLift = .3f;
    private static readonly Color BurnMarkColor = new(.08f, .06f, .05f);
    private static readonly PlaneMesh BurnMarkMesh = new() { Size = new Vector2(2, 2) };
    private static readonly GradientTexture2D BurnMarkTexture = new()
    {
        Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(.5f, .5f), FillTo = new Vector2(1, .5f), Width = 64, Height = 64,
        Gradient = new Gradient { Colors = [new Color(1, 1, 1, .85f), new Color(1, 1, 1, .6f), new Color(1, 1, 1, 0)], Offsets = [0, .5f, 1] }
    };
    private sealed class BurnMark(MeshInstance3D mesh)
    {
        public MeshInstance3D Mesh { get; } = mesh;
        public double? Released { get; set; }
    }
    private readonly List<BurnMark> _burnMarks = [];
    private static readonly SphereMesh BlastMesh = new() { Radius = 1, Height = 2, RadialSegments = 16, Rings = 8 };
    private const float MuzzleFlash = .1f;
    private const float ShellFade = .1f;
    private static readonly Color ShellColor = new(1, .72f, .25f);
    private static readonly Color BulletColor = new(1, .85f, .3f);
    private static readonly Color BlastColor = new(1, .5f, .12f);
    private static readonly Color BloomColor = new(.6f, .1f, .03f);
    // A unit-length capsule along +Y, stretched to the caliber's bullet.
    private static readonly CapsuleMesh BulletMesh = new() { Radius = .5f, Height = 1, RadialSegments = 12, Rings = 4 };
    /// <summary>Bullet length in shell radii.</summary>
    internal const float BulletLength = 5;
    // A shell's white-hot core reaches this share of the fireball radius over the first part of the explosion.
    internal const float BurstShare = .45f;
    internal const float BurstPortion = .4f;
    // An attack that destroys a location sets off a large explosion there.
    internal const float DestructionRadius = 37.5f * CombatRules.BodyScale;
    internal const float DestructionSeconds = 1.1f;
    private const int DestructionDebris = 5;
    // A PPC flashes a brief beam, then a glowing bolt races down it and bursts in crackling arcs.
    private static readonly Color PpcColor = new(.6f, .4f, 1);
    private static readonly Color PpcWhite = Colors.White.Lerp(PpcColor, .3f);
    internal const float PpcBeamRadius = .3f * CombatRules.BodyScale;
    /// <summary>The beam holds for the maximum-range flight time, past the bolt landing at any range, then fades out over the rest of its half second.</summary>
    internal const float PpcBeamHold = (float)CombatRules.PpcMaximumRangeSeconds;
    internal const float PpcBeamSeconds = .5f;
    internal const float PpcBoltRadius = 2.7f * CombatRules.BodyScale;
    internal const float PpcBurstRadius = 13.5f * CombatRules.BodyScale;
    internal const float PpcBurstSeconds = .8f;
    internal const int PpcRadialArcs = 6;
    private const int PpcArcSegments = 3;
    private const float PpcArcRadius = .375f * CombatRules.BodyScale;
    /// <summary>Arcs jump to new random paths this often, in effect age.</summary>
    private const float PpcArcFlicker = .06f;
    // A machine gun's burst streams tiny yellow and orange tracers; hits spark on the target, misses vanish.
    internal const int TracerRounds = 15;
    internal const float TracerRadius = .3f * CombatRules.BodyScale;
    internal const float TracerLength = 6 * CombatRules.BodyScale;
    internal const float TracerScatter = 2.25f * CombatRules.BodyScale;
    internal const float SparkRadius = .75f * CombatRules.BodyScale;
    internal const float SparkSeconds = .08f;
    internal const float TracerFlashSeconds = .04f;
    private const float TracerFlashRadius = 1.2f * CombatRules.BodyScale;
    internal static readonly Color TracerYellow = new(1, .9f, .3f);
    internal static readonly Color TracerOrange = new(1, .55f, .1f);
    private static readonly Color SparkColor = new(1, 1, .75f);
    // A flamer pours a billowing stream of fire puffs for FlameEmitSeconds. Each puff swells and cools from white-hot through
    // yellow and orange to dark red as it flies, then splashes and dies where it lands, trailing a little smoke.
    internal const int FlamePuffs = 40;
    internal const float FlameEmitSeconds = .6f;
    internal const float FlameFlightSeconds = .3f;
    internal const float FlameSplashSeconds = .1f;
    /// <summary>From the stream appearing at the muzzle to its last puff dying away.</summary>
    internal const float FlameSeconds = FlameEmitSeconds * (FlamePuffs - .6f) / FlamePuffs + FlameFlightSeconds + FlameSplashSeconds;
    internal const float FlameMuzzleRadius = 1f * CombatRules.BodyScale;
    internal const float FlameLandRadius = 8f * CombatRules.BodyScale;
    internal const float FlameSplashRadius = 12f * CombatRules.BodyScale;
    /// <summary>A puff's length along its flight over its width.</summary>
    internal const float FlameStretch = 1.4f;
    /// <summary>Hit puffs land within this of the struck location; the stream fans out toward it.</summary>
    internal const float FlameScatter = 3f * CombatRules.BodyScale;
    /// <summary>How far a puff billows off the stream's line by the time it lands.</summary>
    internal const float FlameTurbulence = 4f * CombatRules.BodyScale;
    /// <summary>The stream bows upward like a hose's by this share of its length.</summary>
    internal const float FlameArc = .012f;
    /// <summary>A missed stream burns out at this multiple of the flamer's maximum range.</summary>
    internal const float FlameMissReach = 1.3f;
    private const float FlameGlowRadius = 2f * CombatRules.BodyScale;
    private static readonly Color FlameHot = new(1, 1, .8f);
    /// <summary>Each puff's additive strength; overlapping puffs build up to white-hot only where the stream is dense.</summary>
    private const float FlameStrength = .6f;
    private static readonly Color FlameRed = new(.75f, .12f, .02f);
    private static readonly Color FlameSmokeColor = new(.12f, .1f, .09f);
    // Puffs fade softly toward their silhouettes and are broken up by a noise pattern each puff shifts as it flies,
    // so overlapping puffs read as ragged, roiling fire rather than solid balls. blend_add for fire, blend_mix for smoke.
    private static string PuffShaderCode(string blend) => $$"""
        shader_type spatial;
        render_mode unshaded, {{blend}}, cull_back, shadows_disabled, depth_draw_never;
        uniform vec4 albedo : source_color;
        uniform float phase = 0.0;
        varying vec3 local;
        void vertex() { local = VERTEX; }
        float hash(vec3 p) { return fract(sin(dot(p, vec3(12.9898, 78.233, 37.719))) * 43758.5453); }
        float noise(vec3 p)
        {
            vec3 i = floor(p); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
            return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
                mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
        }
        void fragment()
        {
            float rim = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
            float grain = noise(local * 2.5 + vec3(phase, phase * 1.7, -phase)) * 0.65 + noise(local * 5.0 - vec3(phase * 2.3)) * 0.35;
            ALBEDO = albedo.rgb;
            float soft = pow(rim, 1.6);
            ALPHA = albedo.a * soft * smoothstep(0.25, 0.85, grain + soft * 0.3);
        }
        """;
    private static readonly Shader FlameShader = new() { Code = PuffShaderCode("blend_add") };
    private static readonly Shader SmokeShader = new() { Code = PuffShaderCode("blend_mix") };
    /// <summary>A puff's fire color from leaving the muzzle (0) to landing (1): white-hot, yellow, orange, then dark red.</summary>
    internal static Color FlamePuffColor(float progress)
    {
        progress = Math.Clamp(progress, 0, 1);
        return progress < .2f ? FlameHot.Lerp(FlameYellow, progress / .2f)
            : progress < .55f ? FlameYellow.Lerp(FlameOrange, (progress - .2f) / .35f)
            : FlameOrange.Lerp(FlameRed, (progress - .55f) / .45f);
    }
    // Missile salvos ripple out of the rack and skitter in flight, gathering only as they reach their impact points.
    internal const float MissileRipple = .25f;
    internal const float MissileWobble = 11.25f * CombatRules.BodyScale;
    internal const float MissileBlastRadius = 3.75f * CombatRules.BodyScale;
    internal const float MissileBlastSeconds = .3f;
    internal const float MissileTrailSeconds = .04f;
    /// <summary>LRMs leave the rack at 40% of their average speed and dive in at 160%.</summary>
    internal const float LrmLaunchShare = 2f / 3;
    private static readonly Color MissileGlow = new(1, .85f, .55f);
    private static readonly Color FlameYellow = new(1, .9f, .2f);
    private static readonly Color FlameOrange = new(1, .45f, .05f);
    /// <summary>Flame trail color from the tail (0) to the missile (1): orange, yellow, white, fading out toward the tail.</summary>
    internal static Color FlameColor(float along) => new(along < .5f ? FlameOrange.Lerp(FlameYellow, along * 2)
        : FlameYellow.Lerp(Colors.White, along * 2 - 1), along);
    // The beam cylinder with one middle ring, recolored by height so the trail's +Y end is the missile.
    internal static readonly ArrayMesh FlameMesh = BuildFlameMesh();
    private static ArrayMesh BuildFlameMesh()
    {
        var arrays = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 8, Rings = 1 }.GetMeshArrays();
        arrays[(int)Mesh.ArrayType.Color] = ((Vector3[])arrays[(int)Mesh.ArrayType.Vertex]).Select(vertex => FlameColor(vertex.Y + .5f)).ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
    // The muzzle is chosen when the weapon fires; both ends follow the animated models while the effect fades.
    // Effects age with simulation time, so pause freezes a laser burn in step with its delayed damage.
    private sealed class ShotEffect(CombatShot shot, MechLocation mount, Node3D? muzzle, double start, WeaponKind? laser, WeaponKind? shell = null)
    {
        public CombatShot Shot { get; } = shot;
        public MechLocation Mount { get; } = mount;
        public Node3D? Muzzle { get; } = muzzle;
        public double Start { get; } = start;
        public WeaponKind? Laser { get; } = laser;
        public WeaponKind? Shell { get; } = shell;
        public float Duration => Salvo is { } salvo ? salvo.Max(missile => missile.Arrival) + MissileBlastSeconds
            : Rounds is { } rounds ? rounds.Max(round => round.Launched ? round.Fired + round.Flight + Math.Max(SparkSeconds, ShellFade)
                : round.Fired < (CutOff ?? float.MaxValue) ? float.MaxValue : 0)
            : Flames is { } flames ? flames.Max(puff => puff.Launched ? puff.Fired + FlameFlightSeconds + FlameSplashSeconds
                : puff.Fired < (CutOff ?? float.MaxValue) ? float.MaxValue : 0)
            : Ppc ? Flight + (Shot.Hit || Grounded ? PpcBurstSeconds : ShellFade)
            : Shell is { } kind ? Flight + (Shot.Hit || Grounded ? ExplosionSeconds(kind) : ShellFade)
            : Laser is null ? ShotLife : (float)CombatRules.LaserBurnSeconds + BeamFade;
        public double? BurnLanded { get; set; }
        public MeshInstance3D? Halo { get; set; }
        public MeshInstance3D? Core { get; set; }
        // A miss's fading continuation beyond maximum range, and its scorch where it meets the ground.
        public MeshInstance3D? TailHalo { get; set; }
        public MeshInstance3D? TailCore { get; set; }
        public BurnMark? Scorch { get; set; }
        // A shell leaves from where it was fired. A miss flies on to the ground or fades beyond maximum range.
        public Vector3 Launch { get; set; }
        public Vector3 MissEnd { get; set; }
        public bool Grounded { get; set; }
        public float Flight { get; set; }
        public MeshInstance3D? Slug { get; set; }
        public MeshInstance3D? Flash { get; set; }
        public MeshInstance3D? Blast { get; set; }
        public MeshInstance3D? Burst { get; set; }
        public IReadOnlyList<MissileFlight>? Salvo { get; set; }
        public bool Ppc { get; init; }
        /// <summary>A PPC's beam, bolt and burst; each arc is PpcArcSegments jagged segments, then one arc per splashed location.</summary>
        public MeshInstance3D[] PpcMeshes { get; set; } = [];
        public MechLocation[] SplashLocations { get; set; } = [];
        /// <summary>Peak height of the salvo's arc above the straight line to its target.</summary>
        public float Loft { get; set; }
        public WeaponSpec? Weapon { get; init; }
        /// <summary>A machine gun burst's tracers, and the effect age at which its shooter stopped firing.</summary>
        public IReadOnlyList<TracerRound>? Rounds { get; set; }
        public float? CutOff { get; set; }
        /// <summary>A flamer stream's fire puffs, emitted over FlameEmitSeconds until CutOff.</summary>
        public IReadOnlyList<FlamePuff>? Flames { get; set; }
    }
    private sealed class FlamePuff(float fired, Vector3 scatter, float spin, float size)
    {
        /// <summary>The puff's size relative to the stream's, so its edge stays ragged.</summary>
        public float Size { get; } = size;
        public float Fired { get; } = fired;
        /// <summary>Offset from the struck location for a hit; a miss fans out twice as wide around its miss point.</summary>
        public Vector3 Scatter { get; } = scatter;
        /// <summary>The direction and share of FlameTurbulence the puff billows off the stream's line, rising more than sinking.</summary>
        public Vector3 Drift { get; init; }
        /// <summary>Phase of the puff's sideways flicker in flight.</summary>
        public float Spin { get; } = spin;
        public bool Launched { get; set; }
        public Vector3 Launch { get; set; }
        public Vector3 MissEnd { get; set; }
        public bool Grounded { get; set; }
        public Vector3 Position { get; set; }
        public Vector3 End { get; set; }
        public MeshInstance3D Fire { get; set; } = null!;
        public MeshInstance3D Smoke { get; set; } = null!;
    }
    private sealed class TracerRound(float fired, Color color, Vector3 scatter)
    {
        public float Fired { get; } = fired;
        public Color Color { get; } = color;
        /// <summary>Offset from the struck location for a hit; a miss spreads three times wider around its miss point.</summary>
        public Vector3 Scatter { get; } = scatter;
        public bool Launched { get; set; }
        public Vector3 Launch { get; set; }
        public Vector3 MissEnd { get; set; }
        public bool Grounded { get; set; }
        public float Flight { get; set; }
        public Vector3 Head { get; set; }
        public Vector3 End { get; set; }
        public MeshInstance3D Streak { get; set; } = null!;
        public MeshInstance3D Spark { get; set; } = null!;
    }
    private sealed class MissileFlight(CombatMissile missile, Node3D? tube, float delay, float arrival, float amplitude, float[] waves)
    {
        /// <summary>Launch speed relative to the steady acceleration over the flight; see MissileProgress.</summary>
        public float LaunchShare { get; set; }
        public CombatMissile Missile { get; } = missile;
        public Node3D? Tube { get; } = tube;
        public float Delay { get; } = delay;
        public float Arrival { get; set; } = arrival;
        public float Amplitude { get; } = amplitude;
        /// <summary>Two lateral and two vertical waves: cycles per flight, then phases.</summary>
        public float[] Waves { get; } = waves;
        public Vector3 Launch { get; set; }
        public Vector3 MissEnd { get; set; }
        public MeshInstance3D Glow { get; set; } = null!;
        public MeshInstance3D Trail { get; set; } = null!;
        public MeshInstance3D Flash { get; set; } = null!;
        public MeshInstance3D Blast { get; set; } = null!;
    }
    private sealed class Destruction(string targetId, MechLocation location, double start, Vector3[] scatter)
    {
        public string TargetId { get; } = targetId;
        public MechLocation Location { get; } = location;
        public double Start { get; } = start;
        /// <summary>Each debris blob's outward direction and relative reach.</summary>
        public Vector3[] Scatter { get; } = scatter;
        public MeshInstance3D Core { get; set; } = null!;
        public MeshInstance3D Fireball { get; set; } = null!;
        public MeshInstance3D Bloom { get; set; } = null!;
        public MeshInstance3D[] Debris { get; set; } = [];
        public IEnumerable<MeshInstance3D> Meshes => Debris.Prepend(Bloom).Prepend(Fireball).Prepend(Core);
    }
    private readonly List<Destruction> _destructions = [];
    internal static float ExplosionRadius(WeaponKind kind) => kind switch
    {
        WeaponKind.AC2 => 4.5f, WeaponKind.AC5 => 7.5f, WeaponKind.AC10 => 12, _ => 18
    } * CombatRules.BodyScale;
    internal static float ExplosionSeconds(WeaponKind kind) => kind switch
    {
        WeaponKind.AC2 => .3f, WeaponKind.AC5 => .4f, WeaponKind.AC10 => .5f, _ => .6f
    };
    internal static float ShellRadius(WeaponKind kind) => kind switch
    {
        WeaponKind.AC2 => .9f, WeaponKind.AC5 => 1.2f, WeaponKind.AC10 => 1.5f, _ => 1.95f
    } * CombatRules.BodyScale;
    // A mostly colored core keeps additive beams from washing out to white.
    internal const float LaserCoreWhite = .3f;
    internal static Color LaserColor(WeaponKind kind) => kind switch
    {
        WeaponKind.SmallLaser => new Color(1, 0, 0),
        WeaponKind.MediumLaser => new Color(0, 1, 0),
        _ => new Color(.1f, .2f, 1)
    };
    internal static float LaserRadius(WeaponKind kind) => kind switch
    {
        WeaponKind.SmallLaser => .3f, WeaponKind.MediumLaser => .6f, _ => .9f
    } * CombatRules.BodyScale;
    private Vector3 _focus = new(0, 0, CombatRules.DeploymentDepth - 600);
    /// <summary>Seconds a <see cref="GlideTo"/> takes to carry the camera to its point.</summary>
    public const double FocusSeconds = .4;
    private Vector3 _glideFrom, _glideTo;
    private double _glideTime = -1;
    /// <summary>The camera is gliding to a point chosen from a card.</summary>
    public bool Gliding => _glideTime >= 0;
    /// <summary>Where the camera pivots on the ground, as a battlefield point.</summary>
    public Vector2 FocusPoint => new(_focus.X, _focus.Z);
    private static readonly float DefaultPitch = Mathf.Atan2(80, 70);
    private static readonly float OrbitRadius = new Vector2(4200, 4800).Length();
    internal const float RightDragThreshold = 12;
    private static readonly float OrbitSensitivity = Mathf.DegToRad(.25f);
    /// <summary>The closest zoom: a camera view 180 metres tall at the old 15-metre model unit, scaled with the mechs.</summary>
    internal const float MinimumZoom = 180 * CombatRules.BodyScale;
    private float _yaw;
    private float _pitch = DefaultPitch;
    private bool _commandsEnabled = true;
    private bool _windowFocused = true;
    private bool _rightPressed;
    private bool _rightDragging;
    private Vector2 _rightCursorStart;
    private Vector2 _rightDisplacement;
    private Input.MouseModeEnum _previousMouseMode;
    private bool _selecting;
    private bool _panning;
    private bool _rotating;
    private Vector2 _dragStart;
    private Vector2 _dragEnd;

    public override void _Ready()
    {
        ClipContents = true; FocusMode = FocusModeEnum.All; MouseDefaultCursorShape = CursorShape.Cross;
        var surface = _surface = new NativeViewportContainer { MouseFilter = MouseFilterEnum.Ignore, ShowBehindParent = true };
        AddChild(surface);
        _viewport = new SubViewport { OwnWorld3D = true, GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible, HandleInputLocally = false, AudioListenerEnable3D = true };
        surface.AddChild(_viewport);
        _world = new Node3D(); _viewport.AddChild(_world);
        _audio = new CombatAudio(() => Sound, _world);
        Camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 1500, Far = 24000, Current = true };
        _world.AddChild(Camera);
        CreateOutline();
        ApplyLighting(null);
        Resized += QueueRedraw;
        FocusExited += CancelDrag;
        MouseExited += () => SetHovered(null);
        VisibilityChanged += () => { if (!IsVisibleInTree()) CancelDrag(); };
        GetWindow().FocusExited += WindowFocusExited;
        GetWindow().FocusEntered += WindowFocusEntered;
        UpdateCamera();
    }
    private void ApplyLighting(Biome? biome)
    {
        foreach (var old in new Node?[] { _sun, _environment }.OfType<Node>()) { _world.RemoveChild(old); old.QueueFree(); }
        var (sun, environment) = BattlefieldTerrainView.Lighting(biome);
        _world.AddChild(_sun = sun); _world.AddChild(_environment = new WorldEnvironment { Environment = environment });
    }
    /// <summary>A player's marker on the battlefield, which fades after <see cref="PingSeconds"/>.</summary>
    public sealed record BattlefieldPing(Vector2 Point, string Label, Color Color, double Placed);
    public const double PingSeconds = 5;
    private readonly List<BattlefieldPing> _pings = [];
    public IReadOnlyList<BattlefieldPing> Pings => _pings;
    private static double Now => Time.GetTicksMsec() / 1000d;
    public void Ping(Vector2 point, string label, Color color) { _pings.Add(new(point, label, color, Now)); QueueRedraw(); }
    public void Display(CombatSimulation simulation)
    {
        CancelDrag(); _pings.Clear();
        if (Simulation is not null) Simulation.ShotFired -= OnShot;
        foreach (var model in _models.Values) { _world.RemoveChild(model); model.QueueFree(); }
        for (var i = _effects.Count - 1; i >= 0; i--) RemoveEffect(i);
        for (var i = _destructions.Count - 1; i >= 0; i--) RemoveDestruction(i);
        for (var i = _criticalBlasts.Count - 1; i >= 0; i--) RemoveCriticalBlast(i);
        foreach (var mark in _burnMarks) mark.Mesh.QueueFree();
        _burnMarks.Clear();
        foreach (var dust in _dust) dust.Mesh.QueueFree();
        _dust.Clear(); _airborne.Clear(); _fallen.Clear(); _audio.Clear();
        foreach (var seat in _seats) { seat.Seat.QueueFree(); foreach (var puff in seat.Puffs) puff.Mesh.QueueFree(); }
        _seats.Clear(); _ejected.Clear(); _surrendered.Clear();
        _models.Clear(); _pickBounds.Clear(); ClearArcFills(); ClearDropships();
        LeaveShoulderView();
        Simulation = simulation; Simulation.ShotFired += OnShot; InspectedEnemy = null; _glideTime = -1; Selection = Array.Empty<string>();
        if (_terrainView is not null) { _world.RemoveChild(_terrainView); _terrainView.QueueFree(); }
        _terrainView = BattlefieldTerrainView.Create(simulation.Terrain); _world.AddChild(_terrainView);
        ResetTrees();
        ApplyLighting(simulation.Terrain.Biome);
        FocusOn(new Vector2(0, CombatRules.DeploymentDepth - 600)); _yaw = 0; _pitch = DefaultPitch; Camera.Size = 1500;
        if (simulation.Patrol is { Layout: var layout })
        {
            // Open behind the company's start, looking into the arena.
            var inward = PatrolLayout.Inward(layout.StartEdge); var focus = layout.StartCenter + inward * 600;
            FocusOn(focus); _yaw = Mathf.Atan2(-inward.X, -inward.Y);
        }
        if (simulation.Drop is { Zone: var zone })
        {
            // The drop phase opens over the whole drop zone with north up, whichever edge the zone is on.
            var focus = PatrolLayout.EdgePoint(zone.Edge, 0, CombatRules.DropZoneDepth + 400);
            FocusOn(focus); _yaw = 0; Camera.Size = 5400;
        }
        UpdateCamera();
        foreach (var unit in simulation.Units) CreateMech(unit);
        if (simulation.Drop is not null || simulation.Dropships.Count > 0) DropshipModel.Preload(DropshipModel.Leopard);
        CancelDrag(); SyncModels(); QueueRedraw();
    }
    internal void OnShot(CombatShot shot)
    {
        if (Simulation is null) return;
        Destroy(shot); ShowCriticals(shot);
        if (shot.Burn)
        {
            foreach (var effect in _effects.Where(item => item.Shot.Sequence == shot.Sequence)) effect.BurnLanded = Simulation.Elapsed;
            return;
        }
        // The shell effect times its own flight from the discharge.
        if (shot.Impact) return;
        var attacker = Simulation.Unit(shot.AttackerId);
        if (attacker.Side != CombatSide.Friendly && !Simulation.Detected(CombatSide.Friendly, shot.AttackerId)) return;
        var weapon = attacker.Spec.Weapons.FirstOrDefault(item => item.Id == shot.WeaponId);
        var laser = weapon is not null && CombatRules.IsLaser(weapon.Kind) ? weapon.Kind : (WeaponKind?)null;
        var shell = weapon is not null && CombatRules.IsAutocannon(weapon.Kind) ? weapon.Kind : (WeaponKind?)null;
        var created = new ShotEffect(shot, weapon?.Location ?? MechLocation.CenterTorso,
            weapon is null ? null : _models[shot.AttackerId].NextFiringMarker(weapon.Id), Simulation.Elapsed, laser, shell)
        { Ppc = weapon is not null && CombatRules.IsPpc(weapon.Kind), Weapon = weapon };
        if (laser is { } kind)
        {
            var color = LaserColor(kind);
            created.Halo = Beam(color); created.Core = Beam(color.Lerp(Colors.White, LaserCoreWhite));
            if (!shot.Hit && weapon is not null)
            {
                created.TailHalo = TailBeam(color); created.TailCore = TailBeam(color.Lerp(Colors.White, LaserCoreWhite));
            }
        }
        if (shell is not null) LaunchShell(created, weapon!);
        if (created.Ppc) LaunchPpc(created, weapon!);
        if (shot.Missiles.Count > 0) LaunchSalvo(created, weapon!);
        if (weapon is not null && CombatRules.IsMachineGun(weapon.Kind)) LoadBurst(created);
        if (weapon is not null && WeaponDefinitions.Of(weapon.Kind).Family == WeaponFamily.Flamer) LoadFlames(created);
        _effects.Add(created);
        if (weapon is null) return;
        _audio.Fired(weapon.Kind, created.Muzzle?.GlobalPosition ?? _models[shot.AttackerId].LocationCenter(created.Mount));
        if (laser is not null && shot.Hit) _audio.Play(Cue.LaserHit, _models[shot.TargetId].LocationCenter(shot.Location));
    }
    // Unshaded additive cylinders read as a glowing beam from any camera angle without post-processing.
    private MeshInstance3D TailBeam(Color color)
    {
        var material = new ShaderMaterial { Shader = TailShader };
        material.SetShaderParameter("albedo", color);
        var beam = new MeshInstance3D { Mesh = BeamMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = material, Visible = false };
        _world.AddChild(beam);
        return beam;
    }
    private MeshInstance3D Beam(Color color, Mesh? mesh = null)
    {
        var beam = new MeshInstance3D
        {
            Mesh = mesh ?? BeamMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                AlbedoColor = color
            }
        };
        _world.AddChild(beam);
        return beam;
    }
    // A straight projectile leaves from where it was fired. A miss flies on to the ground or fades 300 metres beyond maximum range.
    private void AimProjectile(ShotEffect effect, WeaponSpec weapon, float speed)
    {
        var (from, to, _) = ShotPath(effect);
        effect.Launch = from;
        if (effect.Shot.Hit) effect.Flight = (float)effect.Shot.FlightSeconds;
        else
        {
            var direction = (to - from).Normalized();
            var reach = CombatRules.MaximumRangeMetres(weapon.Maximum) + 300;
            var beyond = Math.Max(0, reach - from.DistanceTo(to));
            var ground = Simulation!.Terrain.RayDistance(to, direction, beyond);
            effect.Grounded = ground is not null;
            effect.MissEnd = ground is { } distance ? to + direction * distance : from + direction * reach;
            effect.Flight = from.DistanceTo(effect.MissEnd) / speed;
        }
    }
    private void LaunchShell(ShotEffect effect, WeaponSpec weapon)
    {
        AimProjectile(effect, weapon, CombatRules.ShellSpeed);
        effect.Slug = Beam(BulletColor, BulletMesh); effect.Slug.Visible = false;
        effect.Flash = Blob(ShellColor.Lerp(Colors.White, .5f)); effect.Blast = Blob(BlastColor); effect.Burst = Blob(Colors.White);
    }
    private MeshInstance3D Blob(Color color)
    {
        var blob = Beam(color); blob.Mesh = BlastMesh; blob.Visible = false;
        return blob;
    }
    // Where the shell is now, or where it struck: hits track the struck location on the moving target.
    private Vector3 ShellPoint(ShotEffect effect, float age)
    {
        var end = effect.Shot.Hit ? ShotPath(effect).To : effect.MissEnd;
        return effect.Flight <= 0 ? end : effect.Launch.Lerp(end, Math.Clamp(age / effect.Flight, 0, 1));
    }
    internal IEnumerable<(CombatShot Shot, Vector3 Position, bool Flying, bool Exploding)> Shells() =>
        _effects.Where(effect => effect.Shell is not null)
            .Select(effect => (effect.Shot, ShellPoint(effect, Age(effect)), effect.Slug!.Visible, effect.Blast!.Visible));
    private void UpdateShell(ShotEffect effect)
    {
        if (effect.Shell is not { } kind) return;
        var age = Age(effect);
        static void Set(MeshInstance3D mesh, float alpha)
        {
            mesh.Visible = alpha > 0;
            var material = (StandardMaterial3D)mesh.MaterialOverride;
            material.AlbedoColor = new Color(material.AlbedoColor, alpha);
        }
        var flash = Math.Clamp(1 - age / MuzzleFlash, 0, 1);
        Set(effect.Flash!, flash);
        if (flash > 0) effect.Flash!.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * ExplosionRadius(kind) * (.6f - .2f * flash)), effect.Launch);
        // The bullet flies nose-first along its path, with no trail.
        var head = ShellPoint(effect, age);
        var axis = (effect.Shot.Hit ? ShotPath(effect).To : effect.MissEnd) - effect.Launch;
        var flying = age < effect.Flight;
        var fade = flying ? 1 : effect.Shot.Hit || effect.Grounded ? 0 : Math.Clamp(1 - (age - effect.Flight) / ShellFade, 0, 1);
        Set(effect.Slug!, axis.LengthSquared() > 1e-6f ? fade : 0);
        if (effect.Slug!.Visible) effect.Slug.GlobalTransform = Bullet(head, axis.Normalized(), ShellRadius(kind));
        // The fireball swells to its caliber's radius and fades over its caliber's duration, around a brief white-hot core.
        var blast = flying || !(effect.Shot.Hit || effect.Grounded) ? -1 : (age - effect.Flight) / ExplosionSeconds(kind);
        if (blast is >= 0 and < 1) _audio.Landed(SoundKey(effect, 0), Cue.ShellExplosion, head, CombatAudio.Caliber(kind));
        Set(effect.Blast!, blast is >= 0 and < 1 ? 1 - blast * blast : 0);
        if (effect.Blast!.Visible)
            effect.Blast.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * ExplosionRadius(kind) * (.35f + .65f * Mathf.Sqrt(blast))), head);
        var burst = blast < 0 ? -1 : blast / BurstPortion;
        Set(effect.Burst!, burst is >= 0 and < 1 ? 1 - burst : 0);
        if (effect.Burst!.Visible)
            effect.Burst.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * ExplosionRadius(kind) * BurstShare * Mathf.Sqrt(burst)), head);
    }
    private void LaunchPpc(ShotEffect effect, WeaponSpec weapon)
    {
        // Every bolt flies at the weapon's one speed; a miss flies on past the target.
        AimProjectile(effect, weapon, CombatRules.PpcSpeed(weapon));
        effect.SplashLocations = effect.Shot.Splashes.Select(splash => splash.Location).Distinct().ToArray();
        var arcs = (PpcRadialArcs + effect.SplashLocations.Length) * PpcArcSegments;
        // Beam halo and core, bolt halo and core, burst glow and flash, then the arc segments.
        effect.PpcMeshes = new[] { Beam(PpcColor), Beam(PpcColor.Lerp(Colors.White, .5f)), Blob(PpcColor), Blob(PpcWhite),
            Blob(PpcColor), Blob(PpcWhite) }.Concat(Enumerable.Range(0, arcs).Select(_ => Beam(PpcColor.Lerp(Colors.White, .6f)))).ToArray();
        foreach (var mesh in effect.PpcMeshes) mesh.Visible = false;
    }
    // A cylinder of BeamMesh spanning two points.
    private static Transform3D Span(Vector3 from, Vector3 to, float radius)
    {
        var axis = to - from;
        var across = axis.Cross(Math.Abs(axis.Normalized().Y) > .9f ? Vector3.Right : Vector3.Up).Normalized();
        return new Transform3D(new Basis(across * radius, axis, axis.Cross(across).Normalized() * radius), (from + to) / 2);
    }
    private void UpdatePpc(ShotEffect effect)
    {
        if (!effect.Ppc) return;
        var age = Age(effect);
        var meshes = effect.PpcMeshes;
        static void Set(MeshInstance3D mesh, float alpha)
        {
            mesh.Visible = alpha > 0;
            var material = (StandardMaterial3D)mesh.MaterialOverride;
            material.AlbedoColor = new Color(material.AlbedoColor, alpha);
        }
        static void Sphere(MeshInstance3D mesh, float alpha, float radius, Vector3 at)
        {
            Set(mesh, radius > 0 ? alpha : 0);
            if (mesh.Visible) mesh.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * radius), at);
        }
        // The beam appears at full length at once, holds briefly and fades.
        var (from, to, _) = ShotPath(effect);
        var beam = age < PpcBeamHold ? 1 : Math.Clamp(1 - (age - PpcBeamHold) / (PpcBeamSeconds - PpcBeamHold), 0, 1);
        for (var i = 0; i < 2; i++)
        {
            Set(meshes[i], from.DistanceSquaredTo(to) > 1e-6f ? beam : 0);
            if (meshes[i].Visible) meshes[i].GlobalTransform = Span(from, to, PpcBeamRadius * (i == 0 ? 1 : .4f));
        }
        // The bolt races down the beam's path to the struck location on the moving target.
        var head = ShellPoint(effect, age);
        var flying = age < effect.Flight;
        var bolt = flying ? 1 : effect.Shot.Hit || effect.Grounded ? 0 : Math.Clamp(1 - (age - effect.Flight) / ShellFade, 0, 1);
        Sphere(meshes[2], bolt, PpcBoltRadius, head);
        Sphere(meshes[3], bolt, PpcBoltRadius * .5f, head);
        // The burst: a blue glow around a brief white flash, with flickering arcs radiating out and jumping to each splashed location.
        var t = flying || !(effect.Shot.Hit || effect.Grounded) ? -1 : (age - effect.Flight) / PpcBurstSeconds;
        var live = t is >= 0 and < 1;
        if (live) _audio.Landed(SoundKey(effect, 0), Cue.PpcBurst, head);
        Sphere(meshes[4], live ? .8f * (1 - t) : 0, PpcBurstRadius * (.4f + .6f * Mathf.Sqrt(Math.Max(t, 0))), head);
        var flash = t / .3f;
        Sphere(meshes[5], live && flash < 1 ? 1 - flash : 0, PpcBurstRadius * .5f * Mathf.Sqrt(Math.Clamp(flash, 0, 1)), head);
        var arcCount = PpcRadialArcs + effect.SplashLocations.Length;
        var bucket = (int)(Math.Max(age - effect.Flight, 0) / PpcArcFlicker);
        for (var arc = 0; arc < arcCount; arc++)
        {
            var random = new Random(unchecked((int)effect.Shot.Sequence * 7919 + bucket * 104729 + arc * 31));
            float Next() => (float)random.NextDouble() * 2 - 1;
            var splash = arc >= PpcRadialArcs;
            var end = splash ? _models[effect.Shot.TargetId].LocationCenter(effect.SplashLocations[arc - PpcRadialArcs])
                : head + new Vector3(Next(), Next(), Next()).Normalized() * PpcBurstRadius * (1.1f + .6f * (float)random.NextDouble());
            var alpha = live ? (1 - t) * (.5f + .5f * (float)random.NextDouble()) : 0;
            var jitter = head.DistanceTo(end) * .18f;
            var previous = head;
            for (var segment = 0; segment < PpcArcSegments; segment++)
            {
                var mesh = meshes[6 + arc * PpcArcSegments + segment];
                var next = segment == PpcArcSegments - 1 ? end
                    : head.Lerp(end, (segment + 1f) / PpcArcSegments) + new Vector3(Next(), Next(), Next()) * jitter;
                Set(mesh, previous.DistanceSquaredTo(next) > 1e-6f ? alpha : 0);
                if (mesh.Visible) mesh.GlobalTransform = Span(previous, next, PpcArcRadius);
                previous = next;
            }
        }
    }
    internal IEnumerable<(CombatShot Shot, Vector3 Bolt, bool BeamVisible, bool Flying, bool Bursting, int Arcs)> Ppcs() =>
        _effects.Where(effect => effect.Ppc).Select(effect => (effect.Shot, ShellPoint(effect, Age(effect)), effect.PpcMeshes[0].Visible,
            effect.PpcMeshes[2].Visible, effect.PpcMeshes[4].Visible,
            Enumerable.Range(0, (effect.PpcMeshes.Length - 6) / PpcArcSegments)
                .Count(arc => effect.PpcMeshes.Skip(6 + arc * PpcArcSegments).Take(PpcArcSegments).Any(mesh => mesh.Visible))));
    internal static Transform3D Bullet(Vector3 center, Vector3 direction, float radius)
    {
        var across = direction.Cross(Math.Abs(direction.Y) > .9f ? Vector3.Right : Vector3.Up).Normalized();
        return new Transform3D(new Basis(across * radius * 2, direction * radius * BulletLength, direction.Cross(across).Normalized() * radius * 2), center);
    }
    internal IEnumerable<(CombatShot Shot, Transform3D Transform)> Bullets() =>
        _effects.Where(effect => effect.Slug is { Visible: true }).Select(effect => (effect.Shot, effect.Slug!.GlobalTransform));
    // Every location an attack destroys on a visible mech explodes, whatever the weapon.
    private void Destroy(CombatShot shot)
    {
        if (Simulation!.Unit(shot.TargetId).Side != CombatSide.Friendly && !Simulation.Detected(CombatSide.Friendly, shot.TargetId)) return;
        var wrecked = shot.TargetStatus == CombatStatus.Destroyed;
        if (wrecked) _audio.Play(Cue.MechDestroyed, _models[shot.TargetId].GlobalPosition);
        foreach (var part in shot.DamageApplied.Where(item => item.Destroyed))
        {
            if (!wrecked) _audio.Play(Cue.LocationDestroyed, _models[shot.TargetId].LocationCenter(part.Location));
            var random = new Random(unchecked((int)shot.Sequence * 7919 + (int)part.Location * 104729 + 31));
            var scatter = Enumerable.Range(0, DestructionDebris).Select(_ =>
            {
                var direction = new Vector3((float)random.NextDouble() * 2 - 1, (float)random.NextDouble() * .8f + .2f, (float)random.NextDouble() * 2 - 1).Normalized();
                return direction * (1.2f + .6f * (float)random.NextDouble());
            }).ToArray();
            _destructions.Add(new Destruction(shot.TargetId, part.Location, Simulation.Clock, scatter)
            {
                Core = Blob(Colors.White), Fireball = Blob(BlastColor), Bloom = Blob(BloomColor),
                Debris = scatter.Select(_ => Blob(FlameYellow)).ToArray()
            });
        }
    }
    private float Age(Destruction destruction) => (float)((Simulation?.Clock ?? destruction.Start) - destruction.Start);
    internal IEnumerable<(string TargetId, MechLocation Location, Vector3 Position, bool Visible)> Destructions() =>
        _destructions.Select(item => (item.TargetId, item.Location, _models[item.TargetId].LocationCenter(item.Location), item.Fireball.Visible));
    private void UpdateDestruction(Destruction destruction)
    {
        var t = Age(destruction) / DestructionSeconds;
        var at = _models[destruction.TargetId].LocationCenter(destruction.Location);
        static void Set(MeshInstance3D mesh, float alpha, float radius, Vector3 at)
        {
            mesh.Visible = alpha > 0 && radius > 0;
            var material = (StandardMaterial3D)mesh.MaterialOverride;
            material.AlbedoColor = new Color(material.AlbedoColor, alpha);
            if (mesh.Visible) mesh.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * radius), at);
        }
        var live = t is >= 0 and < 1;
        // A white flash, a swelling orange fireball, a slower dark-red bloom and yellow debris flung outward.
        var core = t / .25f;
        Set(destruction.Core, core < 1 && live ? 1 - core : 0, DestructionRadius * .5f * Mathf.Sqrt(Math.Clamp(core, 0, 1)), at);
        Set(destruction.Fireball, live ? 1 - t * t : 0, DestructionRadius * (.3f + .7f * Mathf.Sqrt(Math.Max(t, 0))), at);
        Set(destruction.Bloom, live ? .6f * (1 - t) : 0, DestructionRadius * (.5f + .7f * Mathf.Sqrt(Math.Max(t, 0))), at);
        for (var i = 0; i < destruction.Debris.Length; i++)
        {
            var reach = DestructionRadius * (1 - (1 - t) * (1 - t));
            Set(destruction.Debris[i], live ? 1 - t : 0, DestructionRadius * .12f * (1 - .5f * t), at + destruction.Scatter[i] * reach);
        }
    }
    private void RemoveDestruction(int index)
    {
        foreach (var mesh in _destructions[index].Meshes) mesh.QueueFree();
        _destructions.RemoveAt(index);
    }
    private void LaunchSalvo(ShotEffect effect, WeaponSpec weapon)
    {
        var shot = effect.Shot; var flight = (float)shot.FlightSeconds;
        var ripple = Math.Min(MissileRipple, flight * .4f);
        // Visual randomness is seeded by the discharge and never touches the simulation's draws.
        var random = new Random(unchecked((int)shot.Sequence * 7919 + 17));
        float Between(float low, float high) => low + (float)random.NextDouble() * (high - low);
        var attacker = _models[shot.AttackerId]; var target = _models[shot.TargetId];
        var from = effect.Muzzle?.GlobalPosition ?? attacker.LocationCenter(effect.Mount);
        var aim = target.LocationCenter(shot.Location);
        var reach = new Vector2(aim.X - from.X, aim.Z - from.Z).Length();
        // SRMs fly flat; LRMs loft, and an indirect salvo arcs over whatever blocks the shooter's sight.
        effect.Loft = CombatRules.IsSrm(weapon.Kind) ? 0
            : shot.Indirect ? Math.Max(.35f * reach, Math.Min(reach, Clearance(from, aim))) : .15f * reach;
        var salvo = new List<MissileFlight>();
        for (var i = 0; i < shot.Missiles.Count; i++)
        {
            var missile = shot.Missiles[i];
            var tube = i == 0 ? effect.Muzzle : attacker.NextFiringMarker(weapon.Id);
            var delay = shot.Missiles.Count == 1 ? 0 : ripple * i / (shot.Missiles.Count - 1);
            var waves = new[] { Between(1.5f, 4), Between(1.5f, 4), Between(1.5f, 4), Between(1.5f, 4),
                Between(0, Mathf.Tau), Between(0, Mathf.Tau), Between(0, Mathf.Tau), Between(0, Mathf.Tau) };
            var created = new MissileFlight(missile, tube, delay, flight, MissileWobble * Between(.5f, 1), waves)
            { Launch = tube?.GlobalPosition ?? from };
            if (!missile.Hit)
            {
                // A miss comes down beside and beyond its rolled location and bursts on the ground.
                var struck = target.LocationCenter(missile.Location);
                var direction = new Vector3(struck.X - created.Launch.X, 0, struck.Z - created.Launch.Z).Normalized();
                var side = new Vector3(-direction.Z, 0, direction.X) * (random.Next(2) == 0 ? 1 : -1);
                var ground = struck + (side * Between(15, 37.5f) + direction * Between(15, 45)) * CombatRules.BodyScale;
                created.MissEnd = new Vector3(ground.X, Simulation!.Terrain.HeightAt(new Vector2(ground.X, ground.Z)), ground.Z);
                var span = new Vector2(struck.X - created.Launch.X, struck.Z - created.Launch.Z).Length();
                var missReach = new Vector2(created.MissEnd.X - created.Launch.X, created.MissEnd.Z - created.Launch.Z).Length();
                // A miss keeps the rack's motion out to its ground point.
                created.Arrival = CombatRules.IsSrm(weapon.Kind) ? flight + (float)(CombatRules.SrmFlightSeconds(missReach) - CombatRules.SrmFlightSeconds(span))
                    : span < 1e-3f ? flight : flight * missReach / span;
                created.Arrival = Math.Max(created.Arrival, delay + .05f);
            }
            var window = created.Arrival - delay;
            created.LaunchShare = CombatRules.IsSrm(weapon.Kind) ? (float)(2 * CombatRules.SrmLaunchSpeed / (CombatRules.SrmAcceleration * window)) : LrmLaunchShare;
            created.Glow = Blob(MissileGlow); created.Flash = Blob(ShellColor.Lerp(Colors.White, .5f)); created.Blast = Blob(BlastColor);
            created.Trail = Beam(Colors.White, FlameMesh); created.Trail.Visible = false;
            ((StandardMaterial3D)created.Trail.MaterialOverride).VertexColorUseAsAlbedo = true;
            salvo.Add(created);
        }
        effect.Salvo = salvo;
    }
    // An indirect arc peaks high enough to pass blocking hills, rocks and buildings with room to spare.
    private float Clearance(Vector3 from, Vector3 to)
    {
        var terrain = Simulation!.Terrain; var peak = 0f;
        for (var i = 1; i < 20; i++)
        {
            var t = i / 20f; var point = from.Lerp(to, t); var ground = new Vector2(point.X, point.Z);
            var height = terrain.SolidTop(ground);
            peak = Math.Max(peak, (height + 90 - point.Y) / (4 * t * (1 - t)));
        }
        return peak;
    }
    private static float Smooth(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Skitter strength over a flight: building after launch, strongest mid-flight, gone over the last fifth.</summary>
    internal static float WobbleEnvelope(float progress) => Smooth(progress / .25f) * (1 - Smooth((progress - .8f) / .2f));
    /// <summary>
    /// Fraction of the path covered after a fraction of the flight under steady acceleration.
    /// launchShare is twice the launch speed over the speed gained in flight; the missile always speeds up.
    /// </summary>
    internal static float MissileProgress(float time, float launchShare)
    { time = Math.Clamp(time, 0, 1); return (launchShare * time + time * time) / (launchShare + 1); }
    private static float Progress(MissileFlight missile, float age) => MissileProgress(
        (age - missile.Delay) / Math.Max(1e-3f, missile.Arrival - missile.Delay), missile.LaunchShare);
    // The lofted course to the live struck location (or the miss point), and the skittering point on it.
    private (Vector3 Course, Vector3 Position) MissilePoint(ShotEffect effect, MissileFlight missile, float age)
    {
        var u = Progress(missile, age);
        var end = missile.Missile.Hit ? _models[effect.Shot.TargetId].LocationCenter(missile.Missile.Location) : missile.MissEnd;
        var course = missile.Launch.Lerp(end, u) + Vector3.Up * effect.Loft * 4 * u * (1 - u);
        var heading = new Vector3(end.X - missile.Launch.X, 0, end.Z - missile.Launch.Z);
        var side = heading.LengthSquared() < 1e-6f ? Vector3.Right : new Vector3(-heading.Z, 0, heading.X).Normalized();
        var w = missile.Waves;
        float Wave(int a, int b) => (Mathf.Sin(Mathf.Tau * w[a] * u + w[a + 4]) + Mathf.Sin(Mathf.Tau * w[b] * u + w[b + 4])) / 2;
        // Each axis stays within amplitude / √2, so the combined offset stays inside the envelope.
        var scale = missile.Amplitude * WobbleEnvelope(u) / Mathf.Sqrt2;
        return (course, course + (side * Wave(0, 1) + Vector3.Up * Wave(2, 3)) * scale);
    }
    internal IEnumerable<(CombatShot Shot, CombatMissile Missile, Vector3 Position, Vector3 Course, Vector3 End, float Progress, bool Flying, bool Exploding, float Loft)> Missiles() =>
        _effects.Where(effect => effect.Salvo is not null).SelectMany(effect => effect.Salvo!.Select(missile =>
        {
            var age = Age(effect); var (course, position) = MissilePoint(effect, missile, age);
            var end = missile.Missile.Hit ? _models[effect.Shot.TargetId].LocationCenter(missile.Missile.Location) : missile.MissEnd;
            return (effect.Shot, missile.Missile, position, course, end, Progress(missile, age), missile.Glow.Visible, missile.Blast.Visible, effect.Loft);
        }));
    private void UpdateSalvo(ShotEffect effect)
    {
        if (effect.Salvo is not { } salvo) return;
        var age = Age(effect);
        static void Set(MeshInstance3D mesh, float alpha, float maximum = 1)
        {
            mesh.Visible = alpha > 0;
            var material = (StandardMaterial3D)mesh.MaterialOverride;
            material.AlbedoColor = new Color(material.AlbedoColor, alpha * maximum);
        }
        var missileIndex = -1;
        foreach (var missile in salvo)
        {
            missileIndex++;
            // Until it leaves, a missile waits in its tube on the moving shooter.
            if (age <= missile.Delay && missile.Tube is { } tube) missile.Launch = tube.GlobalPosition;
            var launched = age >= missile.Delay; var flying = launched && age < missile.Arrival;
            var flash = launched ? Math.Clamp(1 - (age - missile.Delay) / MuzzleFlash, 0, 1) : 0;
            Set(missile.Flash, flash);
            if (flash > 0) missile.Flash.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * 2.25f * CombatRules.BodyScale), missile.Launch);
            var head = MissilePoint(effect, missile, age).Position;
            Set(missile.Glow, flying ? 1 : 0);
            if (flying) missile.Glow.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * 1.05f * CombatRules.BodyScale), head);
            // A short flame trail follows the skittering path back toward the launcher.
            var tail = MissilePoint(effect, missile, Math.Max(missile.Delay, age - MissileTrailSeconds)).Position;
            var axis = head - tail;
            Set(missile.Trail, flying && axis.LengthSquared() > 1e-6f ? 1 : 0);
            if (missile.Trail.Visible)
            {
                var across = axis.Cross(Math.Abs(axis.Normalized().Y) > .9f ? Vector3.Right : Vector3.Up).Normalized();
                missile.Trail.GlobalTransform = new Transform3D(new Basis(across * .75f * CombatRules.BodyScale, axis, axis.Cross(across).Normalized() * .75f * CombatRules.BodyScale), (head + tail) / 2);
            }
            var blast = flying || !launched ? -1 : (age - missile.Arrival) / MissileBlastSeconds;
            if (blast is >= 0 and < 1)
                _audio.Landed(SoundKey(effect, 1 + missileIndex), Cue.MissileExplosion, head, CombatAudio.Caliber(effect.Weapon?.Kind ?? WeaponKind.LRM10) * 1.15f);
            Set(missile.Blast, blast is >= 0 and < 1 ? 1 - blast * blast : 0);
            if (missile.Blast.Visible)
                missile.Blast.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * MissileBlastRadius * (.35f + .65f * Mathf.Sqrt(blast))), head);
        }
    }
    private void LoadBurst(ShotEffect effect)
    {
        // Visual randomness is seeded by the discharge and never touches the simulation's draws.
        var random = new Random(unchecked((int)effect.Shot.Sequence * 7919 + 29));
        float Spread() => ((float)random.NextDouble() * 2 - 1) * TracerScatter;
        effect.Rounds = Enumerable.Range(0, TracerRounds).Select(i =>
        {
            var round = new TracerRound(i * (float)CombatRules.MachineGunBurstSeconds / TracerRounds,
                random.Next(2) == 0 ? TracerYellow : TracerOrange, new Vector3(Spread(), Spread(), Spread()));
            round.Streak = Beam(round.Color); round.Streak.Visible = false; round.Spark = Blob(SparkColor);
            return round;
        }).ToArray();
        effect.Flash = Blob(TracerYellow.Lerp(Colors.White, .5f));
    }
    // Each round leaves the muzzle where it is when fired. A hit flies to the live struck location with the discharge's flight time;
    // a miss sprays past its miss point to the ground, or fades 300 metres beyond maximum range.
    private void LaunchRound(ShotEffect effect, TracerRound round)
    {
        var (from, to, _) = ShotPath(effect);
        round.Launched = true; round.Launch = from;
        _audio.Play(Cue.FireMachineGun, from);
        if (effect.Shot.Hit) { round.Flight = (float)effect.Shot.FlightSeconds; return; }
        to += round.Scatter * 3;
        var direction = (to - from).Normalized();
        var reach = CombatRules.MaximumRangeMetres(effect.Weapon!.Maximum) + 300;
        var ground = Simulation!.Terrain.RayDistance(to, direction, Math.Max(0, reach - from.DistanceTo(to)));
        round.Grounded = ground is not null;
        round.MissEnd = ground is { } distance ? to + direction * distance : from + direction * reach;
        round.Flight = from.DistanceTo(round.MissEnd) / CombatRules.BulletSpeed;
    }
    // A shooter destroyed, shut down or stripped of the weapon stops a burst or stream; what is already in the air flies on.
    private void CheckCutOff(ShotEffect effect, float age)
    {
        var attacker = Simulation!.Unit(effect.Shot.AttackerId);
        if (effect.CutOff is null && (attacker.Status is CombatStatus.Destroyed or CombatStatus.Shutdown
            || !attacker.WeaponIntact(attacker.Weapons.Single(weapon => weapon.Spec.Id == effect.Shot.WeaponId))))
            effect.CutOff = age;
    }
    private void FireRounds(ShotEffect effect)
    {
        if (effect.Rounds is not { } rounds) return;
        var age = Age(effect);
        CheckCutOff(effect, age);
        foreach (var round in rounds)
            if (!round.Launched && age >= round.Fired && round.Fired < (effect.CutOff ?? float.MaxValue)) LaunchRound(effect, round);
    }
    private void UpdateBurst(ShotEffect effect)
    {
        if (effect.Rounds is not { } rounds) return;
        var age = Age(effect);
        static void Set(MeshInstance3D mesh, float alpha)
        {
            mesh.Visible = alpha > 0;
            var material = (StandardMaterial3D)mesh.MaterialOverride;
            material.AlbedoColor = new Color(material.AlbedoColor, alpha);
        }
        var lastFired = -1f; var roundIndex = -1;
        foreach (var round in rounds)
        {
            roundIndex++;
            if (!round.Launched) { Set(round.Streak, 0); Set(round.Spark, 0); continue; }
            lastFired = round.Fired;
            round.End = effect.Shot.Hit ? _models[effect.Shot.TargetId].LocationCenter(effect.Shot.Location) + round.Scatter : round.MissEnd;
            var flown = age - round.Fired;
            round.Head = round.Flight <= 0 ? round.End : round.Launch.Lerp(round.End, Math.Clamp(flown / round.Flight, 0, 1));
            // The streak trails its head back toward the muzzle, never past it.
            var direction = (round.End - round.Launch).Normalized();
            var tail = round.Head - direction * Math.Min(TracerLength, round.Head.DistanceTo(round.Launch));
            var flying = flown < round.Flight;
            var fade = flying ? 1 : effect.Shot.Hit || round.Grounded ? 0 : Math.Clamp(1 - (flown - round.Flight) / ShellFade, 0, 1);
            Set(round.Streak, tail.DistanceSquaredTo(round.Head) > 1e-6f ? fade : 0);
            if (round.Streak.Visible) round.Streak.GlobalTransform = Span(tail, round.Head, TracerRadius);
            var spark = effect.Shot.Hit && !flying ? (flown - round.Flight) / SparkSeconds : -1;
            if (!flying && (effect.Shot.Hit || round.Grounded))
                _audio.Landed(SoundKey(effect, 64 + roundIndex), effect.Shot.Hit ? Cue.BulletHit : Cue.ImpactGround, round.End);
            Set(round.Spark, spark is >= 0 and < 1 ? 1 - spark : 0);
            if (round.Spark.Visible) round.Spark.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * SparkRadius), round.End);
        }
        // The muzzle re-flashes with every round.
        var flash = lastFired < 0 ? 0 : Math.Clamp(1 - (age - lastFired) / TracerFlashSeconds, 0, 1);
        Set(effect.Flash!, flash);
        if (flash > 0) effect.Flash!.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * TracerFlashRadius),
            effect.Muzzle?.GlobalPosition ?? _models[effect.Shot.AttackerId].LocationCenter(effect.Mount));
    }
    private void LoadFlames(ShotEffect effect)
    {
        // Visual randomness is seeded by the discharge and never touches the simulation's draws.
        var random = new Random(unchecked((int)effect.Shot.Sequence * 7919 + 43));
        float Spread() => (float)random.NextDouble() * 2 - 1;
        effect.Flames = Enumerable.Range(0, FlamePuffs).Select(i =>
        {
            // Emission times jitter a little so the puffs don't line up evenly along the stream.
            var fired = i == 0 ? 0 : (i + .4f * Spread()) * FlameEmitSeconds / FlamePuffs;
            var puff = new FlamePuff(fired, new Vector3(Spread(), Spread(), Spread()) * FlameScatter,
                (float)random.NextDouble() * Mathf.Tau, .7f + .6f * (float)random.NextDouble())
            { Drift = new Vector3(Spread(), Spread() * .6f + .4f, Spread()) };
            puff.Fire = Puff(FlameShader); puff.Smoke = Puff(SmokeShader);
            return puff;
        }).ToArray();
        effect.Flash = Blob(FlameYellow);
    }
    private MeshInstance3D Puff(Shader shader)
    {
        var puff = new MeshInstance3D
        {
            Mesh = BlastMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false,
            MaterialOverride = new ShaderMaterial { Shader = shader }
        };
        _world.AddChild(puff);
        return puff;
    }
    /// <summary>A flame or smoke puff's color, alpha included.</summary>
    internal static Color FlamePuffTint(MeshInstance3D puff) => (Color)((ShaderMaterial)puff.MaterialOverride).GetShaderParameter("albedo");
    // Each puff leaves the muzzle where it is when emitted. A hit flies to the live struck location; a miss fans out past its
    // miss point and splashes where it meets the ground, or burns out beyond maximum range.
    private void EmitFlames(ShotEffect effect)
    {
        if (effect.Flames is not { } flames) return;
        var age = Age(effect);
        CheckCutOff(effect, age);
        foreach (var puff in flames)
        {
            if (puff.Launched || age < puff.Fired || puff.Fired >= (effect.CutOff ?? float.MaxValue)) continue;
            var (from, to, _) = ShotPath(effect);
            puff.Launched = true; puff.Launch = from;
            if (effect.Shot.Hit) continue;
            to += puff.Scatter * 2;
            var direction = (to - from).Normalized();
            var reach = CombatRules.MaximumRangeMetres(effect.Weapon!.Maximum) * FlameMissReach;
            var ground = Simulation!.Terrain.RayDistance(from, direction, Math.Max(reach, from.DistanceTo(to)));
            puff.Grounded = ground is not null;
            puff.MissEnd = from + direction * (ground ?? Math.Max(reach, from.DistanceTo(to)));
        }
    }
    /// <summary>Share of a puff's path covered after a share of its flight: it leaves fast and slows as it billows.</summary>
    internal static float FlameProgress(float time) { time = Math.Clamp(time, 0, 1); return time * (1.5f - .5f * time); }
    private void UpdateFlames(ShotEffect effect)
    {
        if (effect.Flames is not { } flames) return;
        var age = Age(effect);
        static void Set(MeshInstance3D mesh, Color color, float alpha, float phase = 0)
        {
            mesh.Visible = alpha > 0;
            if (mesh.MaterialOverride is StandardMaterial3D standard) { standard.AlbedoColor = new Color(color, alpha); return; }
            var material = (ShaderMaterial)mesh.MaterialOverride;
            material.SetShaderParameter("albedo", new Color(color, alpha)); material.SetShaderParameter("phase", phase);
        }
        var emitting = false;
        foreach (var puff in flames)
        {
            if (!puff.Launched) { Set(puff.Fire, FlameHot, 0); Set(puff.Smoke, FlameSmokeColor, 0); continue; }
            var flown = age - puff.Fired;
            emitting |= flown < MuzzleFlash;
            puff.End = effect.Shot.Hit ? _models[effect.Shot.TargetId].LocationCenter(effect.Shot.Location) + puff.Scatter : puff.MissEnd;
            var time = Math.Clamp(flown / FlameFlightSeconds, 0, 1);
            var path = puff.End - puff.Launch;
            var direction = path.LengthSquared() > 1e-6f ? path.Normalized() : Vector3.Up;
            // The stream fans out from a tight jet, bows up like a hose's and flickers from side to side along the way.
            var progress = FlameProgress(time);
            var across = direction.Cross(Math.Abs(direction.Y) > .9f ? Vector3.Right : Vector3.Up).Normalized();
            var flicker = across * Mathf.Sin(puff.Spin + flown * 40) * FlameScatter * .35f * Mathf.Sin(Mathf.Pi * time);
            var bow = Vector3.Up * path.Length() * FlameArc * 4 * progress * (1 - progress);
            var billow = puff.Drift * FlameTurbulence * Mathf.Pow(time, 1.5f);
            puff.Position = puff.Launch.Lerp(puff.End, progress) + bow + flicker + billow;
            float radius, alpha; Color color;
            var splash = (flown - FlameFlightSeconds) / FlameSplashSeconds;
            if (time < 1)
            {
                radius = Mathf.Lerp(FlameMuzzleRadius, FlameLandRadius, Mathf.Sqrt(time)) * puff.Size;
                color = FlamePuffColor(time); alpha = time < .7f ? 1 : 1 - (time - .7f) / .3f * .25f;
            }
            else if (effect.Shot.Hit || puff.Grounded)
            {
                // Landing fire splashes out over the struck location or the ground and dies away.
                radius = Mathf.Lerp(FlameLandRadius, FlameSplashRadius, Mathf.Sqrt(Math.Clamp(splash, 0, 1))) * puff.Size;
                color = FlameRed; alpha = splash < 1 ? .75f * (1 - splash) : 0;
            }
            else { radius = FlameLandRadius * puff.Size; color = FlameRed; alpha = splash < 1 ? .75f * (1 - splash) * (1 - splash) : 0; }
            Set(puff.Fire, color, alpha * Mathf.Lerp(1, FlameStrength, Math.Min(time * 2, 1)), puff.Spin + flown * 6);
            if (puff.Fire.Visible)
            {
                // In flight a puff stretches along its course far enough to overlap the next, so the stream reads unbroken.
                var speed = (1.5f - time) * path.Length() / FlameFlightSeconds;
                var length = time < 1 ? Math.Max(radius * FlameStretch, .65f * speed * FlameEmitSeconds / FlamePuffs) : radius;
                var depth = direction.Cross(across).Normalized();
                puff.Fire.GlobalTransform = new Transform3D(new Basis(across * radius, direction * length, depth * radius), puff.Position);
            }
            // Smoke rises off the cooling flame over the second half of its flight and the splash.
            var smoke = Math.Clamp((flown / (FlameFlightSeconds + FlameSplashSeconds) - .5f) * 2, 0, 1);
            Set(puff.Smoke, FlameSmokeColor, smoke > 0 && smoke < 1 ? .35f * Mathf.Sin(Mathf.Pi * smoke) : 0, puff.Spin * 3 + flown * 3);
            if (puff.Smoke.Visible)
                puff.Smoke.GlobalTransform = new Transform3D(Basis.Identity.Scaled(Vector3.One * radius * 1.2f),
                    puff.Position + Vector3.Up * radius * (.4f + smoke));
        }
        // The nozzle glows and flickers while the stream pours out.
        var at = effect.Muzzle?.GlobalPosition ?? _models[effect.Shot.AttackerId].LocationCenter(effect.Mount);
        Set(effect.Flash!, FlameYellow, emitting ? .8f + .2f * Mathf.Sin(age * 60) : 0);
        if (effect.Flash!.Visible) effect.Flash.GlobalTransform = new Transform3D(
            Basis.Identity.Scaled(Vector3.One * FlameGlowRadius * (.85f + .15f * Mathf.Sin(age * 47))), at);
    }
    internal IEnumerable<(CombatShot Shot, float Fired, bool Launched, Vector3 Position, Vector3 End, MeshInstance3D Fire, MeshInstance3D Smoke)> Flames() =>
        _effects.Where(effect => effect.Flames is not null).SelectMany(effect => effect.Flames!.Select(puff =>
            (effect.Shot, puff.Fired, puff.Launched, puff.Position, puff.End, puff.Fire, puff.Smoke)));
    internal bool NozzleGlowing(CombatShot shot) => _effects.Any(effect => effect.Shot == shot && effect.Flames is not null && effect.Flash!.Visible);
    internal IEnumerable<(CombatShot Shot, float Fired, Color Color, bool Launched, Vector3 Head, Vector3 End, MeshInstance3D Streak, bool Sparking)> Tracers() =>
        _effects.Where(effect => effect.Rounds is not null).SelectMany(effect => effect.Rounds!.Select(round =>
            (effect.Shot, round.Fired, round.Color, round.Launched, round.Head, round.End, round.Streak, round.Spark.Visible)));
    internal bool MuzzleFlashing(CombatShot shot) => _effects.Any(effect => effect.Shot == shot && effect.Rounds is not null && effect.Flash!.Visible);
    private void RemoveEffect(int index)
    {
        var effect = _effects[index];
        effect.Halo?.QueueFree(); effect.Core?.QueueFree(); effect.TailHalo?.QueueFree(); effect.TailCore?.QueueFree();
        if (effect.Scorch is { } scorch) scorch.Released = Simulation?.Clock ?? 0;
        effect.Slug?.QueueFree(); effect.Flash?.QueueFree(); effect.Blast?.QueueFree(); effect.Burst?.QueueFree();
        foreach (var mesh in effect.PpcMeshes) mesh.QueueFree();
        foreach (var missile in effect.Salvo ?? [])
        { missile.Glow.QueueFree(); missile.Trail.QueueFree(); missile.Flash.QueueFree(); missile.Blast.QueueFree(); }
        foreach (var round in effect.Rounds ?? []) { round.Streak.QueueFree(); round.Spark.QueueFree(); }
        foreach (var puff in effect.Flames ?? []) { puff.Fire.QueueFree(); puff.Smoke.QueueFree(); }
        _effects.RemoveAt(index);
    }
    private float Age(ShotEffect effect) => (float)((Simulation?.Clock ?? effect.Start) - effect.Start);
    private void CreateMech(CombatUnit unit)
    {
        var model = MechModel.Create(unit.Spec, unit.Side, lance: unit.Lance, hullOutline: false);
        _world.AddChild(model); _models[unit.Id] = model;
        AddOutline(unit, model);
    }
    private void SyncModels(float animationDelta = 0)
    {
        if (Simulation is null) return;
        _pickBounds.Clear();
        SyncDropships();
        foreach (var unit in Simulation.Units)
        {
            var model = _models[unit.Id];
            model.Visible = Shown(unit);
            if (PlaceCarried(unit, model, animationDelta)) continue;
            // A mech out of the fight loses its outline.
            model.SetSilhouetteEnabled(!unit.Defeated);
            var ground = World(unit.Position, Simulation.Terrain.HeightAt(unit.Position) + unit.Altitude);
            var yaw = Mathf.Atan2(-unit.Facing.X, -unit.Facing.Y);
            model.SetCondition(unit.Intact);
            model.SetTorsoTwist(unit.TorsoTwist);
            var destroyed = unit.Status == CombatStatus.Destroyed;
            var rising = false;
            // A destroyed mech lies on its back; a destroyed vehicle settles askew where it stopped.
            model.Position = ground; model.Rotation = new Vector3(destroyed && !unit.Spec.IsVehicle ? Mathf.Pi / 2 : 0, yaw, destroyed && unit.Spec.IsVehicle ? .1f : 0);
            if (unit.Prone)
            {
                // Knocked down: topple forward about the feet, lie face down, then get up through the rig. A mech destroyed
                // while down stays face down.
                var (fall, rise) = ProneMotion(unit, Simulation.Clock);
                rising = rise is not null;
                var posture = rise is { } progress ? model.AnimateStandUp(progress) : model.PoseProne(fall);
                model.Rotation = new Vector3(posture.Pitch, yaw, 0);
                model.Position = ground + new Basis(Vector3.Up, yaw) * posture.Offset * model.Scale.X;
            }
            else if (unit.JumpPhase is { } phase) model.AnimateJump(phase);
            else
            {
                model.AnimateLocomotion(animationDelta, unit.Active ? unit.CurrentSpeed : 0,
                    unit.WalkingSpeed, unit.RunningSpeed, unit.Active ? unit.AngularVelocity : 0);
                _audio.Steps(unit.Id, model, unit.Spec.Tonnage);
                if (unit.LandedAt is { } landed) model.AnimateLanding((float)(Simulation.Clock - landed));
                if (unit.Surrendered) model.PoseSurrender();
            }
            // A pilot ejecting fires a seat out of the head on a smoke trail; a surrender powers the mech down.
            if (unit.Ejected && _ejected.Add(unit.Id) && model.Visible && !unit.Spec.IsVehicle && unit.Intact(MechLocation.Head))
            { AddEjection(model.GlobalPosition + Vector3.Up * model.Height); _audio.Play(Cue.Ejection, model.GlobalPosition); }
            if (unit.Surrendered && _surrendered.Add(unit.Id) && model.Visible) _audio.Play(Cue.Surrender, model.GlobalPosition);
            model.SetJetting(unit.JumpPhase is { } flight ? MechModel.JetStrength(flight) : 0, Simulation.Clock, unit.WorkingJumpJets);
            _audio.Jets(unit.Id, model, unit.JumpPhase is not null);
            if (unit.Spec.Vehicle is { } vehicle)
                _audio.Engine(unit.Id, model, vehicle.Motive, unit.Spec.Tonnage, unit.Active,
                    unit.CurrentSpeed / Math.Max(1, CombatRules.MovementSpeed(unit.Spec, MovementMode.Run)), animationDelta);
            // Dust kicks up where a jump leaves the ground and where it lands.
            if (unit.Airborne != _airborne.Contains(unit.Id))
            {
                if (unit.Airborne) { _airborne.Add(unit.Id); AddDust(unit.JumpFrom, model.Scale.X); }
                else { _airborne.Remove(unit.Id); AddDust(unit.Position, model.Scale.X); }
            }
            // Dust rises where a knocked-down mech hits the ground.
            var down = unit.Prone && unit.FellAt is { } fell && Simulation.Clock - fell >= FallSeconds;
            var thudded = false;
            if (down != _fallen.Contains(unit.Id))
            {
                if (down) { _fallen.Add(unit.Id); AddDust(unit.Position, model.Scale.X); thudded = true; }
                else _fallen.Remove(unit.Id);
            }
            _audio.Prone(unit.Id, model, thudded, rising);
            if (model.Visible && model.PickBounds() is { } bounds) _pickBounds[unit.Id] = bounds.Grow(.08f);
        }
    }
    private readonly HashSet<string> _airborne = [];
    private readonly HashSet<string> _fallen = [];
    /// <summary>A knocked-down mech topples over this long, and gets up over the last of its stand-up time.</summary>
    internal const float FallSeconds = .6f, RiseSeconds = 2f;
    /// <summary>A prone mech's fall progress 0–1, eased in like gravity, and its stand-up progress 0–1 once it starts rising
    /// (null while it lies still, and always for a disabled mech).</summary>
    internal static (float Fall, float? Rise) ProneMotion(CombatUnit unit, double clock)
    {
        if (!unit.Prone || unit.FellAt is not { } fell) return (0, null);
        var falling = Math.Clamp((float)(clock - fell) / FallSeconds, 0, 1);
        var rise = Math.Min(RiseSeconds, (float)unit.Warrior.Piloting);
        if (unit.Defeated || rise <= 0 || unit.StandUpRemaining >= rise || falling < 1) return (falling * falling, null);
        return (1, 1 - (float)unit.StandUpRemaining / rise);
    }
    private readonly List<(MeshInstance3D Mesh, double Start, float Size, Color Color)> _dust = [];
    private const float DustSeconds = 1.4f;
    private static readonly Color DustColor = new("b8a682");
    /// <summary>A puff swelling and fading where something hit the ground: dust by default, or leaves <paramref name="lift"/> metres up.</summary>
    private void AddDust(Vector2 at, float size, Color? color = null, float lift = 0)
    {
        if (Simulation is null) return;
        var mesh = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 1, Height = 1, RadialSegments = 16, Rings = 6 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = World(at, Simulation.Terrain.HeightAt(at) + lift),
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(color ?? DustColor, .5f)
            }
        };
        _world.AddChild(mesh); _dust.Add((mesh, Simulation.Clock, size, color ?? DustColor));
        UpdateDust();
    }
    private readonly HashSet<string> _ejected = [], _surrendered = [];
    private sealed record EjectionSeat(MeshInstance3D Seat, Vector3 From, double Start, List<(MeshInstance3D Mesh, double Start)> Puffs);
    private readonly List<EjectionSeat> _seats = [];
    private const float SeatSeconds = 2.6f, SeatRise = 70 * CombatRules.BodyScale, PuffSeconds = 1.8f, PuffInterval = .05f;
    private void AddEjection(Vector3 from)
    {
        if (Simulation is null) return;
        var seat = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(1.6f, 2, 1.6f) * CombatRules.BodyScale }, Position = from,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("3d4644"), EmissionEnabled = true, Emission = new Color("ffb347"), EmissionEnergyMultiplier = .6f }
        };
        _world.AddChild(seat); _seats.Add(new(seat, from, Simulation.Clock, []));
        UpdateEjections();
    }
    /// <summary>The seat climbs, slowing, and leaves a trail of grey puffs that swell and fade; all of it follows simulation time.</summary>
    private void UpdateEjections()
    {
        for (var i = _seats.Count - 1; i >= 0; i--)
        {
            var seat = _seats[i]; var age = (float)((Simulation?.Clock ?? seat.Start) - seat.Start);
            for (var p = seat.Puffs.Count - 1; p >= 0; p--)
            {
                var (mesh, start) = seat.Puffs[p]; var t = (float)((Simulation?.Clock ?? start) - start) / PuffSeconds;
                if (t >= 1 || Simulation is null) { mesh.QueueFree(); seat.Puffs.RemoveAt(p); continue; }
                mesh.Scale = Vector3.One * (1 + 3 * Mathf.Sqrt(Math.Max(0, t))) * CombatRules.BodyScale;
                ((StandardMaterial3D)mesh.MaterialOverride).AlbedoColor = new Color("9a9a96", .55f * (1 - t));
            }
            if (Simulation is null || age >= SeatSeconds + PuffSeconds) { seat.Seat.QueueFree(); foreach (var puff in seat.Puffs) puff.Mesh.QueueFree(); _seats.RemoveAt(i); continue; }
            var flight = Math.Min(age, SeatSeconds) / SeatSeconds;
            seat.Seat.Visible = age < SeatSeconds;
            seat.Seat.Position = seat.From + new Vector3(flight * 6 * CombatRules.BodyScale, SeatRise * (1 - (1 - flight) * (1 - flight)), flight * 4 * CombatRules.BodyScale);
            // A new puff each interval while the seat climbs.
            if (age < SeatSeconds * .7f && (seat.Puffs.Count == 0 || Simulation.Clock - seat.Puffs[^1].Start >= PuffInterval))
            {
                var puff = new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 10, Rings = 5 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Position = seat.Seat.Position, MaterialOverride = new StandardMaterial3D
                    { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color("9a9a96", .55f) }
                };
                _world.AddChild(puff); seat.Puffs.Add((puff, Simulation.Clock));
            }
        }
    }
    /// <summary>Dust rings swell and fade with simulation time, so they freeze on pause.</summary>
    private void UpdateDust()
    {
        for (var i = _dust.Count - 1; i >= 0; i--)
        {
            var (mesh, start, size, color) = _dust[i]; var t = (float)((Simulation?.Clock ?? start) - start) / DustSeconds;
            if (t >= 1 || Simulation is null) { mesh.QueueFree(); _dust.RemoveAt(i); continue; }
            var radius = size * (.6f + 1.4f * Mathf.Sqrt(Math.Max(0, t)));
            mesh.Scale = new Vector3(radius, size * .35f * (1 - t * .5f), radius);
            ((StandardMaterial3D)mesh.MaterialOverride).AlbedoColor = new Color(color, .5f * (1 - t));
        }
    }
    public static Vector3 World(Vector2 point, float height = 0) => new(point.X, height, point.Y);
    public Vector2 ScreenPoint(Vector2 point, float height = 0) => Unproject(Ground(point, height));
    /// <summary>A world position in this control's local coordinates; the camera itself works in sub-viewport pixels.</summary>
    public Vector2 Unproject(Vector3 world) => Camera.UnprojectPosition(world) / _surface.Density;
    /// <summary>The ground under a screen point, or the arena's edge in its direction under the overhead camera.</summary>
    public Vector2 GroundPoint(Vector2 screen) => GroundUnder(screen) ?? FocusPoint;
    /// <summary>The ground under a screen point; null in the shoulder view's sky or beyond the arena.</summary>
    public Vector2? GroundUnder(Vector2 screen)
    {
        var from = Camera.ProjectRayOrigin(screen * _surface.Density); var direction = Camera.ProjectRayNormal(screen * _surface.Density);
        if (Simulation?.Terrain.RayDistance(from, direction, Camera.Far) is { } distance)
        {
            var hit = from + direction * distance;
            return CombatRules.Clamp(new Vector2(hit.X, hit.Z));
        }
        if (ShoulderMech is not null) return null;
        var point = from + direction * (-from.Y / direction.Y);
        return CombatRules.Clamp(new Vector2(point.X, point.Z));
    }
    public void CancelDrag()
    {
        SetHovered(null);
        _selecting = _panning = _rotating = _rightPressed = false;
        if (_rightDragging)
        {
            _rightDragging = false;
            Input.MouseMode = _previousMouseMode;
            GetViewport().WarpMouse(_rightCursorStart);
        }
        QueueRedraw();
    }
    private void WindowFocusExited() { _windowFocused = false; CancelDrag(); }
    private void WindowFocusEntered() => _windowFocused = true;
    public override void _ExitTree()
    {
        CancelDrag();
        GetWindow().FocusExited -= WindowFocusExited;
        GetWindow().FocusEntered -= WindowFocusEntered;
    }
    // A captured mouse is routed through _Input rather than relying on GUI hit testing.
    // Consume the whole gesture, including releases outside the battlefield.
    public override void _Input(InputEvent input)
    {
        if (!_rightPressed) return;
        if (!CommandsEnabled || !IsVisibleInTree() || !_windowFocused) { CancelDrag(); return; }
        if (input is InputEventMouseMotion motion)
        {
            if (_rightDragging && ShoulderMech is not null)
                Look(-motion.ScreenRelative.X * OrbitSensitivity, -motion.ScreenRelative.Y * OrbitSensitivity);
            else if (_rightDragging)
            {
                _yaw -= motion.ScreenRelative.X * OrbitSensitivity;
                _pitch = Math.Clamp(_pitch - motion.ScreenRelative.Y * OrbitSensitivity,
                    Mathf.DegToRad(15), Mathf.DegToRad(85));
                UpdateCamera();
            }
            else
            {
                _rightDisplacement += motion.ScreenRelative;
                if (_rightDisplacement.LengthSquared() > RightDragThreshold * RightDragThreshold)
                {
                    _rightDragging = true;
                    SetHovered(null);
                    _previousMouseMode = Input.MouseMode;
                    Input.MouseMode = Input.MouseModeEnum.Captured;
                    // Discard the threshold movement so capture never jumps the camera.
                }
            }
            GetViewport().SetInputAsHandled();
        }
        else if (input is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false } mouse)
        {
            var displacement = GetViewport().GetScreenTransform().BasisXform(mouse.Position - _rightCursorStart);
            var click = !_rightDragging && displacement.LengthSquared() <= RightDragThreshold * RightDragThreshold
                && GetGlobalRect().HasPoint(mouse.Position) && GetViewport().GuiGetHoveredControl() == this;
            CancelDrag();
            if (click)
            {
                var at = GetGlobalTransformWithCanvas().AffineInverse() * mouse.Position;
                var target = PickMech(at);
                MovementMode? mode = mouse.CtrlPressed ? MovementMode.Run : mouse.AltPressed ? MovementMode.Walk : null;
                // A click on the shoulder view's sky orders nothing, unless a mech stands against it.
                if ((GroundUnder(at) ?? target?.Position) is { } ground) CommandRequested?.Invoke(ground, target?.Id, mode, mouse.ShiftPressed);
            }
            GetViewport().SetInputAsHandled();
        }
        else if (input is InputEventMouseButton) GetViewport().SetInputAsHandled();
    }
    private void UpdateCamera()
    {
        if (ShoulderMech is not null) PlaceShoulderCamera();
        else
        {
            var horizontal = OrbitRadius * Mathf.Cos(_pitch);
            Camera.Position = _focus + new Vector3(Mathf.Sin(_yaw) * horizontal,
                OrbitRadius * Mathf.Sin(_pitch), Mathf.Cos(_yaw) * horizontal);
            Camera.LookAt(_focus);
        }
        QueueRedraw(); Listen();
        if (_maskViewport is not null) SyncOutline();
    }
    /// <summary>The ear is the camera itself in the shoulder view. Overhead it hangs above the ground focus, higher as the view zooms out.</summary>
    private void Listen() => _audio?.Listen(Camera.GlobalBasis,
        ShoulderMech is not null ? Camera.GlobalPosition : _focus + Vector3.Up * Camera.Size * .4f);
    /// <param name="subject">The mechs to frame in place of the selection.</param>
    public void ResetToSelection(IEnumerable<CombatUnit>? subject = null)
    {
        if (Simulation is null) return;
        LeaveShoulderView();
        CancelDrag(); SyncModels(); _glideTime = -1;
        var group = (subject ?? Simulation.Units.Where(unit => unit.Side == CombatSide.Friendly && Selection.Contains(unit.Id))).ToArray();
        if (group.Length == 0) group = Simulation.Units.Where(unit => unit.Side == CombatSide.Friendly).ToArray();
        if (group.Length == 0) return;
        var middle = new Vector2((group.Min(unit => unit.Position.X) + group.Max(unit => unit.Position.X)) / 2,
            (group.Min(unit => unit.Position.Y) + group.Max(unit => unit.Position.Y)) / 2);
        _yaw = 0; _pitch = DefaultPitch; Camera.Size = 1500; Frame(middle);
        // Fit the complete visible models, including hills and projecting weapons, in camera space, inside what no panel covers.
        var centre = ScreenPoint(middle); var available = (SafeArea.Size / 2 - Vector2.One * 24).Max(Vector2.One);
        var scale = 1f;
        foreach (var unit in group)
        {
            var model = _models[unit.Id];
            // A mech still aboard its DropShip is framed by where it will land.
            if (unit.Inbound || model.PickBounds() is not { } bounds) continue;
            for (var corner = 0; corner < 8; corner++)
            {
                var local = bounds.Position + new Vector3((corner & 1) == 0 ? 0 : bounds.Size.X,
                    (corner & 2) == 0 ? 0 : bounds.Size.Y, (corner & 4) == 0 ? 0 : bounds.Size.Z);
                var offset = (Unproject(model.GlobalTransform * local) - centre).Abs();
                scale = Math.Max(scale, Math.Max(offset.X / available.X, offset.Y / available.Y));
            }
        }
        Camera.Size = 1500 * scale; Frame(middle);
    }
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || Simulation is null) return;
        // The tactical view has one global focus, so the camera keys work whatever was last clicked.
        if (CommandsEnabled && _windowFocused)
        {
            var pan = Vector2.Zero;
            if (Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up)) pan.Y--;
            if (Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down)) pan.Y++;
            if (Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left)) pan.X--;
            if (Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right)) pan.X++;
            var speed = Input.IsPhysicalKeyPressed(Key.Shift) ? FastPanMultiplier : 1;
            if (pan != Vector2.Zero) Pan(pan.Normalized() * (float)delta * Camera.Size * .5f * speed);
            if (Input.IsPhysicalKeyPressed(Key.Q)) Rotate(-(float)delta);
            if (Input.IsPhysicalKeyPressed(Key.E)) Rotate((float)delta);
        }
        AdvanceGlide(delta);
        // Walk cycles keep pace with the battle speed.
        SyncModels(!Simulation.Paused && Simulation.Outcome == CombatOutcome.Ongoing ? (float)(delta * Simulation.TimeScale) : 0);
        AdvanceShoulderView(delta);
        Listen();
        // A destroyed shooter's beam vanishes at once. Bursts fire their due rounds first so their duration is current.
        foreach (var effect in _effects) { FireRounds(effect); EmitFlames(effect); }
        for (var i = _effects.Count - 1; i >= 0; i--)
            if (Age(_effects[i]) >= _effects[i].Duration
                || _effects[i].Laser is not null && Simulation.Unit(_effects[i].Shot.AttackerId).Status == CombatStatus.Destroyed)
                RemoveEffect(i);
        foreach (var effect in _effects) { UpdateBeam(effect); UpdateShell(effect); UpdatePpc(effect); UpdateSalvo(effect); UpdateBurst(effect); UpdateFlames(effect); }
        UpdateTrees(); UpdateBurnMarks(); UpdateDust(); UpdateEjections();
        for (var i = _destructions.Count - 1; i >= 0; i--)
            if (Age(_destructions[i]) >= DestructionSeconds) RemoveDestruction(i);
        foreach (var destruction in _destructions) UpdateDestruction(destruction);
        UpdateCriticalBlasts();
        var hovering = CommandsEnabled && _windowFocused && !_selecting && !_panning && !_rotating && !_rightDragging
            && GetViewport().GuiGetHoveredControl() == this;
        SetHovered(hovering ? PickMech(GetLocalMousePosition())?.Id : null);
        _pings.RemoveAll(ping => Now - ping.Placed >= PingSeconds);
        SyncOutline();
        UpdateArcFills();
        QueueRedraw();
    }
    /// <summary>Carries a battlefield point to the middle of the uncovered view over <see cref="FocusSeconds"/>, easing in and out.
    /// Zoom and angle stay as they are; any manual camera move stops the glide.</summary>
    public void GlideTo(Vector2 point)
    {
        if (Simulation is null) return;
        LeaveShoulderView();
        _glideFrom = _focus; Frame(InArena(point)); _glideTo = _focus;
        _focus = _glideFrom; _glideTime = 0; UpdateCamera();
    }
    private void AdvanceGlide(double delta)
    {
        if (_glideTime < 0) return;
        _glideTime += delta;
        var t = (float)Math.Min(1, _glideTime / FocusSeconds);
        _focus = _glideFrom.Lerp(_glideTo, t * t * (3 - 2 * t));
        if (t >= 1) _glideTime = -1;
        UpdateCamera();
    }
    /// <summary>Pivots the camera on the ground at a battlefield point.</summary>
    private void FocusOn(Vector2 point) => _focus = World(point, Simulation?.Terrain.HeightAt(point) ?? 0);
    // Panning moves the camera across a level plane, so the view keeps a steady pace over slopes.
    // The pivot then slides along the view axis onto the ground under the view's centre; with an
    // orthographic camera that slide leaves the picture unchanged.
    private void Rotate(float yaw)
    {
        if (ShoulderMech is not null) { Look(yaw, 0); return; }
        _yaw += yaw; UpdateCamera();
    }
    private void Pan(Vector2 amount)
    {
        LeaveShoulderView();
        _glideTime = -1;
        var rotated = amount.Rotated(-_yaw);
        PivotOnto(new Vector3(_focus.X + rotated.X, _focus.Y, _focus.Z + rotated.Y), bounded: true);
        UpdateCamera();
    }
    // Shots leave the weapon's source muzzle (or its location's center) and end at the rolled hit location.
    // Misses pass beside and beyond that location. A laser hit sweeps linearly from its first location to
    // the adjacent one over the whole burn; a miss holds beside its first location.
    private (Vector3 From, Vector3 To, MechLocation Location) ShotPath(ShotEffect effect)
    {
        var shot = effect.Shot;
        var from = effect.Muzzle?.GlobalPosition ?? _models[shot.AttackerId].LocationCenter(effect.Mount);
        var to = _models[shot.TargetId].LocationCenter(shot.Location);
        var sweep = effect.Laser is null ? 0 : Math.Clamp(Age(effect) / (float)CombatRules.LaserBurnSeconds, 0, 1);
        var location = sweep >= .5f && shot.SecondLocation is { } second ? second : shot.Location;
        var direction = new Vector3(to.X - from.X, 0, to.Z - from.Z).Normalized();
        var side = new Vector3(-direction.Z, 0, direction.X) * ((int)(shot.Roll * 100) % 2 == 0 ? 1 : -1);
        if (shot.Hit)
            return (from, shot.SecondLocation is { } next ? to.Lerp(_models[shot.TargetId].LocationCenter(next), sweep) : to, location);
        return (from, to + (side * 18 + direction * 22.5f) * CombatRules.BodyScale, location);
    }
    internal IEnumerable<(CombatShot Shot, Vector3 From, Vector3 To, MechLocation Location)> ShotPaths()
        => _effects.Select(effect => { var (from, to, location) = ShotPath(effect); return (effect.Shot, from, to, location); });
    internal IEnumerable<(CombatShot Shot, MeshInstance3D Halo, MeshInstance3D Core)> Beams() =>
        _effects.Where(effect => effect.Halo is not null).Select(effect => (effect.Shot, effect.Halo!, effect.Core!));
    internal IEnumerable<(CombatShot Shot, MeshInstance3D Halo, MeshInstance3D Core)> LaserTails() =>
        _effects.Where(effect => effect.TailHalo is not null).Select(effect => (effect.Shot, effect.TailHalo!, effect.TailCore!));
    private void UpdateBeam(ShotEffect effect)
    {
        if (effect.Laser is not { } kind) return;
        var (from, to, _) = ShotPath(effect);
        var growth = Math.Clamp(Age(effect) / BeamReach, 0, 1);
        var alpha = Math.Clamp((effect.Duration - Age(effect)) / BeamFade, 0, 1);
        void Draw(MeshInstance3D halo, MeshInstance3D core, Vector3 start, Vector3 end, float endAlpha = 1)
        {
            var axis = end - start;
            var visible = axis.LengthSquared() > 1e-6f && alpha > 0;
            foreach (var (beam, scale) in new[] { (halo, 1f), (core, .4f) })
            {
                beam.Visible = visible;
                if (!visible) continue;
                var radius = LaserRadius(kind) * scale;
                var across = axis.Cross(Math.Abs(axis.Normalized().Y) > .9f ? Vector3.Right : Vector3.Up).Normalized();
                var depth = axis.Cross(across).Normalized();
                beam.GlobalTransform = new Transform3D(new Basis(across * radius, axis, depth * radius), (start + end) / 2);
                if (beam.MaterialOverride is ShaderMaterial tail)
                {
                    tail.SetShaderParameter("albedo", new Color((Color)tail.GetShaderParameter("albedo"), alpha));
                    tail.SetShaderParameter("end_alpha", endAlpha);
                }
                else
                {
                    var material = (StandardMaterial3D)beam.MaterialOverride;
                    material.AlbedoColor = new Color(material.AlbedoColor, alpha);
                }
            }
        }
        // The beam's front travels from the muzzle and reaches its full length after BeamReach.
        if (effect.TailHalo is null) { Draw(effect.Halo!, effect.Core!, from, from.Lerp(to, growth)); return; }
        // A miss carries on past its aim point: solid to maximum range, then fading out over the tail, unless terrain stops it.
        var direction = (to - from).Normalized();
        var range = CombatRules.MaximumRangeMetres(effect.Weapon!.Maximum);
        var reach = range * LaserMissReach;
        var ground = Simulation!.Terrain.RayDistance(from, direction, reach);
        var front = reach * growth;
        var end = Math.Min(front, ground ?? reach);
        Draw(effect.Halo!, effect.Core!, from, from + direction * Math.Min(end, range));
        Draw(effect.TailHalo, effect.TailCore!, from + direction * range, from + direction * Math.Max(end, range),
            1 - Math.Max(0, end - range) / (reach - range));
        if (ground is { } distance && distance <= front && alpha > 0) Scorch(effect, kind, from + direction * distance, direction);
    }
    // The scorch follows the beam's ground point while it burns, then stays where the beam left it.
    private void Scorch(ShotEffect effect, WeaponKind kind, Vector3 at, Vector3 direction)
    {
        if (effect.Scorch is null)
        {
            var material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = BurnMarkColor, AlbedoTexture = BurnMarkTexture, CullMode = BaseMaterial3D.CullModeEnum.Disabled
            };
            var mesh = new MeshInstance3D { Mesh = BurnMarkMesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _world.AddChild(mesh);
            effect.Scorch = new BurnMark(mesh); _burnMarks.Add(effect.Scorch);
        }
        var terrain = Simulation!.Terrain;
        var point = new Vector2(at.X, at.Z);
        // A rock face is struck above the ground surface; the mark then faces back along the beam.
        var normal = at.Y > terrain.HeightAt(point) + 1 ? -direction
            : new Vector3(terrain.HeightAt(point - new Vector2(1, 0)) - terrain.HeightAt(point + new Vector2(1, 0)), 2,
                terrain.HeightAt(point - new Vector2(0, 1)) - terrain.HeightAt(point + new Vector2(0, 1))).Normalized();
        var tangent = normal.Cross(Math.Abs(normal.Y) > .9f ? Vector3.Forward : Vector3.Up).Normalized();
        var radius = LaserRadius(kind) * BurnMarkScale;
        effect.Scorch.Mesh.GlobalTransform = new Transform3D(
            new Basis(tangent * radius, normal, normal.Cross(tangent) * radius), at + normal * BurnMarkLift);
    }
    private float BurnMarkAlpha(BurnMark mark) =>
        mark.Released is { } released ? Math.Clamp(1 - (float)((Simulation?.Clock ?? released) - released) / BurnMarkFadeSeconds, 0, 1) : 1;
    private void UpdateBurnMarks()
    {
        for (var i = _burnMarks.Count - 1; i >= 0; i--)
        {
            var mark = _burnMarks[i]; var alpha = BurnMarkAlpha(mark);
            if (alpha <= 0) { mark.Mesh.QueueFree(); _burnMarks.RemoveAt(i); continue; }
            var material = (StandardMaterial3D)mark.Mesh.MaterialOverride;
            material.AlbedoColor = new Color(BurnMarkColor, alpha);
        }
    }
    internal IEnumerable<(Vector3 Position, float Alpha, bool Released, float Radius)> BurnMarks() =>
        _burnMarks.Select(mark => (mark.Mesh.GlobalPosition, BurnMarkAlpha(mark), mark.Released is not null, mark.Mesh.GlobalTransform.Basis.X.Length()));

    // One camera ray drives hover, selection, inspection, attack, priority targeting and Follow.
    internal CombatUnit? PickMech(Vector2 at)
    {
        if (Simulation is null || !new Rect2(Vector2.Zero, Size).HasPoint(at)) return null;
        var origin = Camera.ProjectRayOrigin(at * _surface.Density); var direction = Camera.ProjectRayNormal(at * _surface.Density);
        var nearest = Camera.Far;
        CombatUnit? picked = null;
        foreach (var unit in Simulation.Units)
        {
            if (!Shown(unit)) continue;
            if (!_pickBounds.TryGetValue(unit.Id, out var bounds)) continue;
            var inverse = _models[unit.Id].GlobalTransform.AffineInverse();
            // Keep the local direction unnormalized: its parameter still measures world distance.
            if (RayBoxDistance(inverse * origin, inverse.Basis * direction, bounds, nearest) is not { } hit) continue;
            nearest = hit; picked = unit;
        }
        return picked is not null && Simulation.Terrain.RayDistance(origin, direction, nearest) is null ? picked : PickIcon(at);
    }
    private static float? RayBoxDistance(Vector3 origin, Vector3 direction, Aabb bounds, float maximum)
    {
        var enter = 0f; var exit = maximum;
        for (var axis = 0; axis < 3; axis++)
        {
            if (Math.Abs(direction[axis]) < 1e-8f)
            {
                if (origin[axis] < bounds.Position[axis] || origin[axis] > bounds.End[axis]) return null;
                continue;
            }
            var a = (bounds.Position[axis] - origin[axis]) / direction[axis];
            var b = (bounds.End[axis] - origin[axis]) / direction[axis];
            enter = Math.Max(enter, Math.Min(a, b)); exit = Math.Min(exit, Math.Max(a, b));
            if (enter > exit) return null;
        }
        return enter;
    }
    private void SetHovered(string? id)
    {
        if (HoveredMech == id) return;
        if (HoveredMech is { } previous && _models.TryGetValue(previous, out var old)) old.SetHovered(false);
        HoveredMech = id;
        if (id is not null && _models.TryGetValue(id, out var model)) model.SetHovered(true);
        SyncOutline();
    }
    public IReadOnlyList<(CombatUnit Friendly, CombatUnit Enemy, float Distance)> HoverRanges => Simulation is not null
        && CommandsEnabled && HoveredMech is { } id && Simulation.Unit(id) is { Side: CombatSide.Enemy } enemy
        && Simulation.Detected(CombatSide.Friendly, id)
        ? Selection.Select(Simulation.Unit).Where(unit => unit.Side == CombatSide.Friendly)
            .Select(unit => (unit, enemy, unit.Position.DistanceTo(enemy.Position))).ToArray() : [];
    public override void _GuiInput(InputEvent input)
    {
        if (!CommandsEnabled || Simulation is null || !_windowFocused) return;
        if (input is InputEventMouseButton mouse)
        {
            GrabFocus();
            if (mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && mouse.Pressed)
            {
                var factor = mouse.ButtonIndex == MouseButton.WheelUp ? .85f : 1.18f;
                if (ShoulderMech is not null) ZoomShoulder(factor);
                else ZoomAt(factor, mouse.Position);
                AcceptEvent();
            }
            if (mouse.ButtonIndex == MouseButton.Middle)
            { _panning = mouse.Pressed && !mouse.ShiftPressed; _rotating = mouse.Pressed && mouse.ShiftPressed; SetHovered(null); AcceptEvent(); }
            if (mouse.ButtonIndex == MouseButton.Left)
            {
                if (mouse.Pressed) { _selecting = true; _dragStart = _dragEnd = mouse.Position; SetHovered(null); }
                else if (_selecting)
                {
                    _selecting = false;
                    if (DropPlacing && Simulation.Drop is not null)
                    {
                        if (_dragStart.DistanceTo(mouse.Position) < 6) DropRequested?.Invoke(GroundPoint(mouse.Position));
                    }
                    else if (_dragStart.DistanceTo(mouse.Position) < 6)
                    {
                        var picked = PickMech(mouse.Position);
                        var friendly = picked?.Side == CombatSide.Friendly ? picked : null;
                        InspectedEnemy = picked?.Side == CombatSide.Enemy ? picked.Id : null;
                        // Inspection keeps the friendly selection as the range reference and command group.
                        SelectionRequested?.Invoke(friendly is not null ? [friendly.Id]
                            : InspectedEnemy is not null ? Selection.ToArray() : Array.Empty<string>(), mouse.ShiftPressed && InspectedEnemy is null);
                    }
                    else
                    {
                        InspectedEnemy = null;
                        var rect = new Rect2(_dragStart, mouse.Position - _dragStart).Abs();
                        SelectionRequested?.Invoke(Simulation.Units.Where(unit => unit.Side == CombatSide.Friendly && !unit.OffField
                            && InFront(Ground(unit.Position, 15)) && rect.HasPoint(ScreenPoint(unit.Position, 15))).Select(unit => unit.Id).ToArray(), mouse.ShiftPressed);
                    }
                }
                AcceptEvent();
            }
            if (mouse.ButtonIndex == MouseButton.Right && mouse.Pressed)
            {
                CancelDrag(); _rightPressed = true;
                _rightCursorStart = GetGlobalTransformWithCanvas() * mouse.Position;
                _rightDisplacement = Vector2.Zero;
                AcceptEvent();
            }
        }
        if (input is InputEventMouseMotion motion)
        {
            if (_selecting) _dragEnd = motion.Position;
            if (_panning) Pan(-motion.Relative * Camera.Size / Math.Max(1, Size.Y));
            if (_rotating) Rotate(-motion.Relative.X * .008f);
        }
        // Arrow navigation belongs to the camera, not Control's directional focus traversal.
        if (input is InputEventKey { Pressed: true, Keycode: Key.Up or Key.Down or Key.Left or Key.Right }) AcceptEvent();
    }
    /// <summary>Home: frame the whole arena from the default angle, centred in what no panel covers.</summary>
    public void ResetToArena() { LeaveShoulderView(); CancelDrag(); _glideTime = -1; _yaw = 0; _pitch = DefaultPitch; Camera.Size = 6600; Frame(Vector2.Zero); }
    private CombatUnit? RangeTarget => Simulation is not null && InspectedEnemy is { } id && Simulation.Detected(CombatSide.Friendly, id) ? Simulation.Unit(id) : null;
    public IReadOnlyList<(CombatUnit Observer, float Identification, float? Detail)> DetectionRanges
    {
        get
        {
            // Mechs still waiting to drop have no position yet to measure from.
            if (Simulation is null || Simulation.Drop is not null || Overlay != RangeOverlay.Sensors) return [];
            var target = RangeTarget;
            return Selection.Select(Simulation.Unit).Where(unit => unit.Side == CombatSide.Friendly && unit.Active).Select(observer =>
            {
                // Only what the side can see of the target's signature.
                var radius = target is null ? CombatRules.DetectionRadius(observer.Warrior.Sensors, 100)
                    : CombatRules.DetectionRadius(observer, target) * Simulation.VisibleSignature(CombatSide.Friendly, target);
                return (observer, radius, target is null ? (float?)null : radius * .5f);
            }).ToArray();
        }
    }
    /// <summary>The sensor ranges in words; the battlefield draws only the rings, so this is for checks.</summary>
    public string SensorRangeText => RangeText(DetectionRanges);
    private string RangeText(IReadOnlyList<(CombatUnit Observer, float Identification, float? Detail)> ranges)
    {
        if (ranges.Count == 0) return "";
        if (ranges.Count == 1)
        {
            var (observer, identification, detail) = ranges[0];
            return RangeTarget is { } target
                ? $"{observer.Warrior.Callsign} · {target.Spec.Chassis}: identify {identification:0} m (blue) · status {detail:0} m (gold)"
                : $"{observer.Warrior.Callsign} · 20–100t: identify {CombatRules.DetectionRadius(observer.Warrior.Sensors, 20):0}–{identification:0} m · circle: 100t";
        }
        var identificationSpan = $"{ranges.Min(range => range.Identification):0}–{ranges.Max(range => range.Identification):0}";
        return RangeTarget is { } inspected
            ? $"Selected mechs · {inspected.Spec.Chassis}: identify {identificationSpan} m (blue) · status {ranges.Min(range => range.Detail):0}–{ranges.Max(range => range.Detail):0} m (gold)"
            : $"Selected mechs · 100t: identify {identificationSpan} m (blue) · 20–100t: {ranges.Min(range => CombatRules.DetectionRadius(range.Observer.Warrior.Sensors, 20)):0}–{ranges.Max(range => range.Identification):0} m";
    }
    /// <summary>The selected friendlies the weapon overlays draw around: active, and on the ground after the drop.</summary>
    private IEnumerable<CombatUnit> WeaponOverlayUnits => Simulation is null || Simulation.Drop is not null ? []
        : Selection.Select(Simulation.Unit).Where(unit => unit.Side == CombatSide.Friendly && unit.Active);
    /// <summary>Weapon range mode: each selected friendly's circles. Empty in the other modes.</summary>
    public IReadOnlyList<(CombatUnit Unit, float Range, HardpointClass[] Classes)> WeaponRangeCircles => Overlay != RangeOverlay.WeaponRanges ? []
        : WeaponOverlayUnits.SelectMany(unit => CombatRules.WeaponRangeCircles(unit).Select(circle => (unit, circle.Range, circle.Classes))).ToArray();
    /// <summary>Firing arc mode: each selected friendly's wedges. Empty in the other modes.</summary>
    public IReadOnlyList<(CombatUnit Unit, FiringArcDirection Direction, float Range, HardpointClass[] Classes)> FiringArcWedges =>
        Overlay != RangeOverlay.FiringArcs ? []
        : WeaponOverlayUnits.SelectMany(unit => CombatRules.FiringArcWedges(unit).Select(wedge => (unit, wedge.Direction, wedge.Range, wedge.Classes))).ToArray();
    /// <summary>A ground outline in the hangar colours of its weapon classes, alternating in dashes when several share it.</summary>
    private void DrawClassOutline(IReadOnlyList<Vector2> ground, HardpointClass[] classes)
    {
        var points = ground.Select(point => Ground(point)).ToArray();
        Color ColorOf(int index) => new(HangarLocationPanel.MountColor(classes[index % classes.Length]), .85f);
        if (classes.Length == 1) { DrawWorldPolyline(points, ColorOf(0), 1.5f); return; }
        DrawWorldCasing(points, ColorOf(0), 1.5f);
        // Dashes run about 60 m along the ground whatever the outline's size.
        var dashes = new List<Vector3> { points[0] }; var dash = 0; var travelled = 0f;
        for (var i = 1; i < ground.Count; i++)
        {
            dashes.Add(points[i]); travelled += ground[i].DistanceTo(ground[i - 1]);
            if (travelled < 60 && i < ground.Count - 1) continue;
            DrawWorldPolyline(dashes, ColorOf(dash++), 1.5f, cased: false);
            dashes = [points[i]]; travelled = 0;
        }
    }
    private static IEnumerable<Vector2> ArcPoints(Vector2 center, float radius, float from, float to)
    {
        var segments = Math.Max(4, Mathf.CeilToInt((to - from) * Math.Max(96, radius / 15) / Mathf.Tau));
        return Enumerable.Range(0, segments + 1).Select(segment => center + Vector2.FromAngle(Mathf.Lerp(from, to, (float)segment / segments)) * radius);
    }
    private void DrawWeaponOverlays()
    {
        foreach (var (unit, range, classes) in WeaponRangeCircles)
            DrawClassOutline(ArcPoints(unit.Position, range, 0, Mathf.Tau).ToArray(), classes);
        foreach (var (unit, edge) in FiringArcEdges)
            // Radial edges are stepped too, so long dashes follow the terrain like the arc does.
            DrawClassOutline(edge.Radial
                ? Enumerable.Range(0, 9).Select(step => unit.Position + Vector2.FromAngle(edge.At) * Mathf.Lerp(edge.Start, edge.End, step / 8f)).ToArray()
                : ArcPoints(unit.Position, edge.At, edge.Start, edge.End).ToArray(), edge.Classes);
    }
    /// <summary>Firing arc mode: each selected friendly's wedge outlines, with shared lines merged. Empty in the other modes.</summary>
    public IReadOnlyList<(CombatUnit Unit, FiringArcEdge Edge)> FiringArcEdges => Overlay != RangeOverlay.FiringArcs ? []
        : WeaponOverlayUnits.SelectMany(unit => CombatRules.FiringArcEdges(unit).Select(edge => (unit, edge))).ToArray();
    private void DrawRangeUnion(IReadOnlyList<CircleUnion.Circle> circles, Color color)
    {
        var line = new Color(color, .8f);
        var arcs = CircleUnion.Boundary(circles).Select(arc =>
        {
            var segments = Math.Max(1, Mathf.CeilToInt((arc.End - arc.Start) * 96 / Mathf.Tau));
            return Enumerable.Range(0, segments + 1).Select(segment => Ground(arc.Center
                + Vector2.FromAngle(Mathf.Lerp(arc.Start, arc.End, (float)segment / segments)) * arc.Radius)).ToArray();
        }).ToArray();
        foreach (var arc in arcs) DrawWorldCasing(arc, line, 1.5f);
        foreach (var arc in arcs) DrawWorldPolyline(arc, line, 1.5f, cased: false);
    }
    /// <summary>While jump targeting is armed: each able selected mech's range circle and its landing point under the pointer.</summary>
    private void DrawJumpTargeting()
    {
        if (Simulation is null || !JumpArmed) return;
        var color = new Color("ffb36b");
        var pointer = GetLocalMousePosition();
        var aim = new Rect2(Vector2.Zero, Size).HasPoint(pointer) ? GroundUnder(pointer) : null;
        foreach (var unit in Selection.Select(Simulation.Unit).Where(item => item.JumpUnavailableReason is null))
        {
            var range = unit.JumpRange;
            DrawWorldCircle(unit.Position, range, 1.5f, 72, new Color(color, .8f), 2);
            if (aim is not { } point) continue;
            var landing = unit.Position + (point - unit.Position).LimitLength(range);
            if (ScreenLine(Ground(unit.Position), Ground(landing)) is { } path) CasedDashes(path.From, path.To, new Color(color, .85f), 2, 8);
            if (!InFront(Ground(landing))) continue;
            var to = ScreenPoint(landing);
            CasedArc(to, 9, color, 2, 24);
            OutlinedText(ThemeDB.FallbackFont, to + new Vector2(12, 4), FormattableString.Invariant($"{unit.Position.DistanceTo(landing):0} m"), 12, color);
        }
    }
    public static readonly Color PatrolVisited = new("8fc77e"), ExtractionColor = new("7fd3e8");
    /// <summary>Patrol locations as rings on the ground: the current point gold, later ones dim, visited ones green, and the extraction
    /// zone in its own colour once every point is visited, dimmer before.</summary>
    private void DrawPatrol(PatrolState patrol, Font font)
    {
        var layout = patrol.Layout;
        for (var i = 0; i < layout.Locations.Length; i++)
        {
            var extraction = i == layout.PatrolPoints;
            var radius = extraction ? CombatRules.ExtractionRadius : CombatRules.PatrolVisitRadius;
            var color = extraction ? new Color(ExtractionColor, patrol.AllVisited ? 1 : .5f)
                : i < patrol.Visited ? PatrolVisited : i == patrol.Visited ? Ui.Gold : new Color(Ui.Muted, .6f);
            var center = layout.Locations[i];
            DrawWorldCircle(center, radius, .6f, 64, color, i == patrol.Visited || extraction && patrol.AllVisited ? 3 : 2);
            if (!InFront(Ground(center, 2))) continue;
            var text = extraction ? "EXTRACTION" : $"PATROL {i + 1}" + (i < patrol.Visited ? " ✓" : "");
            var at = ScreenPoint(center, 2) + new Vector2(-font.GetStringSize(text, fontSize: 13).X / 2, 4);
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, 13, 4, new Color("101820"));
            DrawString(font, at, text, HorizontalAlignment.Left, -1, 13, color);
        }
    }
    /// <summary>A control zone as a ring on the ground in its owner's colour, gold while contested, with its name and the company's share.</summary>
    private void DrawControlZone(ControlZone zone, Font font)
    {
        var color = zone.Contested ? Ui.Gold : zone.Owner == CombatSide.Friendly ? ControlZoneBar.CompanyColor : ControlZoneBar.OppositionColor;
        DrawWorldCircle(zone.Center, zone.Radius, .6f, 96, color, zone.Contested ? 3 : 2);
        if (!InFront(Ground(zone.Center + Vector2.Up * zone.Radius, 2))) return;
        var text = $"{zone.Name} {Math.Floor(zone.Control * 100):0}%";
        var at = ScreenPoint(zone.Center + Vector2.Up * zone.Radius, 2) + new Vector2(-font.GetStringSize(text, fontSize: 13).X / 2, -6);
        DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, 13, 4, new Color("101820"));
        DrawString(font, at, text, HorizontalAlignment.Left, -1, 13, color);
    }
    public static readonly Color DropZoneColor = new("e8c46a"), EnemyDropZoneColor = new("e5735f"), InvalidDropColor = new("ed735e");
    /// <summary>The ground outline of a zone, following the terrain along each side.</summary>
    private Vector2[] ZoneOutline(DropZone zone)
    {
        var corners = zone.Corners; var points = new List<Vector2>();
        for (var side = 0; side < 4; side++)
        {
            var from = corners[side]; var to = corners[(side + 1) % 4];
            var segments = Math.Max(1, (int)(from.DistanceTo(to) / 120));
            for (var i = 0; i < segments; i++) points.Add(ScreenPoint(from.Lerp(to, (float)i / segments), .8f));
        }
        points.Add(points[0]);
        return [.. points];
    }
    private void DrawZone(DropZone zone, Color color, string label, Font font)
    {
        var outline = ZoneOutline(zone);
        // The fill is only a tint: a polygon the camera folds over itself is skipped rather than drawn wrongly.
        var fill = outline[..^1];
        if (Geometry2D.TriangulatePolygon(fill).Length > 0) DrawColoredPolygon(fill, new Color(color, .12f));
        CasedPolyline(outline, new Color(color, .85f), 2);
        // The label sits toward one end of the zone, clear of the default sites along its middle.
        var at = ScreenPoint(PatrolLayout.EdgePoint(zone.Edge, -(CombatRules.ArenaHalfSize - CombatRules.DropEdgePadding) * .7f, CombatRules.DropZoneDepth - 80), 2);
        at += new Vector2(-font.GetStringSize(label, fontSize: 14).X / 2, 0);
        DrawStringOutline(font, at, label, HorizontalAlignment.Left, -1, 14, 4, new Color("101820"));
        DrawString(font, at, label, HorizontalAlignment.Left, -1, 14, color);
    }
    private void DrawSite(Vector2 center, Color color, float width, string? label, Font font)
    {
        CasedPolyline(Enumerable.Range(0, 65).Select(segment => ScreenPoint(center + Vector2.FromAngle(segment * Mathf.Tau / 64) * CombatRules.DropSiteRadius, .8f)).ToArray(),
            color, width);
        CasedDot(ScreenPoint(center, .8f), 3, color);
        if (label is null) return;
        var text = font.GetStringSize(label, fontSize: 13).X; var area = SafeArea;
        var at = ScreenPoint(center, 2) + new Vector2(-text / 2, -12);
        // A site at the edge of the view keeps its label in the window.
        at = at.Clamp(area.Position + new Vector2(6, 20), (area.End - new Vector2(text + 6, 8)).Max(area.Position + new Vector2(6, 20)));
        DrawStringOutline(font, at, label, HorizontalAlignment.Left, -1, 13, 4, new Color("101820"));
        DrawString(font, at, label, HorizontalAlignment.Left, -1, 13, color);
    }
    /// <summary>The drop phase: both zones, every chosen drop site in its lance's colour, and the site under the pointer while choosing.</summary>
    private void DrawDrop(DropPhase drop, Font font)
    {
        DrawZone(drop.Zone, DropZoneColor, "DROP ZONE", font);
        if (drop.EnemyZone is { } enemy) DrawZone(enemy, EnemyDropZoneColor, "ENEMY DROP ZONE", font);
        foreach (var site in drop.Sites)
            if (site.Site is { } center)
                DrawSite(center, MechModel.TeamColor(CombatSide.Friendly, site.Slot), site.Ready ? 3 : 2,
                    (LanceLabel?.Invoke(site.Slot) ?? ForceRoster.LanceName(site.Slot)) + (site.Ready ? " ✓" : ""), font);
        var pointer = GetLocalMousePosition();
        if (!DropPlacing || !CommandsEnabled || !new Rect2(Vector2.Zero, Size).HasPoint(pointer)) return;
        var aim = GroundPoint(pointer); var problem = DropSiteProblem?.Invoke(aim);
        DrawSite(aim, problem is null ? new Color(MechModel.TeamColor(CombatSide.Friendly, Slot), .8f) : InvalidDropColor, 2, problem, font);
    }
    /// <summary>Whether a mech's model, name, rings and facing lines are drawn and it can be picked: it is on the battlefield and
    /// the local player can see it.</summary>
    internal bool Shown(CombatUnit unit) => Simulation is not null && !unit.OffField && !Simulation.AwaitingDrop(unit)
        && (unit.Side == CombatSide.Friendly || Simulation.Detected(CombatSide.Friendly, unit.Id));
    /// <summary>Where a mech's queued orders lead, first to last: a Follow to where its leader stands now.</summary>
    internal IEnumerable<Vector2> QueuedPoints(CombatUnit unit) =>
        unit.QueuedOrders.Select(order => order.Follow is { } leader ? Simulation!.Unit(leader).Position : order.Point);
    public override void _Draw()
    {
        if (Simulation is null || Camera is null) return;
        var font = ThemeDB.FallbackFont;
        if (Simulation.Drop is { } drop) DrawDrop(drop, font);
        foreach (var zone in Simulation.ControlZones) DrawControlZone(zone, font);
        if (Simulation.Patrol is { } patrol) DrawPatrol(patrol, font);
        else if (Simulation.ControlZones.Count == 0 && InFront(Ground(Vector2.Zero)))
        {
            var center = ScreenPoint(Vector2.Zero);
            OutlinedText(font, center + new Vector2(-42, -8), "ARENA CENTER", 12, new Color(Ui.Muted, .8f));
        }
        foreach (var ping in _pings)
        {
            if (!InFront(Ground(ping.Point))) continue;
            // Two rings pulse outward from the marked ground while the marker fades.
            var age = (float)(Now - ping.Placed); var fade = 1 - age / (float)PingSeconds; var at = ScreenPoint(ping.Point);
            for (var ring = 0; ring < 2; ring++)
                CasedArc(at, 8 + 26 * ((age + ring * .5f) % 1), new Color(ping.Color, fade * (1 - (age + ring * .5f) % 1)), 2);
            CasedDot(at, 4, new Color(ping.Color, fade));
            OutlinedText(font, at + new Vector2(10, -10), ping.Label, 13, new Color(ping.Color, fade));
        }
        var ranges = DetectionRanges;
        if (ranges.Count > 0)
        {
            DrawRangeUnion(ranges.Select(range => new CircleUnion.Circle(range.Observer.Position, range.Identification)).ToArray(), new Color("7fb8bf"));
            if (ranges[0].Detail is not null)
                DrawRangeUnion(ranges.Select(range => new CircleUnion.Circle(range.Observer.Position, range.Detail!.Value)).ToArray(), Ui.Gold);
        }
        DrawWeaponOverlays();
        var labels = new List<MechLabel>();
        foreach (var unit in Simulation.Units)
        {
            var friendly = unit.Side == CombatSide.Friendly;
            if (!Shown(unit)) continue;
            var ground = Ground(unit.Position);
            var color = MechModel.TeamColor(unit.Side, unit.Lance);
            var baseRadius = _models[unit.Id].Scale.X * .95f;
            DrawWorldCircle(unit.Position, baseRadius, .45f, 48, new Color(color, .85f), 1.5f);
            if (!unit.Active) color = Ui.Muted;
            if (Selection.Contains(unit.Id))
            {
                const float ring = 17.25f * CombatRules.BodyScale;
                // Seen from the shoulder the ring lies on the ground; overhead it keeps its shape and a least size on screen.
                if (ShoulderMech is not null) DrawWorldCircle(unit.Position, ring, .45f, 48, Ui.Gold, 2);
                else CasedArc(ScreenPoint(unit.Position), Math.Max(12, ring * Size.Y / Camera.Size), Ui.Gold, 2);
                Dot(ground, 3, Ui.Gold);
                var to = unit.Order == CombatOrder.Move ? unit.Destination : unit.Order == CombatOrder.Follow && unit.FollowTarget is { } leader
                    ? Simulation.Unit(leader).Position : unit.AttackTarget is { } id
                    && Simulation.Contacts(unit.Side).TryGetValue(id, out var contact) ? contact.LastKnownPosition : unit.Position;
                if (to.DistanceTo(unit.Position) > 12) { DrawWorldLine(ground, Ground(to), new Color(Ui.Gold, .8f), 1.5f); Ring(Ground(to), 5, Ui.Gold); }
                // Queued orders carry the line on from point to point.
                var leg = Ground(to);
                foreach (var stop in QueuedPoints(unit))
                {
                    var end = Ground(stop);
                    DrawWorldLine(leg, end, new Color(Ui.Gold, .6f), 1); Ring(end, 4, new Color(Ui.Gold, .8f));
                    leg = end;
                }
                if (unit.Airborne) Ring(Ground(unit.JumpTo), 9, new Color("ffb36b"), 2);
                if (unit.PriorityTarget is { } priority && Simulation.Contacts(unit.Side).TryGetValue(priority, out var preferred))
                    Ring(Ground(preferred.LastKnownPosition), 16, Ui.Gold, 1.5f);
                // Only selected mechs show their leg and torso facing lines.
                DrawWorldLine(ground, Ground(unit.Position + unit.Facing * 22.5f * CombatRules.BodyScale), color, 2);
                var torso = Ground(unit.Position + unit.TorsoFacing * 31.5f * CombatRules.BodyScale);
                DrawWorldLine(ground, torso, Ui.Gold, 2);
                Dot(torso, 2.5f, Ui.Gold);
            }
            if (IconsShown) DrawIcon(unit);
            if (LabelFor(unit, color, font) is { } label) labels.Add(label);
        }
        Spread(labels); _labels = labels;
        DrawLabels(font);
        DrawJumpTargeting();
        DrawSightLines();
        foreach (var contact in Simulation.Contacts(CombatSide.Friendly).Values.Where(item => !item.Detected))
        {
            if (!InFront(Ground(contact.LastKnownPosition))) continue;
            var at = ScreenPoint(contact.LastKnownPosition);
            CasedArc(at, 10, Ui.Muted, 1.5f, 16);
            OutlinedText(font, at + new Vector2(13, 4), $"? Last seen {Math.Max(0, Simulation.Elapsed - contact.LastSeenAt):0}s", 12, Ui.Muted);
        }
        DrawEdgeMarkers();
        foreach (var effect in _effects)
        {
            var shot = effect.Shot; var age = Age(effect);
            var (from, to, _) = ShotPath(effect);
            if (effect.Laser is { } kind)
            {
                // Each struck location flashes a ring in the laser's color as the burn reaches it.
                if (!shot.Hit) continue;
                ImpactRing(_models[shot.TargetId].LocationCenter(shot.Location), age - BeamReach, LaserColor(kind));
                if (effect.BurnLanded is { } landed && shot.SecondLocation is { } second)
                    ImpactRing(_models[shot.TargetId].LocationCenter(second), (float)(Simulation.Clock - landed), LaserColor(kind));
                continue;
            }
            if (effect.Shell is not null || effect.Salvo is not null || effect.Ppc || effect.Rounds is not null || effect.Flames is not null) continue;
            var color = new Color(shot.Hit ? Ui.Gold : Ui.Muted, 1 - age / ShotLife);
            DrawWorldLine(from, to, color, 1, cased: false);
            if (shot.Hit) ImpactRing(to, age, Ui.Gold);
        }
        DrawShotPreviews(font);
        void Dot(Vector3 at, float radius, Color color) { if (InFront(at)) CasedDot(Unproject(at), radius, color); }
        void Ring(Vector3 at, float radius, Color color, float width = 1.5f) { if (InFront(at)) CasedArc(Unproject(at), radius, color, width, 24); }
        void ImpactRing(Vector3 at, float age, Color color)
        {
            var fade = 1 - age / ShotLife;
            if (age >= 0 && fade > 0 && InFront(at)) DrawArc(Unproject(at), (1 - fade) * 14 + 3, 0, Mathf.Tau, 16, new Color(color, fade), 2, true);
        }
        if (_selecting && _dragStart.DistanceTo(_dragEnd) > 5)
        { var rect = new Rect2(_dragStart, _dragEnd - _dragStart).Abs(); DrawRect(rect, new Color(Ui.Gold, .12f)); DrawRect(rect, Casing, false, 3); DrawRect(rect, Ui.Gold, false); }
    }
}
