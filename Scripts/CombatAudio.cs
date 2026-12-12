using Godot;

namespace Mech;

/// <summary>
/// The battlefield's sounds, played where the effects are drawn and when they land. The viewport reports each moment
/// every frame it holds; each impact sounds once.
/// </summary>
internal sealed class CombatAudio(Func<SoundPlayer?> sound, Node3D world)
{
    private readonly HashSet<long> _sounded = [];
    private readonly Dictionary<string, AudioStreamPlayer3D> _jets = [];
    private readonly Dictionary<string, int> _footfalls = [];
    private readonly HashSet<string> _rising = [];
    private readonly Dictionary<string, Drive> _drives = [];
    private AudioListener3D? _listener;

    /// <summary>A vehicle's running sounds: its engine and, on tracks or wheels, the rolling gear, at a pace that eases toward its speed.</summary>
    private sealed class Drive(Cue engine, AudioStreamPlayer3D engineLoop, Cue? gear, AudioStreamPlayer3D? gearLoop, float pace, float character)
    {
        public Cue Engine { get; } = engine;
        public AudioStreamPlayer3D EngineLoop { get; } = engineLoop;
        public Cue? Gear { get; } = gear;
        public AudioStreamPlayer3D? GearLoop { get; } = gearLoop;
        public float Pace { get; set; } = pace;
        /// <summary>A small pitch offset of the vehicle's own, so two of a kind never drone in unison.</summary>
        public float Character { get; } = character;
        public void Free()
        {
            if (GodotObject.IsInstanceValid(EngineLoop)) EngineLoop.QueueFree();
            if (GearLoop is not null && GodotObject.IsInstanceValid(GearLoop)) GearLoop.QueueFree();
        }
    }
    /// <summary>Engine pitch and gear level follow a change of speed over about this many seconds.</summary>
    private const float PaceSeconds = .4f;
    private readonly Random _random = new();

    public void Clear()
    {
        _sounded.Clear(); _footfalls.Clear(); _rising.Clear();
        foreach (var jet in _jets.Values) if (GodotObject.IsInstanceValid(jet)) jet.QueueFree();
        _jets.Clear();
        foreach (var drive in _drives.Values) drive.Free();
        _drives.Clear();
    }

    /// <summary>The loops a vehicle runs on: its engine, and the tracks or wheels it rolls on. A hovercraft rides on air.</summary>
    public static (Cue Engine, Cue? Gear) MotiveCues(VehicleMotive motive) => motive switch
    {
        VehicleMotive.Tracked => (Cue.EngineTracked, Cue.Tracks),
        VehicleMotive.Wheeled => (Cue.EngineWheeled, Cue.Wheels),
        _ => (Cue.EngineHover, null)
    };

    /// <summary>The running vehicles' sounds, for tests.</summary>
    internal IEnumerable<(string UnitId, AudioStreamPlayer3D Engine, AudioStreamPlayer3D? Gear)> Drives =>
        _drives.Select(pair => (pair.Key, pair.Value.EngineLoop, pair.Value.GearLoop));

    /// <summary>A crewed vehicle's engine runs from it while it can be seen, deeper on a heavier vehicle and climbing in pitch and level
    /// with its pace (0–1 of its top speed); its tracks or wheels fade in as it gets moving. A stunned, killed or departed crew, or a
    /// wreck, falls silent.</summary>
    public void Engine(string unitId, MechModel model, VehicleMotive motive, int tonnage, bool running, float pace, float delta)
    {
        var exists = _drives.TryGetValue(unitId, out var drive) && GodotObject.IsInstanceValid(drive!.EngineLoop);
        if (!running || !model.Visible)
        {
            if (drive is not null) { drive.Free(); _drives.Remove(unitId); }
            return;
        }
        if (!exists)
        {
            drive?.Free();
            var (engineCue, gearCue) = MotiveCues(motive);
            if (sound() is not { } player || player.Loop(engineCue) is not { } engine) return;
            var gear = gearCue is { } cue ? player.Loop(cue) : null;
            model.AddChild(engine); engine.Play();
            if (gear is not null) { model.AddChild(gear); gear.Play(); }
            _drives[unitId] = drive = new Drive(engineCue, engine, gearCue, gear, pace, 1 + .06f * ((float)_random.NextDouble() * 2 - 1));
        }
        drive!.Pace += (Math.Clamp(pace, 0, 1) - drive.Pace) * Math.Min(1, delta / PaceSeconds);
        var weight = Math.Clamp((tonnage - 10) / 90f, 0, 1);
        drive.EngineLoop.PitchScale = drive.Character * (1.15f - .3f * weight) * (.8f + .45f * drive.Pace);
        drive.EngineLoop.VolumeDb = SoundBank.Cues[drive.Engine].VolumeDb - 3 + 4 * weight + 5 * drive.Pace;
        if (drive.GearLoop is { } loop && drive.Gear is { } rolling)
        {
            loop.PitchScale = drive.Character * (.75f + .55f * drive.Pace);
            loop.VolumeDb = SoundBank.Cues[rolling].VolumeDb + 3 * weight + Mathf.LinearToDb(Math.Clamp(drive.Pace * 1.8f, .001f, 1));
        }
    }

