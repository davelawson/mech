using Godot;

namespace Mech;

public partial class MainMenuScreen : Control
{
    [Signal] public delegate void NewRequestedEventHandler();
    [Signal] public delegate void ResumeRequestedEventHandler();
    public Button ResumeButton { get; private set; } = null!;
    [Signal] public delegate void LoadRequestedEventHandler();
    [Signal] public delegate void QuitRequestedEventHandler();
    [Signal] public delegate void HostRequestedEventHandler();
    [Signal] public delegate void JoinRequestedEventHandler();
    [Signal] public delegate void AudioRequestedEventHandler();
    [Signal] public delegate void ModelViewerRequestedEventHandler();
    [Signal] public delegate void UpdateRequestedEventHandler();
    public Button UpdateButton { get; private set; } = null!;
    public Button AudioButton { get; private set; } = null!;
    public Button ModelViewerButton { get; private set; } = null!;
    public Button HostButton { get; private set; } = null!;
    public Button JoinButton { get; private set; } = null!;
    public Button NewButton { get; private set; } = null!;
    public Button LoadButton { get; private set; } = null!;
    public Button QuitButton { get; private set; } = null!;
    public Label VersionLabel { get; private set; } = null!;
    /// <summary>The build version, 0.feature.build; empty in a project never exported.</summary>
    public static string Version => ProjectSettings.GetSetting("application/config/version", "").AsString();
    private VBoxContainer _menu = null!;

    public override void _Ready()
    {
        var background = new ColorRect { Color = Ui.Background, MouseFilter = MouseFilterEnum.Ignore };
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(background);
        _menu = new VBoxContainer();
        _menu.AddThemeConstantOverride("separation", 16);
        AddChild(_menu);
        var title = Ui.Label(_menu, "M E C H", 48, Ui.Gold);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        var subtitle = Ui.Label(_menu, "MERCENARY COMMAND  ·  3025", 13, Ui.Muted);
        subtitle.HorizontalAlignment = HorizontalAlignment.Center;
        // Stamped into project.godot by each export (scripts/mech), so a build shows the version in its archive's name.
        VersionLabel = Ui.Label(_menu, Version is { Length: > 0 } version ? $"Version {version}" : "", 12, Ui.Muted);
        VersionLabel.HorizontalAlignment = HorizontalAlignment.Center; VersionLabel.Visible = VersionLabel.Text.Length > 0;
        ResumeButton = Ui.Button(_menu, "Resume"); ResumeButton.Pressed += () => EmitSignal(SignalName.ResumeRequested); ResumeButton.Hide();
        NewButton = Ui.Button(_menu, "New Company");
        NewButton.Pressed += () => EmitSignal(SignalName.NewRequested);
        LoadButton = Ui.Button(_menu, "Load Game");
        LoadButton.Pressed += () => EmitSignal(SignalName.LoadRequested);
        HostButton = Ui.Button(_menu, "Host Co-op");
        HostButton.Pressed += () => EmitSignal(SignalName.HostRequested);
        JoinButton = Ui.Button(_menu, "Join Co-op");
        JoinButton.Pressed += () => EmitSignal(SignalName.JoinRequested);
        ModelViewerButton = Ui.Button(_menu, "Model Viewer");
        ModelViewerButton.Pressed += () => EmitSignal(SignalName.ModelViewerRequested);
        AudioButton = Ui.Button(_menu, "Audio");
        AudioButton.Pressed += () => EmitSignal(SignalName.AudioRequested);
        UpdateButton = Ui.Button(_menu, "Update");
        UpdateButton.Pressed += () => EmitSignal(SignalName.UpdateRequested);
        QuitButton = Ui.Button(_menu, "Quit");
        QuitButton.Pressed += () => EmitSignal(SignalName.QuitRequested);
        foreach (var button in new[] { ResumeButton, NewButton, LoadButton, HostButton, JoinButton, ModelViewerButton, AudioButton, UpdateButton, QuitButton }) button.CustomMinimumSize = new Vector2(0, 48);
        Resized += Layout;
        Layout();
    }

    private void Layout()
    {
        if (_menu is not null) Ui.Place(_menu, (Size.X - 360) / 2, Math.Max(24, (Size.Y - 720) / 2), 360, 720);
    }
}
