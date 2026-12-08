using Godot;

namespace Mech.Tests;

public partial class SmokeTests
{
    private async Task UpdateReaches(UpdatePhase phase)
    {
        var until = Time.GetTicksMsec() + 10_000;
        while (_app.Update.Phase != phase && Time.GetTicksMsec() < until) await Frames();
        Check(_app.Update.Phase == phase, $"Update reaches {phase} (it is {_app.Update.Phase}: {_app.Update.Body})");
        await Frames();
    }

    private Button UpdateButton(string text) => _app.Update.Buttons.Single(button => button.Text == text);

    private void UseUpdates(UpdateSettings settings) => _app.Updates = _app.Update.Updater = new Updater(settings);

    private async Task TestUpdateUi()
    {
        using var server = new UpdateServer();
        using var box = new UpdateChecks.Sandbox();
        var menu = _app.MainMenu;
        Check(_app.Updates.Settings is { Install: null, Releases: UpdateSettings.DefaultReleases }, "a development build replaces nothing");
        Check(menu.UpdateButton is { Visible: true, Disabled: false } && server.Requests.Length == 0, "Update is on the main menu and checks nothing unasked");
        var pages = new List<string>(); var restarts = 0;
        _app.Update.OpenPage = pages.Add;

        // Up to date, and a build that cannot replace itself.
        server.Publish("0.01.04", UpdateServer.GameArchive("new"));
        UseUpdates(box.Settings(server) with { Install = null });
        await Click(menu.UpdateButton); await UpdateReaches(UpdatePhase.UpToDate);
        Check(_app.Update.Visible && menu.Visible && _app.Update.Body.Contains("latest version, 0.01.04") && _app.Update.Buttons.Select(button => button.Text).SequenceEqual(["Close"]),
            "the latest version says so");
        await Capture("update-current");
        await Click(UpdateButton("Close"));
        Check(!_app.Update.Visible && _app.Navigation.CurrentScreen == CommandScreen.MainMenu && menu.UpdateButton.HasFocus(), "Close returns to the menu and its button");
        server.Publish("0.01.05", UpdateServer.GameArchive(UpdatePlatform.Windows, "new", 400_000));
        await Click(menu.UpdateButton); await UpdateReaches(UpdatePhase.Available);
        Check(_app.Update.Body == "Version 0.01.05 is available. This build can't update itself.", "a build that cannot update itself says so");
        await Click(UpdateButton("Open download page"));
        Check(pages.SequenceEqual([$"{server.Releases}/latest"]), "Open download page opens the latest release");
        await PressKey(Key.Escape);
        Check(!_app.Update.Visible && menu.Visible, "Escape closes Update");
        UseUpdates(box.Settings(server) with { Platform = null, Install = null });
        await Click(menu.UpdateButton); await UpdateReaches(UpdatePhase.Available);
        Check(_app.Update.Body == "Version 0.01.05 is available, but not yet for macOS." && _app.Update.Buttons.Count == 1, "macOS has no download yet");
        await RightClick(new Vector2(20, 20));
        Check(!_app.Update.Visible && menu.Visible, "right-click closes Update");

        // Downloading, cancelling and resuming.
        UseUpdates(box.Settings(server));
        server.CutAfter = 100_000; server.Stalls = true;
        await Click(menu.UpdateButton); await UpdateReaches(UpdatePhase.Preparing);
        var until = Time.GetTicksMsec() + 5000;
        while (_app.Update.Progress.Value <= 0 && Time.GetTicksMsec() < until) await Frames();
        Check(_app.Update.Progress is { Visible: true, Value: > 0 and < 1 } && _app.Update.Body.Contains("from version 0.01.04 to 0.01.05") && _app.Update.Body.Contains("Downloading"),
            "a newer version downloads at once, with its versions and progress");
        await Capture("update-downloading");
        await Click(UpdateButton("Cancel"));
        Check(!_app.Update.Visible && menu.Visible && box.Holds("old"), "Cancel stops the download");
        server.CutAfter = null; server.Stalls = false;
        await Delay(.2);
        await Click(menu.UpdateButton); await UpdateReaches(UpdatePhase.Ready);
        Check(server.Requests[^1].From > 0, "the next Update goes on from where it stopped");
        Check(_app.Update.Body.Contains("0.01.05 is ready") && _app.Update.Buttons.Select(button => button.Text).SequenceEqual(["Cancel", "Restart now"]) && !_app.Update.Progress.Visible,
            "a prepared update offers to restart");
        await Capture("update-ready");
        await Click(UpdateButton("Cancel"));
        Check(menu.Visible && !_app.Update.Visible && box.Holds("old"), "declining to restart installs nothing");

        // Restarting: the installer fails to start, exits early, never answers, then answers.
        (string File, string[] Arguments)? started = null;
        var pid = -1; var running = true; var killed = 0;
        _app.Update.StartProcess = (file, arguments) => { started = (file, arguments); return pid; };
        _app.Update.IsRunning = _ => running; _app.Update.Kill = _ => killed++;
        _app.Update.ReadyPatience = TimeSpan.FromSeconds(.4);
        async Task Restart()
        {
            var downloads = server.Requests.Count(request => request.Path.EndsWith(".zip"));
            await Click(menu.UpdateButton); await UpdateReaches(UpdatePhase.Ready);
            Check(server.Requests.Count(request => request.Path.EndsWith(".zip")) == downloads, "a prepared update goes straight to the restart question");
            await Click(UpdateButton("Restart now"));
        }
        await Restart(); await UpdateReaches(UpdatePhase.Failed);
        Check(started is { } first && first.File == System.IO.Path.Combine(box.Folder.Staged, "Mech.exe") && UpdateInstaller.Parse(first.Arguments[2..])?.Pid == System.Environment.ProcessId,
            "restarting starts the unpacked game to install over this one");
        Check(_app.Update.Body.Contains("could not be started") && _app.Update.Body.Contains(box.Log.Path) && UpdateButton("Open download page").Visible, "a failure names the log and offers the download page");
        await Capture("update-failed");
        await Click(UpdateButton("Close"));
        pid = 4242; running = false;
        await Restart(); await UpdateReaches(UpdatePhase.Failed); await Click(UpdateButton("Close"));
        Check(killed == 0, "an installer that exited is not killed");
        running = true;
        await Restart(); await UpdateReaches(UpdatePhase.Starting);
        await PressKey(Key.Escape);
        Check(_app.Update is { Visible: true, Phase: UpdatePhase.Starting }, "a starting install cannot be backed out of");
        await UpdateReaches(UpdatePhase.Failed);
        Check(killed == 1 && box.Holds("old"), "an installer that never answers is stopped and the game stays open");
        await Click(UpdateButton("Close"));
        await TestUpdateFailures(server, box);

        // Unsaved changes come before the restart; only then does the installer start.
        await Click(menu.NewButton); await FinishDraft();
        _app.State.AdvanceOneDay(); _app.ShowMainMenu(); await Frames();
        Check(_app.HasUnsavedChanges && !menu.UpdateButton.Disabled, "Update stays available with a company in memory");
        started = null;
        await Restart();
        Check(_app.UnsavedDialog.Visible && !_app.Update.Visible && started is null, "unsaved changes are settled before the restart");
        DialogButton("Cancel").EmitSignal(BaseButton.SignalName.Pressed); await Frames();
        Check(menu.Visible && !_app.Update.Visible && !_app.UnsavedDialog.Visible && started is null && box.Folder.IsStaged((await _app.Updates.CheckAsync(CancellationToken.None))!),
            "keeping the changes returns to the menu and keeps the download");
        _app.Update.ReadyPatience = TimeSpan.FromSeconds(20);
        _app.Update.ReadyToExit += () => restarts++;
        var quits = _app.QuitForUpdate; var quit = 0; _app.QuitForUpdate = () => quit++;
        await Restart();
        DialogButton("Restart Without Saving").EmitSignal(BaseButton.SignalName.Pressed); await Frames();
        Check(started is not null && _app.Update is { Visible: true, Phase: UpdatePhase.Starting } && quit == 0, "the game stays open until the new version answers");
        System.IO.File.WriteAllText(box.Folder.Ready(UpdateInstaller.Parse(started!.Value.Arguments[2..])!.Value.Token), "0.01.05");
        await UpdateReaches(UpdatePhase.Closed);
        Check(quit == 1 && restarts == 1, "the game exits once the new version is running");
        _app.QuitForUpdate = quits;
    }

