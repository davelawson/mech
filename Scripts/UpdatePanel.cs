using Godot;

namespace Mech;

public enum UpdatePhase { Closed, Checking, UpToDate, Available, Preparing, Ready, Starting, Failed }

/// <summary>Main menu Update: checks for a newer version and, in a Windows build, downloads it and offers to restart into it.</summary>
public partial class UpdatePanel : Control
{
    public event Action? Closed;
    /// <summary>The player chose to restart into the prepared version; unsaved changes are still to be settled.</summary>
    public event Action? RestartRequested;
    /// <summary>The new version is running and waiting for this game to exit.</summary>
    public event Action? ReadyToExit;
    public Updater Updater { get; set; } = null!;
    /// <summary>Starts a process, returning its id or -1. Tests substitute this, the process checks and the page opener.</summary>
    public Func<string, string[], int> StartProcess { get; set; } = UpdateBuild.Start;
    public Func<int, bool> IsRunning { get; set; } = OS.IsProcessRunning;
    public Action<int> Kill { get; set; } = pid => OS.Kill(pid);
    public Action<string> OpenPage { get; set; } = url => OS.ShellOpen(url);
    public TimeSpan ReadyPatience { get; set; } = UpdateInstaller.ReadyPatience;
    public UpdatePhase Phase { get; private set; }
    public string Body => _body.Text;
    public ProgressBar Progress { get; private set; } = null!;
    public IReadOnlyList<Button> Buttons => _buttons.GetChildren().OfType<Button>().Where(button => !button.IsQueuedForDeletion()).ToArray();
    private Label _body = null!;
    private HBoxContainer _buttons = null!;
    private PanelContainer _panel = null!;
    private CancellationTokenSource? _cancel;
    private Task<UpdateManifest?>? _check;
    private Task? _prepare;
    private UpdateManifest? _manifest;
    private (int Pid, string Token, ulong Until) _helper;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0, 0, 0, .78f), MouseFilter = MouseFilterEnum.Stop };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);
        _panel = new PanelContainer();
        _panel.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, Ui.Gold, 2));
        AddChild(_panel);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 16);
        _panel.AddChild(content);
        Ui.Label(content, "Update", 24, Ui.Gold);
        _body = Ui.Label(content, "", 16);
        _body.VerticalAlignment = VerticalAlignment.Top;
        _body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _body.SizeFlagsVertical = SizeFlags.ExpandFill;
        Progress = new ProgressBar { MaxValue = 1, Step = 0, CustomMinimumSize = new Vector2(0, 28) };
        content.AddChild(Progress);
        _buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        _buttons.AddThemeConstantOverride("separation", 12);
        content.AddChild(_buttons);
        Resized += Layout;
        Hide();
    }

    /// <summary>Begins a check. Nothing is asked of the server before this.</summary>
    public void Begin()
    {
        Stop();
        _cancel = new();
        _check = Run(token => Updater.CheckAsync(token));
        ShowPhase(UpdatePhase.Checking, "Checking for a newer version…", Cancelling());
    }

    private Task<T> Run<T>(Func<CancellationToken, Task<T>> work) { var token = _cancel!.Token; return Task.Run(() => work(token)); }

    /// <summary>The last install failed and the old version was put back.</summary>
    public void ShowInstallFailure(string message) { Stop(); Fail(message); }

    public void RequestBack()
    {
        // The new version is already starting, and nothing is left to cancel.
        if (Phase == UpdatePhase.Starting) return;
        Close();
    }

    /// <summary>Abandons whatever is under way; a partial download stays on disk for the next time.</summary>
    public void Stop()
    {
        _cancel?.Cancel(); _cancel = null;
        // A cancelled task may still fail; nobody is left to tell.
        Observe(_check); Observe(_prepare);
        _check = null; _prepare = null; Phase = UpdatePhase.Closed;
    }

    private static void Observe(Task? task) => task?.ContinueWith(done => _ = done.Exception, TaskContinuationOptions.OnlyOnFaulted);

    private void Close() { Stop(); Closed?.Invoke(); }

    public override void _ExitTree() => Stop();

    public override void _Process(double delta)
    {
        switch (Phase)
        {
            case UpdatePhase.Checking when _check is { IsCompleted: true } check:
                _check = null;
                if (check.IsCompletedSuccessfully) Checked(check.Result); else Fail(check.Exception);
                break;
            case UpdatePhase.Preparing when _prepare is { IsCompleted: true } prepare:
                _prepare = null;
                if (prepare.IsCompletedSuccessfully)
                    ShowPhase(UpdatePhase.Ready, $"Version {_manifest!.Version} is ready to install. The game restarts to finish.",
                        Cancelling(), new DialogAction("Restart now", () => RestartRequested?.Invoke()));
                else Fail(prepare.Exception);
                break;
            case UpdatePhase.Preparing: ShowProgress(); break;
            case UpdatePhase.Starting: PollHelper(); break;
        }
    }

    private void Checked(UpdateManifest? manifest)
    {
        _manifest = manifest;
        var close = new DialogAction("Close", Close);
        if (manifest is null) ShowPhase(UpdatePhase.UpToDate, $"This is the latest version, {Updater.Settings.Current}.", close);
        else if (!Updater.Settings.HasDownload) ShowPhase(UpdatePhase.Available, $"Version {manifest.Version} is available, but not yet for macOS.", close);
        else if (Updater.Settings.Install is null)
            ShowPhase(UpdatePhase.Available, $"Version {manifest.Version} is available. This build can't update itself.", close, PageAction());
        else
        {
            _prepare = Run(async token => { await Updater.PrepareAsync(manifest, token); return true; });
            ShowPhase(UpdatePhase.Preparing, "", Cancelling());
            ShowProgress();
        }
    }

    private void ShowProgress()
    {
        var (step, done, total) = Updater.Progress;
        Progress.Value = total > 0 ? (double)done / total : 0;
        var versions = $"Updating from version {Updater.Settings.Current} to {_manifest!.Version}.";
        _body.Text = versions + "\n\n" + step switch
        {
            UpdateStep.Downloading => $"Downloading: {Updater.Size(done)} of {Updater.Size(_manifest.Size)}",
            UpdateStep.Verifying => "Checking the download…",
            _ => "Unpacking…",
        };
    }

    /// <summary>Starts the unpacked new version without a window; once it says it is running, this game may exit.</summary>
    public void StartInstall()
    {
        var folder = new UpdateFolder(Updater.Settings.Install!);
        var token = Guid.NewGuid().ToString("N");
        ShowPhase(UpdatePhase.Starting, $"Starting version {_manifest!.Version}…");
        int pid;
        try { pid = StartProcess(System.IO.Path.Combine(folder.Staged, UpdateFolder.Executable), UpdateInstaller.Arguments(System.Environment.ProcessId, token)); }
        catch (Exception error) when (UpdateFolder.IsFileError(error)) { pid = -1; }
        Updater.Settings.Log.Write($"Started the installer as process {pid}.");
        if (pid <= 0) { Fail(NotStarted); return; }
        _helper = (pid, token, Time.GetTicksMsec() + (ulong)ReadyPatience.TotalMilliseconds);
    }

    private const string NotStarted = "The new version could not be started, so nothing was installed.";

    private void PollHelper()
    {
        if (System.IO.File.Exists(new UpdateFolder(Updater.Settings.Install!).Ready(_helper.Token)))
        {
            Updater.Settings.Log.Write("The new version is running; exiting.");
            Phase = UpdatePhase.Closed; ReadyToExit?.Invoke();
        }
        else if (!IsRunning(_helper.Pid)) Fail(NotStarted);
        else if (Time.GetTicksMsec() >= _helper.Until)
        {
            // It must not replace files under a game that stays open.
            Kill(_helper.Pid); Fail(NotStarted);
        }
    }

    private void Fail(AggregateException? error) => Fail(error?.GetBaseException() is UpdateException known ? known.Message
        : $"The update failed: {error?.GetBaseException().Message}");

    private void Fail(string message)
    {
        Updater.Settings.Log.Write($"Shown: {message}");
        var close = new DialogAction("Close", Close);
        var body = $"{message}\n\nDetails are in {Updater.Settings.Log.Path}";
        if (Updater.Settings.HasDownload) ShowPhase(UpdatePhase.Failed, body, close, PageAction());
        else ShowPhase(UpdatePhase.Failed, body, close);
    }

    private DialogAction Cancelling() => new("Cancel", Close);
    private DialogAction PageAction() => new("Open download page", () => OpenPage(Updater.Settings.PageUrl));

    private void ShowPhase(UpdatePhase phase, string body, params DialogAction[] actions)
    {
        Phase = phase; _body.Text = body;
        Progress.Visible = phase == UpdatePhase.Preparing; Progress.Value = 0;
        foreach (var child in _buttons.GetChildren()) { _buttons.RemoveChild(child); child.QueueFree(); }
        foreach (var action in actions)
        {
            var button = Ui.Button(_buttons, action.Text);
            button.CustomMinimumSize = new Vector2(120, 44);
            if (action.Text is "Close" or "Cancel") Ui.Sound(button, Cue.UiCancel);
            button.Pressed += action.Execute;
        }
        Layout();
        if (Visible) Buttons.FirstOrDefault()?.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Layout()
    {
        if (_panel is null) return;
        var width = Math.Min(660, Size.X - 48);
        var height = Math.Min(320, Size.Y - 48);
        Ui.Place(_panel, (Size.X - width) / 2, (Size.Y - height) / 2, width, height);
    }
}
