using Godot;

namespace Mech;

/// <summary>The first scene: opens the game, or, in a process started to install an update, replaces the old version and starts the
/// new one.</summary>
public partial class Startup : Node
{
    private Task<bool>? _install;
    private UpdateFolder? _folder;

    public override void _Ready()
    {
        var arguments = OS.GetCmdlineUserArgs();
        if (!arguments.Contains(UpdateInstaller.Flag))
        {
            AudioSettings.Load(ProjectSettings.GlobalizePath("user://settings.cfg")).Apply();
            var intro = new LaunchIntro();
            intro.Finished += () => GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://Scenes/Command.tscn");
            AddChild(intro);
            return;
        }
        var log = UpdateBuild.Log;
        _folder = UpdateBuild.Exported && UpdateBuild.Platform is { } platform ? UpdateFolder.OfStaged(UpdateBuild.Directory, platform) : null;
        if (_folder is not { } folder || UpdateInstaller.Parse(arguments) is not { } request || !BuildVersion.TryParse(MainMenuScreen.Version, out var version))
        {
            log.Write("Asked to install an update, but this is not an unpacked one.");
            GetTree().Quit(1); return;
        }
        _install = Task.Run(() => new UpdateInstaller(folder, log).Run(request.Pid, request.Token, version));
    }

    public override void _Process(double delta)
    {
        if (_install is not { IsCompleted: true } install || _folder is null) return;
        _install = null;
        if (install.IsFaulted) UpdateBuild.Log.Write($"Install failed: {install.Exception!.GetBaseException()}");
        // This process leaves its own folder so that the new version can delete it.
        System.IO.Directory.SetCurrentDirectory(_folder.Install);
        if (install is { IsCompletedSuccessfully: true, Result: true }
            && UpdateBuild.Start(_folder.Executable) <= 0)
            UpdateBuild.Log.Write("The installed game could not be started.");
        GetTree().Quit();
    }
}