    private async Task TestUpdateFailures(UpdateServer server, UpdateChecks.Sandbox box)
    {
        UseUpdates(box.Settings(server) with { Releases = "http://127.0.0.1:1" });
        await Click(_app.MainMenu.UpdateButton); await UpdateReaches(UpdatePhase.Failed);
        Check(_app.Update.Body.Contains("could not be reached") && UpdateButton("Open download page").Visible, "an unreachable server is reported");
        await Click(UpdateButton("Close"));
        UseUpdates(box.Settings(server) with { PublicKey = "" });
        await Click(_app.MainMenu.UpdateButton); await UpdateReaches(UpdatePhase.Failed);
        Check(_app.Update.Body.Contains("no update key"), "a build without a key trusts nothing");
        await Click(UpdateButton("Close"));

        using (var linux = new UpdateChecks.Sandbox(UpdatePlatform.Linux))
        using (var linuxServer = new UpdateServer())
        {
            var before = _app.Update.StartProcess; string? started = null;
            _app.Update.StartProcess = (file, _) => { started = file; return -1; };
            linuxServer.Publish("0.01.05", UpdateServer.GameArchive(UpdatePlatform.Linux, "new"), platform: UpdatePlatform.Linux);
            UseUpdates(linux.Settings(linuxServer));
            await Click(_app.MainMenu.UpdateButton); await UpdateReaches(UpdatePhase.Ready);
            await Click(UpdateButton("Restart now")); await UpdateReaches(UpdatePhase.Failed);
            Check(started == System.IO.Path.Combine(linux.Folder.Staged, "Mech.x86_64"), "a Linux build starts its own unpacked game");
            await Click(UpdateButton("Close"));
            _app.Update.StartProcess = before;
        }

        UseUpdates(box.Settings(server));
        System.IO.File.WriteAllText(box.Folder.Failure, "It did not work.");
        _app.FinishUpdate(); await Frames();
        Check(_app.Update is { Visible: true, Phase: UpdatePhase.Failed } && _app.Update.Body.Contains("It did not work."), "a restored version says why the install failed");
        await Click(UpdateButton("Close"));
        _app.FinishUpdate(); await Frames();
        Check(!_app.Update.Visible && _app.MainMenu.Visible, "an install failure is told once");
    }

