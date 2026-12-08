using System.Diagnostics;

namespace Mech;

/// <summary>
/// Replaces the installed game's files with the staged ones. It runs in the staged new version's own process, started without a
/// window by the old game, because a running game's files cannot be replaced on Windows. Linux could,
/// but shares the steps: a new version that cannot run then never replaces anything. Engine-free.
/// </summary>
public sealed class UpdateInstaller(UpdateFolder folder, UpdateLog log)
{
    /// <summary>User arguments of the installing process: <c>--install-update --pid=N --token=T</c>.</summary>
    public const string Flag = "--install-update";
    /// <summary>How long the old game waits for the new one to say it is running.</summary>
    public static readonly TimeSpan ReadyPatience = TimeSpan.FromSeconds(20);
    /// <summary>How long the old game may take to exit.</summary>
    public TimeSpan ExitPatience { get; init; } = TimeSpan.FromSeconds(60);
    public TimeSpan FilePatience { get; init; } = TimeSpan.FromSeconds(10);
    internal TimeSpan ExitPollInterval { get; init; } = TimeSpan.FromMilliseconds(100);
    internal TimeSpan FileRetryInterval { get; init; } = TimeSpan.FromMilliseconds(200);
    /// <summary>Moves a file or folder of the game. Tests substitute failures.</summary>
    public Action<string, string> Move { get; init; } = MoveAny;

    public static string[] Arguments(int pid, string token) => ["--headless", "--", Flag, $"--pid={pid}", $"--token={token}"];

    /// <summary>The old game's process and token, when these user arguments ask for an install.</summary>
    public static (int Pid, string Token)? Parse(IReadOnlyList<string> arguments)
    {
        if (!arguments.Contains(Flag)) return null;
        string? Value(string name) => arguments.FirstOrDefault(item => item.StartsWith(name, StringComparison.Ordinal))?[name.Length..];
        return int.TryParse(Value("--pid="), out var pid) && Value("--token=") is { Length: 32 } token && token.All(char.IsAsciiHexDigit)
            ? (pid, token) : null;
    }

    /// <summary>Signals the old game, waits for it to exit and replaces its files with the staged ones. Returns whether the installed
    /// game should be started: true after a replacement or a restored failure, false when the old game never exited.</summary>
    public bool Run(int pid, string token, BuildVersion version)
    {
        log.Write($"Installing {version} into {folder.Install}.");
        // Held open before signalling, so the number cannot come to mean another process.
        using var old = Find(pid);
        File.WriteAllText(folder.Ready(token), version.ToString());
        if (old is not null && !Exited(old))
        {
            log.Write("The old version did not exit; nothing was replaced.");
            return false;
        }
        try { Replace(version); }
        catch (Exception error)
        {
            log.Write($"Install failed: {error}");
            try
            {
                File.WriteAllText(folder.Failure, $"Version {version} could not be installed, so the game's files were put back.\n\n{error.Message}\n\nClose any other copy of the game and update again.");
            }
            catch (Exception failure) when (UpdateFolder.IsFileError(failure)) { }
        }
        return true;
    }

    private static Process? Find(int pid)
    {
        try { var process = Process.GetProcessById(pid); _ = process.SafeHandle; return process; }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException) { return null; }
    }

    private bool Exited(Process old)
    {
        if (!OperatingSystem.IsLinux()) return old.WaitForExit(ExitPatience);
        // A game whose launcher has not collected it yet still counts as a process, but it runs nothing.
        var until = DateTime.UtcNow + ExitPatience;
        while (true)
        {
            if (UpdateFolder.ReadText($"/proc/{old.Id}/stat") is not { Length: > 0 } stat || stat[(stat.LastIndexOf(')') + 1)..].TrimStart() is ['Z' or 'X', ..]) return true;
            if (DateTime.UtcNow >= until) return false;
            Thread.Sleep(ExitPollInterval);
        }
    }

    /// <summary>Swaps the staged game in, or puts everything back and throws.</summary>
    public void Replace(BuildVersion version)
    {
        if (!folder.Platform.HoldsGame(folder.Staged)) throw new UpdateException("The downloaded update is missing game files.");
        // Copying is the slow part, and disturbs nothing; the swap after it only renames.
        UpdateFolder.DeleteDirectory(folder.Incoming);
        foreach (var name in folder.Platform.GameFiles) CopyAny(Path.Combine(folder.Staged, name), Path.Combine(folder.Incoming, name));
        File.Delete(folder.InstalledMarker);
        UpdateFolder.DeleteDirectory(folder.Backup);
        Directory.CreateDirectory(folder.Backup);
        File.WriteAllText(folder.Readme, ReadmeText(folder.Platform));
        var saved = new List<string>();
        var placed = new List<string>();
        try
        {
            foreach (var name in folder.Platform.GameFiles)
            {
                var installed = Path.Combine(folder.Install, name);
                if (!Exists(installed)) continue;
                UpdateFolder.Retry(() => Move(installed, Path.Combine(folder.Backup, name)), FilePatience, FileRetryInterval);
                saved.Add(name);
            }
            foreach (var name in folder.Platform.GameFiles)
            {
                UpdateFolder.Retry(() => Move(Path.Combine(folder.Incoming, name), Path.Combine(folder.Install, name)), FilePatience, FileRetryInterval);
                placed.Add(name);
            }
            File.WriteAllText(folder.InstalledMarker, version.ToString());
        }
        catch (Exception error)
        {
            log.Write($"Putting the old files back: {error.Message}");
            foreach (var name in placed) UpdateFolder.Retry(() => Move(Path.Combine(folder.Install, name), Path.Combine(folder.Incoming, name)), FilePatience, FileRetryInterval);
            foreach (var name in saved) UpdateFolder.Retry(() => Move(Path.Combine(folder.Backup, name), Path.Combine(folder.Install, name)), FilePatience, FileRetryInterval);
            // Nothing is left to recover by hand.
            File.Delete(folder.Readme); UpdateFolder.DeleteDirectory(folder.Backup); UpdateFolder.DeleteDirectory(folder.Incoming);
            throw;
        }
        log.Write($"Installed {version}.");
    }

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    private static void MoveAny(string from, string to)
    {
        if (Directory.Exists(from)) Directory.Move(from, to);
        else File.Move(from, to);
    }

    private static void CopyAny(string from, string to)
    {
        if (!Directory.Exists(from)) { Directory.CreateDirectory(Path.GetDirectoryName(to)!); File.Copy(from, to, true); return; }
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            CopyAny(file, Path.Combine(to, Path.GetRelativePath(from, file)));
    }

    private static string ReadmeText(UpdatePlatform platform) => $"""
        Mech was replacing its files when this was written. If the game starts, you can delete this "update" folder.

        If the game does not start, the update was interrupted. To go back to the old version, do this for each of these that is in the
        "backup" folder: {string.Join(", ", platform.GameFiles)}
          1. In the folder above this one, delete the one with the same name, if there is one.
          2. Move the one in "backup" to the folder above this one.

        Or download the whole game again and extract it over the old one:
          https://github.com/davelawson/mech/releases/latest
        Saved games are kept elsewhere and are not affected.
        """;
}
