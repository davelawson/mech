using Godot;

namespace Mech;

/// <summary>What the running build is to the updater: its version, whether it can replace itself, and how it starts processes.</summary>
public static class UpdateBuild
{
    /// <summary>A development build's release address, for trying the updater against another server: <c>--update-url=</c>.</summary>
    private const string UrlArgument = "--update-url=";

    public static bool Exported => OS.HasFeature("template");
    public static string Directory => System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? "";
    public static UpdateLog Log => new(System.IO.Path.GetFullPath(System.IO.Path.Combine(OS.GetUserDataDir(), "update.log")));

    public static UpdateSettings Settings()
    {
        BuildVersion.TryParse(MainMenuScreen.Version, out var current);
        // Only a Windows export laid out as its archive is replaced: never a development build, nor a renamed or repacked one.
        var install = Exported && OS.HasFeature("windows")
            && System.IO.Path.GetFileName(OS.GetExecutablePath()).Equals(UpdateFolder.Executable, StringComparison.OrdinalIgnoreCase)
            && UpdateFolder.HoldsGame(Directory) ? Directory : null;
        var releases = Exported ? null : OS.GetCmdlineUserArgs().FirstOrDefault(item => item.StartsWith(UrlArgument))?[UrlArgument.Length..];
        return new(releases ?? UpdateSettings.DefaultReleases, UpdateKey.Public, current, install, Log, HasDownload: !OS.HasFeature("macos"));
    }

    /// <summary>Starts a game, returning its process or -1. Godot's own call is used because .NET's lets the child inherit this game's
    /// open files on Windows, and a lingering handle to <c>Mech.pck</c> keeps it from being replaced.</summary>
    public static int Start(string executable, params string[] arguments)
    {
        // The child starts in its own folder: a folder some process works in cannot be deleted on Windows.
        var before = System.IO.Directory.GetCurrentDirectory();
        try
        {
            System.IO.Directory.SetCurrentDirectory(System.IO.Path.GetDirectoryName(executable)!);
            return OS.CreateProcess(executable, arguments);
        }
        finally { System.IO.Directory.SetCurrentDirectory(before); }
    }
}
