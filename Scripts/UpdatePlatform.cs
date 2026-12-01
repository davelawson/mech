namespace Mech;

/// <summary>How a platform's game is laid out and published. <paramref name="GameFiles"/> is everything in an installation that belongs
/// to the game and is replaced whole, the executable first; other files are the player's.</summary>
public sealed record UpdatePlatform(string Executable, string[] GameFiles, string ArchivePrefix, string ArchiveSuffix)
{
    public static readonly UpdatePlatform Windows = new("Mech.exe", ["Mech.exe", "Mech.pck", "data_Mech_windows_x86_64"], "Mech-windows-x64-", ".zip");
    /// <summary>The Linux executable holds its own pack.</summary>
    public static readonly UpdatePlatform Linux = new("Mech.x86_64", ["Mech.x86_64", "data_Mech_linuxbsd_x86_64"], "Mech-linux-x64-", ".tar.gz");

    /// <summary>The .NET runtime's folder, the only one of the game's files that is one.</summary>
    public string Runtime => GameFiles[^1];
    public string ArchiveName(BuildVersion version) => $"{ArchivePrefix}{version}{ArchiveSuffix}";

    /// <summary>A folder holds a whole game that can be replaced.</summary>
    public bool HoldsGame(string directory) => GameFiles.All(name => name == Runtime
        ? Directory.Exists(Path.Combine(directory, name)) : File.Exists(Path.Combine(directory, name)));
}
