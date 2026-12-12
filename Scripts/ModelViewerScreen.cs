using Godot;

namespace Mech;

/// <summary>Main menu Model Viewer: a catalogue of every model the game draws, grouped by category, beside a stage showing the chosen
/// one. Right-drag turns it as in the hangar, easing back when released; Space cycles its animations.</summary>
public partial class ModelViewerScreen : Control
{
    public event Action? Closed;
    public Tree Catalogue { get; private set; } = null!;
    public ModelViewerStage Stage { get; private set; } = null!;
    public Button BackButton { get; private set; } = null!;
    public Label NameLabel { get; private set; } = null!;
    public Label DetailLabel { get; private set; } = null!;
    public Label AnimationLabel { get; private set; } = null!;
    public IReadOnlyList<ModelViewerEntry> Entries { get; private set; } = [];
    /// <summary>The catalogue line on the stage, or null before the screen first opens.</summary>
    public ModelViewerEntry? Selected { get; private set; }
    private readonly List<TreeItem> _items = [];
    private Label _title = null!, _hint = null!;
    private PanelContainer _info = null!;
    private VBoxContainer _infoContent = null!;

    public override void _Ready()
    {
        var background = new ColorRect { Color = Ui.Background, MouseFilter = MouseFilterEnum.Ignore };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(background);
        Stage = new ModelViewerStage { Name = "Stage" }; AddChild(Stage);
        _title = Ui.Label(this, "Model Viewer", 24, Ui.Gold);
        Catalogue = new Tree { Name = "Catalogue", HideRoot = true, FocusMode = FocusModeEnum.All, SelectMode = Tree.SelectModeEnum.Row };
        Catalogue.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Line));
        Catalogue.AddThemeStyleboxOverride("focus", Ui.Box(Colors.Transparent, Ui.Gold));
        Catalogue.AddThemeStyleboxOverride("selected", Ui.Box(new Color("30392b"), Ui.Line));
        Catalogue.AddThemeStyleboxOverride("selected_focus", Ui.Box(new Color("3e4634"), Ui.Gold));
        Catalogue.AddThemeColorOverride("font_color", Ui.Text);
        Catalogue.AddThemeColorOverride("font_selected_color", Ui.Gold);
        Catalogue.AddThemeConstantOverride("v_separation", 6);
        AddChild(Catalogue);
        Catalogue.ItemSelected += ChooseSelected;
        // A group's row opens and closes it with a click, Enter or Space; its arrow and Left/Right still work too.
        Catalogue.ItemActivated += () => ToggleGroup(Catalogue.GetSelected());
        Catalogue.ItemMouseSelected += (_, button) => { if (button == (long)MouseButton.Left) ToggleGroup(Catalogue.GetSelected()); };
        _info = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        _info.AddThemeStyleboxOverride("panel", Ui.Box(new Color(Ui.Panel, .88f), Ui.Line));
        AddChild(_info);
        _infoContent = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _infoContent.AddThemeConstantOverride("separation", 4);
        _info.AddChild(_infoContent);
        NameLabel = Ui.Label(_infoContent, "", 22, Ui.Gold);
        DetailLabel = Ui.Label(_infoContent, "", 14, Ui.Muted);
        AnimationLabel = Ui.Label(_infoContent, "", 15);
        _hint = Ui.Label(this, "Right-drag to turn the model  ·  Space for the next animation  ·  Escape to go back", 13, Ui.Muted);
        _hint.HorizontalAlignment = HorizontalAlignment.Center;
        BackButton = Ui.Button(this, "Back"); BackButton.CustomMinimumSize = new Vector2(120, 44);
        Ui.Sound(BackButton, Cue.UiCancel);
        BackButton.Pressed += () => Closed?.Invoke();
        Resized += Layout;
        Layout();
    }

    /// <summary>Fills the catalogue on first opening and shows the first mech, or keeps the model that was last on the stage.</summary>
    public void Open()
    {
        if (Entries.Count == 0) Fill();
        if (Selected is null && Entries.Count > 0) Show(0);
    }

    private void Fill()
    {
        Entries = ModelViewerSubject.Catalogue();
        var root = Catalogue.CreateItem();
        TreeItem? category = null, group = null;
        for (var i = 0; i < Entries.Count; i++)
        {
            var entry = Entries[i];
            if (category is null || i == 0 || Entries[i - 1].Category != entry.Category)
            {
                category = Heading(root, ModelViewerSubject.CategoryName(entry.Category), Ui.Gold);
                group = null;
            }
            if (group is null || Entries[i - 1].Group != entry.Group)
            {
                group = Heading(category, entry.Group, Ui.Muted);
                // Only the first group starts open, so the catalogue opens short.
                group.Collapsed = i > 0;
            }
            var item = Catalogue.CreateItem(group);
            item.SetText(0, entry.Name); item.SetMetadata(0, i); item.SetTooltipText(0, entry.Detail);
            _items.Add(item);
        }
    }

    private TreeItem Heading(TreeItem parent, string text, Color color)
    {
        var item = Catalogue.CreateItem(parent);
        item.SetText(0, text); item.SetMetadata(0, -1); item.SetCustomColor(0, color);
        return item;
    }

    private void ChooseSelected()
    {
        var index = Catalogue.GetSelected()?.GetMetadata(0).AsInt32() ?? -1;
        if (index >= 0 && !ReferenceEquals(Entries[index], Selected)) Show(index);
    }

    private static void ToggleGroup(TreeItem? item)
    {
        if (item is not null && item.GetMetadata(0).AsInt32() < 0) item.Collapsed = !item.Collapsed;
    }

    /// <summary>Puts a catalogue line's model on the stage at rest, facing its front, and selects its line.</summary>
    public void Show(int index)
    {
        var entry = Entries[index];
        Selected = entry;
        Stage.Display(entry.Build());
        NameLabel.Text = entry.Name; DetailLabel.Text = entry.Detail;
        var item = _items[index];
        for (var parent = item.GetParent(); parent is not null; parent = parent.GetParent()) parent.Collapsed = false;
        if (!item.IsSelected(0)) { item.Select(0); Catalogue.ScrollToItem(item); }
        ShowAnimation();
    }

    /// <summary>Plays the model's next animation, back to the first after the last.</summary>
    public void NextAnimation()
    {
        if (Stage.Subject is not { Animations.Count: > 0 } subject) return;
        Stage.Play((Stage.Animation + 1) % subject.Animations.Count);
        ShowAnimation();
    }

    private void ShowAnimation()
    {
        var animations = Stage.Subject?.Animations ?? [];
        AnimationLabel.Text = animations.Count == 0 ? "No animations"
            : $"Animation {Stage.Animation + 1} of {animations.Count}: {animations[Stage.Animation]}";
    }

    /// <summary>Space plays the next animation, even while a button or the catalogue has focus.</summary>
    public bool HandleKey(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space }) return false;
        NextAnimation();
        return true;
    }

    private void Layout()
    {
        if (BackButton is null) return;
        const float margin = 24, listWidth = 320;
        Ui.Place(_title, margin, margin - 6, listWidth, 40);
        Ui.Place(Catalogue, margin, margin + 44, listWidth, Size.Y - margin * 3 - 44 - 44);
        Ui.Place(BackButton, margin, Size.Y - margin - 44, 120, 44);
        var stageX = margin * 2 + listWidth;
        Ui.Place(Stage, stageX, margin, Size.X - stageX - margin, Size.Y - margin * 2 - 30);
        Ui.Place(_hint, stageX, Size.Y - margin - 26, Size.X - stageX - margin, 26);
        _info.Position = new Vector2(stageX + 16, margin + 16);
        _info.Size = Vector2.Zero;
    }
}