    /// <summary>Places the ear, facing as the camera does.</summary>
    public void Listen(Basis facing, Vector3 ear)
    {
        if (_listener is null)
        {
            _listener = new AudioListener3D(); world.AddChild(_listener);
            _listener.MakeCurrent();
        }
        _listener.GlobalTransform = new Transform3D(facing, ear);
    }

    public static Cue FireCue(WeaponKind kind) => kind switch
    {
        WeaponKind.SmallLaser or WeaponKind.MediumLaser => Cue.FireSmallLaser,
        WeaponKind.LargeLaser or WeaponKind.ERLargeLaser => Cue.FireLargeLaser,
        WeaponKind.PPC => Cue.FirePpc,
        WeaponKind.Flamer => Cue.FireFlamer,
        WeaponKind.MachineGun => Cue.FireMachineGun,
        WeaponKind.AC2 or WeaponKind.AC5 or WeaponKind.AC10 or WeaponKind.AC20 => Cue.FireAutocannon,
        _ => Cue.FireMissiles
    };

    /// <summary>Heavier guns and racks sound lower.</summary>
    public static float Caliber(WeaponKind kind) => kind switch
    {
        WeaponKind.MediumLaser or WeaponKind.ERLargeLaser => .85f,
        WeaponKind.AC2 => 1.3f, WeaponKind.AC5 => 1.1f, WeaponKind.AC10 => .9f, WeaponKind.AC20 => .72f,
        WeaponKind.SRM2 => 1.2f, WeaponKind.SRM4 => 1.1f, WeaponKind.SRM6 => 1f,
        WeaponKind.LRM5 => 1.05f, WeaponKind.LRM10 => .95f, WeaponKind.LRM15 => .88f, WeaponKind.LRM20 => .8f,
        _ => 1
    };

    public void Play(Cue cue, Vector3 at, float pitch = 1, float volumeDb = 0) => sound()?.PlayAt(cue, world, at, pitch, volumeDb);

    /// <summary>A discharge leaving its muzzle. A machine gun sounds per round instead.</summary>
    public void Fired(WeaponKind kind, Vector3 at)
    {
        if (kind != WeaponKind.MachineGun) Play(FireCue(kind), at, Caliber(kind));
    }

    /// <summary>Plays an impact the first time its key is reported.</summary>
    public void Landed(long key, Cue cue, Vector3 at, float pitch = 1, float volumeDb = 0)
    {
        if (_sounded.Add(key)) Play(cue, at, pitch, volumeDb);
    }

    public void Forget(long key) => _sounded.Remove(key);

    /// <summary>A foot planted since the last frame thuds deeper and louder on a heavier mech.</summary>
    public void Steps(string unitId, MechModel model, int tonnage)
    {
        var previous = _footfalls.GetValueOrDefault(unitId, model.Footfalls);
        _footfalls[unitId] = model.Footfalls;
        if (model.Footfalls == previous || !model.Visible) return;
        var weight = Math.Clamp((tonnage - 20) / 80f, 0, 1);
        Play(Cue.Footstep, model.GlobalPosition, 1.25f - .5f * weight, -4 + 6 * weight);
    }

    /// <summary>Jets roar from the mech for as long as it is airborne, then it lands with a thud.</summary>
    public void Jets(string unitId, MechModel model, bool jetting)
    {
        var running = _jets.TryGetValue(unitId, out var jet) && GodotObject.IsInstanceValid(jet);
        if (jetting && !running && model.Visible && sound()?.Loop(Cue.JumpJets) is { } created)
        {
            model.AddChild(created); created.Play(); _jets[unitId] = created;
        }
        else if (!jetting && running)
        {
            jet!.QueueFree(); _jets.Remove(unitId);
            if (model.Visible) Play(Cue.Landing, model.GlobalPosition, .8f);
        }
    }

    /// <summary>A knocked-down mech crashes to the ground, and its servos whine as it starts to rise.</summary>
    public void Prone(string unitId, MechModel model, bool landed, bool rising)
    {
        if (landed && model.Visible) Play(Cue.Knockdown, model.GlobalPosition, .7f);
        if (rising == _rising.Contains(unitId)) return;
        if (!rising) { _rising.Remove(unitId); return; }
        _rising.Add(unitId);
        if (model.Visible) Play(Cue.StandUp, model.GlobalPosition, .8f);
    }
}