    private async Task TestUpdateInSession()
    {
        Check(ProjectSettings.GetSetting("application/run/main_scene").AsString() == "res://Scenes/Startup.tscn" && UpdateBuild.Settings().Install is null,
            "the game starts through the install check");
        _app.ShowMainMenu(); await Frames();
        _app.HostTransport = (_, _) => new NetworkChecks.MemoryNetwork().Leader;
        _app.RouterPortOpener = _ => Task.FromResult<IDisposable?>(null); _app.PublicAddressLookup = () => Task.FromResult<string?>(null);
        await Click(_app.MainMenu.HostButton);
        Check(_app.Lobby.Visible, "hosting opens the lobby");
        _app.Lobby.NameInput.Text = "Dave"; _app.Lobby.NameInput.EmitSignal(LineEdit.SignalName.TextChanged, "Dave");
        await Click(_app.Lobby.ConfirmButton);
        Check(_app.InSession, "a co-op session begins");
        _app.ShowMainMenu(); await Frames();
        Check(_app.MainMenu.UpdateButton.Disabled && _app.MainMenu.UpdateButton.TooltipText.Contains("co-op"), "Update is disabled during a co-op game");
        _app.ShowUpdate(); await Frames();
        Check(!_app.Update.Visible, "a co-op game cannot open Update");
    }
}