/// <summary>The viewer's stage: the model on a floor disc sized to it, framed so it fits turned any way, under the hangar preview's lights.</summary>
public partial class ModelViewerStage : Control
{
    public ModelViewerSubject? Subject { get; private set; }
    /// <summary>The playing animation's index in <see cref="ModelViewerSubject.Animations"/>.</summary>
    public int Animation { get; private set; }
    /// <summary>The turn the right-drag has given the model, in radians from front-on.</summary>
    public float Yaw { get; private set; }
    private Node3D _world = null!, _turntable = null!;
    private Camera3D _camera = null!;
    private MeshInstance3D _floor = null!, _ring = null!;
    private float _time, _springFrom, _springTime = -1;
    private readonly Dictionary<Cue, AudioStreamPlayer> _sounds = [];
    /// <summary>The loops sounding for the model, for tests.</summary>
    public IReadOnlyDictionary<Cue, AudioStreamPlayer> Sounds => _sounds;
    private const float FloorThickness = .4f;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore; ClipContents = true;
        var surface = new NativeViewportContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(surface);
        var viewport = new SubViewport { OwnWorld3D = true, TransparentBg = true, GuiDisableInput = true,
            Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible, HandleInputLocally = false };
        surface.AddChild(viewport); _world = new Node3D(); viewport.AddChild(_world);
        _camera = new Camera3D { Current = true, Fov = 32, Near = .3f, Far = 3000 };
        _world.AddChild(_camera);
        _world.AddChild(new WorldEnvironment { Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.ClearColor,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("c5cec0"), AmbientLightEnergy = .7f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic
        } });
        _world.AddChild(new DirectionalLight3D { RotationDegrees = new(-42, -32, 0), LightEnergy = 1.5f });
        _world.AddChild(new DirectionalLight3D { RotationDegrees = new(-20, 145, 0), LightColor = new("a4bec9"), LightEnergy = .7f });
        // A unit disc and ring, scaled to each model's footprint.
        _floor = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 64 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new("26302b"), Roughness = .9f } };
        _world.AddChild(_floor);
        var ring = new ImmediateMesh();
        ring.SurfaceBegin(Mesh.PrimitiveType.Lines, new StandardMaterial3D
            { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = MechModel.TeamColor(CombatSide.Friendly) });
        for (var i = 0; i < 64; i++)
            foreach (var angle in new[] { i * Mathf.Tau / 64, (i + 1) * Mathf.Tau / 64 })
                ring.SurfaceAddVertex(new(Mathf.Cos(angle) * .94f, 0, Mathf.Sin(angle) * .94f));
        ring.SurfaceEnd(); _ring = new MeshInstance3D { Mesh = ring }; _world.AddChild(_ring);
        _turntable = new Node3D { Name = "Turntable" }; _world.AddChild(_turntable);
        Resized += Frame; Frame();
    }

    /// <summary>Replaces the model on the stage, front-on and at rest.</summary>
    public void Display(ModelViewerSubject subject)
    {
        if (Subject is not null) { _turntable.RemoveChild(Subject.Root); Subject.Root.QueueFree(); }
        Subject = subject; _turntable.AddChild(subject.Root);
        Yaw = 0; _springTime = -1; _turntable.Rotation = Vector3.Zero;
        Play(0);
        Frame();
    }

    public void Play(int animation)
    {
        if (Subject is null) return;
        Animation = Subject.Animations.Count == 0 ? 0 : Math.Clamp(animation, 0, Subject.Animations.Count - 1);
        _time = 0;
        Subject.Begin(Animation);
    }

    /// <summary>Turns the model by a horizontal drag distance in pixels, as the hangar blueprint turns.</summary>
    public void Spin(float pixels)
    {
        if (Subject is null) return;
        _springTime = -1; Yaw += Mathf.DegToRad(pixels * MechPreview.SpinDegreesPerPixel); _turntable.Rotation = new(0, Yaw, 0);
    }

    /// <summary>Eases the model back to front-on by the shorter direction.</summary>
    public void ReleaseSpin()
    {
        Yaw = Mathf.Wrap(Yaw, -Mathf.Pi, Mathf.Pi); _springFrom = Yaw; _springTime = Yaw == 0 ? -1 : 0;
    }

    private void Frame()
    {
        if (_camera is null) return;
        var bounds = Subject?.FrameBounds ?? new Aabb(new Vector3(-3, 0, -3), new Vector3(6, 10, 6));
        var reach = 0f;
        for (var corner = 0; corner < 8; corner++)
        {
            var point = bounds.GetEndpoint(corner);
            reach = Math.Max(reach, new Vector2(point.X, point.Z).Length());
        }
        var radius = reach * 1.12f + .5f;
        _floor.Scale = new Vector3(radius, FloorThickness, radius); _floor.Position = new(0, -FloorThickness / 2 - .02f, 0);
        _ring.Scale = new Vector3(radius, 1, radius); _ring.Position = new(0, .02f, 0);
        var aspect = Math.Max(.1f, Size.X / Math.Max(1, Size.Y));
        var target = new Vector3(0, bounds.GetCenter().Y, 0);
        var direction = new Vector3(.42f, .30f, -.86f).Normalized();
        var right = Vector3.Up.Cross(direction).Normalized(); var up = direction.Cross(right);
        var tangent = Mathf.Tan(Mathf.DegToRad(_camera.Fov / 2));
        var distance = 0f;
        void Fit(Vector3 point)
        {
            var relative = point - target;
            distance = Math.Max(distance, relative.Dot(direction) + Math.Max(
                Math.Abs(relative.Dot(right)) / (tangent * aspect), Math.Abs(relative.Dot(up)) / tangent));
        }
        // The model can be turned any way, so fit every orientation of it, and the floor.
        for (var angle = 0; angle < 32; angle++)
        {
            for (var corner = 0; corner < 8; corner++) Fit(bounds.GetEndpoint(corner).Rotated(Vector3.Up, angle * Mathf.Tau / 32));
            Fit(new Vector3(Mathf.Cos(angle * Mathf.Tau / 32) * radius, -FloorThickness, Mathf.Sin(angle * Mathf.Tau / 32) * radius));
        }
        _camera.Position = target + direction * (distance * 1.08f + 1);
        _camera.LookAt(target);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || Subject is null) { Silence(); return; }
        if (_springTime >= 0)
        {
            _springTime = Math.Min(MechPreview.SpringBackSeconds, _springTime + (float)delta);
            var t = _springTime / MechPreview.SpringBackSeconds;
            Yaw = _springFrom * (1 - t * t * (3 - 2 * t)); _turntable.Rotation = new(0, Yaw, 0);
            if (t >= 1) { Yaw = 0; _springTime = -1; }
        }
        _time += (float)delta;
        if (Subject.Animations.Count > 0) Subject.Animate(Animation, _time, (float)delta);
        Sound();
    }

    /// <summary>Plays the loops the model sounds now, flat since the stage has no battlefield listener, and stops the rest.</summary>
    private void Sound()
    {
        var wanted = Subject is { Animations.Count: > 0 } subject ? subject.Sounds(Animation, _time).ToArray() : [];
        foreach (var cue in _sounds.Keys.Where(cue => wanted.All(item => item.Cue != cue)).ToArray()) { _sounds[cue].QueueFree(); _sounds.Remove(cue); }
        foreach (var (cue, pitch, volume) in wanted)
        {
            if (!_sounds.TryGetValue(cue, out var player))
            {
                if (SoundPlayer.For(this)?.FlatLoop(cue) is not { } created) continue;
                AddChild(created); created.Play(); _sounds[cue] = player = created;
            }
            player.PitchScale = Math.Max(.05f, pitch); player.VolumeDb = SoundBank.Cues[cue].VolumeDb + volume;
        }
    }

    private void Silence()
    {
        foreach (var player in _sounds.Values) player.QueueFree();
        _sounds.Clear();
    }

    public override void _ExitTree() => Silence();
}
