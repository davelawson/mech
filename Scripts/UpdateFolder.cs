namespace Mech;

/// <summary>The <c>update</c> folder inside the installation, where an update is downloaded, unpacked and swapped in.</summary>
public sealed class UpdateFolder(string install)
{
    public const string Name = "update";
    private const string StagedName = "staged";
    public const string Executable = "Mech.exe";
    public const string Pack = "Mech.pck";
    public const string Runtime = "data_Mech_windows_x86_64";
    /// <summary>Everything in the installation that belongs to the game and is replaced whole. Other files are the player's.</summary>
    public static readonly string[] GameFiles = [Executable, Pack, Runtime];

    public string Install => install;
    public string Root { get; } = Path.Combine(install, Name);
    /// <summary>The new version, unpacked. Its game does the replacing, so these files are in use until it exits.</summary>
    public string Staged => Path.Combine(Root, StagedName);
    /// <summary>Written once the new version is wholly unpacked; holds its version and archive hash.</summary>
    public string StagedMarker => Path.Combine(Root, "staged.txt");
    /// <summary>A copy of the staged files, made so that the swap itself only renames.</summary>
    public string Incoming => Path.Combine(Root, "incoming");
    public string Backup => Path.Combine(Root, "backup");
    /// <summary>Written once the new files are all in place; holds their version.</summary>
    public string InstalledMarker => Path.Combine(Root, "installed.txt");
    /// <summary>Why the last install failed, for the restored version to show.</summary>
    public string Failure => Path.Combine(Root, "failed.txt");
    public string Readme => Path.Combine(Root, "README.txt");
    public string Ready(string token) => Path.Combine(Root, $"ready-{token}.txt");
    public string Partial(UpdateManifest manifest) => Path.Combine(Root, manifest.File + "." + manifest.Sha256[..8] + ".part");
    public string Archive(UpdateManifest manifest) => Path.Combine(Root, manifest.File);

    /// <summary>The installation whose update folder holds this staged game; null when the game is not a staged one.</summary>
    public static UpdateFolder? OfStaged(string stagedDirectory)
    {
        var staged = new DirectoryInfo(Path.TrimEndingDirectorySeparator(stagedDirectory));
        return staged.Name == StagedName && staged.Parent is { Name: Name, Parent: { } parent } ? new(parent.FullName) : null;
    }

    /// <summary>A folder holds a whole game that can be replaced.</summary>
    public static bool HoldsGame(string directory) => File.Exists(Path.Combine(directory, Executable))
        && File.Exists(Path.Combine(directory, Pack)) && Directory.Exists(Path.Combine(directory, Runtime));

    private static string MarkerText(UpdateManifest manifest) => $"{manifest.Version} {manifest.Sha256}";
    public bool IsStaged(UpdateManifest manifest) => ReadText(StagedMarker) == MarkerText(manifest) && HoldsGame(Staged);
    public void MarkStaged(UpdateManifest manifest) => File.WriteAllText(StagedMarker, MarkerText(manifest));

    /// <summary>Removes whatever is left of other versions' downloads, keeping this one's partial or staged files.</summary>
    public void DiscardOthers(UpdateManifest manifest)
    {
        if (!IsStaged(manifest)) DiscardStaged();
        foreach (var file in Directory.GetFiles(Root, "Mech-*").Where(file => file != Partial(manifest) && file != Archive(manifest)))
            File.Delete(file);
        foreach (var file in Directory.GetFiles(Root, "ready-*.txt")) File.Delete(file);
    }

    public void DiscardStaged()
    {
        File.Delete(StagedMarker);
        DeleteDirectory(Staged);
    }

    /// <summary>After a successful install into this version, removes the backup and every other update file. The installing game may
    /// still be exiting, so locked files are retried for a while; what remains goes at the next start.</summary>
    public void CleanUp(BuildVersion current, TimeSpan patience)
    {
        if (ReadText(InstalledMarker) != current.ToString()) return;
        try
        {
            Retry(() =>
            {
                // The marker goes last, so an interrupted cleanup is finished next time.
                foreach (var directory in Directory.GetDirectories(Root)) DeleteDirectory(directory);
                foreach (var file in Directory.GetFiles(Root).Where(file => file != InstalledMarker)) File.Delete(file);
                Directory.Delete(Root, true);
            }, patience);
        }
        catch (Exception error) when (IsFileError(error)) { }
    }

    /// <summary>The last failed install's message, once.</summary>
    public string? TakeFailure()
    {
        if (ReadText(Failure) is not { Length: > 0 } message) return null;
        try { File.Delete(Failure); } catch (Exception error) when (IsFileError(error)) { }
        return message;
    }

    public static string? ReadText(string path)
    {
        try { return File.Exists(path) ? File.ReadAllText(path).Trim() : null; }
        catch (Exception error) when (IsFileError(error)) { return null; }
    }

    public static void DeleteDirectory(string path) { if (Directory.Exists(path)) Directory.Delete(path, true); }
    public static bool IsFileError(Exception error) => error is IOException or UnauthorizedAccessException;

    /// <summary>Virus scanners and exiting processes hold files open for a moment, so file operations are tried again until
    /// <paramref name="patience"/> runs out.</summary>
    public static void Retry(Action action, TimeSpan patience)
    {
        var until = DateTime.UtcNow + patience;
        while (true)
        {
            try { action(); return; }
            catch (Exception error) when (IsFileError(error) && DateTime.UtcNow < until) { Thread.Sleep(200); }
        }
    }
}

/// <summary>A plain-text record of update steps in the per-user data folder, for players to send in when one fails.</summary>
public sealed class UpdateLog(string path)
{
    private const long MaxLength = 256 * 1024;
    private readonly object _lock = new();
    public string Path => path;

    public void Write(string message)
    {
        lock (_lock)
        {
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length > MaxLength) File.Delete(path);
                File.AppendAllText(path, $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z [{Environment.ProcessId}] {message}{Environment.NewLine}");
            }
            catch (Exception error) when (UpdateFolder.IsFileError(error)) { }
        }
    }
}
