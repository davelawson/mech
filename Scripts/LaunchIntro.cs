using Godot;

namespace Mech;

/// <summary>The Leopard above Galatea, a contested landing and the title at sunrise.</summary>
public partial class LaunchIntro : Control
{
    public event Action? Finished;
    private const float Cut = 4.6f, Drop = 7.1f, Title = 32.3f, Duration = 36, Aspect = 2.15f;
    // Radio and its captions share the same cut points, including when the player has muted audio.
    private static readonly (float At, string Clip, string Caption)[] Radio =
    [
        (Drop + 7.85f, new PilotVoice("af_kore").Clip("assault-mech-spotted", PilotVoices.Stressed), "Assault mech spotted!"),
        (Drop + 9.65f, new PilotVoice("am_onyx").Clip(PilotVoices.TargetAck, PilotVoices.Stressed), "Target acquired!"),
        (Drop + LaunchDrop.Detonation - .26f, new PilotVoice("am_onyx").Clip("enemy-ammo-explosion", PilotVoices.Stressed), "Their ammo is cooking off!"),
        (Drop + LaunchDrop.Collapse + 1.15f, new PilotVoice("am_onyx").Clip("target-destroyed", PilotVoices.Stressed), "Target down!"),
        (Drop + LaunchDrop.Reveal + .95f, new PilotVoice("am_fenrir").Clip("heavy-mech-spotted", PilotVoices.Stressed), "Heavy mech spotted!"),
        (Drop + LaunchDrop.Reveal + 3.15f, new PilotVoice("af_kore").Clip("panic", PilotVoices.Stressed), "We need to pull back!")
    ];
    private readonly ShaderMaterial _orbit = new();
    private readonly Camera3D _camera = new();
    private readonly NativeViewportContainer _surface = new() { ZIndex = -1, MouseFilter = MouseFilterEnum.Ignore };
    private readonly DirectionalLight3D _sun = new()
    {
        LightColor = new Color("ffca91"), LightEnergy = 3.4f, ShadowEnabled = true, DirectionalShadowMaxDistance = 400
    };
    private readonly Node3D _flight = new();
    private readonly SoundPlayer _sound = new();
    private DropshipModel _ship = null!;
    private LaunchDrop _drop = null!;
    private float _time;
    private bool _finished;
    private float FrameHeight => Math.Min(Size.Y, Size.X / Aspect);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // Render the orbital backdrop behind the 3D hull, with the titles on the foreground canvas.
        _orbit.Shader = GD.Load<Shader>("res://Assets/Galatea.gdshader");
        var noise = new byte[256 * 256];
        new Random(3025).NextBytes(noise);
        var texture = ImageTexture.CreateFromImage(Image.CreateFromData(256, 256, false, Image.Format.R8, noise));
        _orbit.SetShaderParameter("noise_map", texture);
        var background = new ColorRect { ZIndex = -2, Material = _orbit, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_surface);
        var world = new SubViewport
        {
            OwnWorld3D = true, TransparentBg = true, GuiDisableInput = true, Msaa3D = Viewport.Msaa.Msaa4X
        };
        _surface.AddChild(world);
        _camera.Environment = new Godot.Environment
        {
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("8ba8cc"), AmbientLightEnergy = .28f
        };
        world.AddChild(_camera);
        world.AddChild(_sun);
        world.AddChild(new DirectionalLight3D { RotationDegrees = new(-48, 16, 0), LightColor = new Color("8ac0ff"), LightEnergy = .95f });
        world.AddChild(_flight);
        _ship = DropshipModel.Create(DropshipModel.Leopard);
        _ship.Position = Vector3.Down * 15;
        _ship.LandingGear?.Hide();
        _flight.AddChild(_ship);
        // A soft corona at the mouths of the drives, visible through the exhaust on the reverse shot.
        var halo = new GradientTexture2D
        {
            Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.5f, .5f), FillTo = new(1, .5f), Width = 128, Height = 128,
            Gradient = new Gradient
            {
                Colors = [new Color(1, .97f, .83f, .72f), new Color(1, .56f, .15f, .26f), new Color(1, .32f, .05f, 0)],
                Offsets = [0, .25f, 1]
            }
        };
        foreach (var jet in _ship.Thrusters(DropshipModel.ThrusterRole.Drive))
            jet.AddChild(new Sprite3D
            {
                Texture = halo, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, PixelSize = .21f,
                Position = Vector3.Down * 3, RenderPriority = 2
            });
        AddChild(_sound);
        _drop = new LaunchDrop(world, _ship, _sound, texture);
        Resized += Frame;
        Frame();
        Pose();
    }

    private void Frame()
    {
        if (FrameHeight <= 0) return;
        _camera.Fov = Mathf.RadToDeg(2 * Mathf.Atan(.35f * Size.Y / FrameHeight));
        _orbit.SetShaderParameter("frame", Size / FrameHeight);
    }

    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.Space or Key.Enter }
            or InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right })
        {
            GetViewport().SetInputAsHandled();
            Finish();
        }
    }

    private void Finish()
    {
        if (_finished) return;
        _finished = true;
        SetProcess(false);
        SetProcessInput(false);
        Finished?.Invoke();
    }

    public override void _Process(double delta)
    {
        if (_finished) return;
        if (_time == 0) _sound.Play(Cue.FirstLight);
        var previous = _time;
        _time += (float)delta;
        if (_time >= Duration) { Finish(); return; }
        foreach (var (at, clip, _) in Radio)
            if (previous < at && _time >= at && _time < at + 1.6f) _sound.PlayVoice(clip);
        Pose();
    }

    private void Pose()
    {
        QueueRedraw();
        if (_time >= Title)
        {
            _surface.Hide();
            _orbit.SetShaderParameter("surface", false);
            _orbit.SetShaderParameter("shot", _time - Title + 2.5f);
            return;
        }
        if (_time >= Drop)
        {
            _flight.Transform = Transform3D.Identity;
            _sun.RotationDegrees = new(-19, 27, 0);
            if (_time >= Drop + 8.2f) _sun.LightEnergy = 1.9f;
            _drop.Pose(_time - Drop, _camera);
            _orbit.SetShaderParameter("surface", true);
            _orbit.SetShaderParameter("view", _camera.Basis);
            return;
        }
        // Project the centre of the hull in frame heights at its changing distance from the lens.
        float distance, x, y, thrust;
        if (_time < Cut)
        {
            _sun.RotationDegrees = new(-14, 119, 0);
            var t = _time / Cut;
            distance = 315 - 222 * t;
            x = -.47f + .83f * t * t;
            y = -.02f + .09f * t;
            _flight.RotationDegrees = new(-10 - 7 * t, -148 + 49 * t, 12 - 20 * t);
            thrust = .38f + .29f * t;
        }
        else
        {
            _sun.RotationDegrees = new(-16, -117, 0);
            var t = _time - Cut;
            distance = 102 + 61 * t + 13 * t * t;
            x = -.22f + .72f * (1 - 102 / distance);
            y = -.03f - .16f * Mathf.SmoothStep(0, 4, t);
            _flight.RotationDegrees = new(10 - 2 * t, -29 + 3 * t, -16 + 19 * Mathf.SmoothStep(0, 4, t));
            thrust = .65f + .35f * Mathf.SmoothStep(0, .6f, t);
        }
        _flight.Position = distance * new Vector3(.7f * x, .7f * y, -1);
        _ship.SetThrust(thrust, 0, _time);
        _orbit.SetShaderParameter("shot", _time - Cut);
    }

    public override void _Draw()
    {
        var height = FrameHeight;
        if (height <= 0) return;
        var margin = (Size - new Vector2(Aspect, 1) * height) / 2;
        var visible = Mathf.SmoothStep(0, .7f, _time) * (1 - Mathf.SmoothStep(Duration - 1, Duration, _time));
        DrawRect(new Rect2(0, 0, Size.X, margin.Y), Colors.Black);
        DrawRect(new Rect2(0, Size.Y - margin.Y, Size.X, margin.Y), Colors.Black);
        DrawRect(new Rect2(0, 0, margin.X, Size.Y), Colors.Black);
        DrawRect(new Rect2(Size.X - margin.X, 0, margin.X, Size.Y), Colors.Black);

        DrawRect(new Rect2(Vector2.Zero, Size), Ui.Background with { A = 1 - visible });

        // Typeset in a common 1548 x 720 film frame, including on a resized window.
        DrawSetTransform(margin, 0, Vector2.One * (height / 720));
        var location = Mathf.SmoothStep(.55f, 1.25f, _time) * (1 - Mathf.SmoothStep(3.2f, 3.9f, _time));
        if (location > 0)
        {
            DrawLine(new(90, 89), new(90, 151), Ui.Gold with { A = location }, 3);
            DrawString(ThemeDB.FallbackFont, new(112, 119), "G A L A T E A", fontSize: 37, modulate: Ui.Text with { A = location });
            DrawString(ThemeDB.FallbackFont, new(113, 151), "HIGH ORBIT    /    01 JAN 3025", fontSize: 16, modulate: Ui.Gold with { A = location });
        }
        var title = Mathf.SmoothStep(Title, Title + .4f, _time) * visible;
        if (title > 0) DrawTitle(title);
        DrawSetTransform(Vector2.Zero);
        foreach (var (at, _, caption) in Radio)
        {
            var age = _time - at;
            if (age is < 0 or > 1.65f) continue;
            var baseline = Size.Y - Math.Max(30, margin.Y / 2 - 6);
            var alpha = 1 - Mathf.SmoothStep(1.45f, 1.65f, age);
            DrawStringOutline(ThemeDB.FallbackFont, new(0, baseline), caption, HorizontalAlignment.Center,
                Size.X, 22, 5, Colors.Black with { A = alpha });
            DrawString(ThemeDB.FallbackFont, new(0, baseline), caption, HorizontalAlignment.Center, Size.X, 22, Ui.Text with { A = alpha });
        }
        DrawString(ThemeDB.FallbackFont, new(Size.X - 146, Size.Y - 28), "ESC   /   SKIP",
            HorizontalAlignment.Right, 110, 15, new Color(.8f, .81f, .78f, visible * .8f));
    }

    // Chamfered, wide lettering cut from the same gold as the command interface.
    private void DrawTitle(float opacity)
    {
        var ink = new Color("edd4a2") with { A = opacity };
        void Letter(params Vector2[] points) => DrawColoredPolygon(points, ink);
        Letter(new(460, 245), new(460, 135), new(493, 135), new(536, 194), new(579, 135), new(612, 135),
            new(612, 245), new(582, 245), new(582, 179), new(536, 239), new(490, 179), new(490, 245));
        Letter(new(654, 135), new(767, 135), new(767, 158), new(684, 158), new(684, 178), new(755, 178),
            new(755, 201), new(684, 201), new(684, 222), new(767, 222), new(767, 245), new(654, 245));
        Letter(new(827, 135), new(932, 135), new(932, 159), new(843, 159), new(837, 165), new(837, 215),
            new(843, 221), new(932, 221), new(932, 245), new(827, 245), new(807, 225), new(807, 155));
        Letter(new(972, 135), new(1002, 135), new(1002, 178), new(1058, 178), new(1058, 135), new(1088, 135),
            new(1088, 245), new(1058, 245), new(1058, 202), new(1002, 202), new(1002, 245), new(972, 245));
        var line = 150 * Mathf.SmoothStep(Title, Title + 1, _time);
        DrawLine(new(610 - line, 291), new(610, 291), ink);
        DrawLine(new(938, 291), new(938 + line, 291), ink);
        DrawString(ThemeDB.FallbackFont, new(460, 298), "M E R C E N A R Y    C O M M A N D", HorizontalAlignment.Center, 628, 18, ink);
    }
}
