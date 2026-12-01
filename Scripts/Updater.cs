using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace Mech;

/// <summary>What this build checks updates against. <paramref name="Platform"/> is null where releases hold nothing for this
/// one. <paramref name="Install"/> is the folder to replace, or null when this build cannot replace itself.</summary>
public sealed record UpdateSettings(string Releases, string PublicKey, BuildVersion Current, UpdatePlatform? Platform, string? Install, UpdateLog Log)
{
    /// <summary>Where releases are published. Changing the host takes one more build published at the old one.</summary>
    public const string DefaultReleases = "https://github.com/davelawson/mech/releases";
    public string ManifestUrl => $"{Releases}/latest/download/{UpdateManifest.FileName}";
    /// <summary>The update folder of an installation that can be replaced.</summary>
    public UpdateFolder? Folder => Install is { } install && Platform is { } platform ? new(install, platform) : null;
    public string PageUrl => $"{Releases}/latest";
    /// <summary>The archive is asked for by its own release, so a newer one published meanwhile cannot swap it.</summary>
    public string ArchiveUrl(UpdateManifest manifest) => $"{Releases}/download/v{manifest.Version}/{manifest.File}";
}

public enum UpdateStep { Downloading, Verifying, Unpacking }

/// <summary>Checks for a newer build, then downloads, verifies and unpacks it into the update folder. Engine-free: the panel polls
/// <see cref="Progress"/> while a task runs in the background.</summary>
public sealed class Updater(UpdateSettings settings)
{
    /// <summary>Free space an update needs, as a multiple of its archive: the archive and the unpacked files, then two copies of those.</summary>
    public const double SpaceFactor = 2.5;
    private const string Interrupted = "The download was interrupted. Update again to continue it.";
    private const int MaxManifestLength = 64 * 1024;
    private readonly HttpClient _http = CreateClient(settings.Current);
    public UpdateSettings Settings => settings;
    /// <summary>How long the server may send nothing before the download gives up.</summary>
    public TimeSpan Patience { get; init; } = TimeSpan.FromSeconds(30);
    /// <summary>Free bytes on the drive holding a folder, or null when unknown. Tests substitute an answer.</summary>
    public Func<string, long?> FreeSpace { get; init; } = DriveSpace;
    /// <summary>Startup cleanup, if it is still running; an update waits for it.</summary>
    public Task Cleanup { get; set; } = Task.CompletedTask;
    private readonly object _lock = new();
    private (UpdateStep Step, long Done, long Total) _progress;
    public (UpdateStep Step, long Done, long Total) Progress
    {
        get { lock (_lock) return _progress; }
        private set { lock (_lock) _progress = value; }
    }

    private static HttpClient CreateClient(BuildVersion current)
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Mech", current.ToString()));
        return client;
    }

    private static long? DriveSpace(string directory)
    {
        try { return new DriveInfo(Path.GetFullPath(directory)).AvailableFreeSpace; }
        catch (Exception error) when (error is ArgumentException || UpdateFolder.IsFileError(error)) { return null; }
    }

    /// <summary>The latest build when it is newer than this one, else null.</summary>
    public async Task<UpdateManifest?> CheckAsync(CancellationToken cancel)
    {
        settings.Log.Write($"Checking {settings.ManifestUrl}; this is {settings.Current}.");
        try
        {
            var data = await Guard(async stalled =>
            {
                using var response = await Send(new(HttpMethod.Get, settings.ManifestUrl), stalled);
                Require(response);
                await using var body = await response.Content.ReadAsStreamAsync(stalled.Token);
                using var kept = new MemoryStream();
                var buffer = new byte[8192];
                int read;
                while ((read = await ReadSome(body, buffer, stalled)) > 0)
                {
                    kept.Write(buffer, 0, read);
                    if (kept.Length > MaxManifestLength) throw new UpdateException("The update information could not be read.");
                }
                return kept.ToArray();
            }, cancel);
            var manifest = UpdateManifest.Read(data, settings.PublicKey, settings.Platform);
            settings.Log.Write($"The latest version is {manifest.Version}.");
            return manifest.Version.CompareTo(settings.Current) > 0 ? manifest : null;
        }
        catch (UpdateException error) { Record(error); throw; }
    }

    /// <summary>Brings a newer build into the update folder, ready to install. An earlier download is resumed or reused.</summary>
    public async Task PrepareAsync(UpdateManifest manifest, CancellationToken cancel)
    {
        Progress = (UpdateStep.Downloading, 0, manifest.Size);
        try
        {
            var folder = settings.Folder ?? throw new UpdateException("This build cannot update itself.");
            await Cleanup.WaitAsync(cancel);
            RequireWritable(folder);
            folder.DiscardOthers(manifest);
            if (folder.IsStaged(manifest)) { settings.Log.Write($"{manifest.Version} is already unpacked."); return; }
            if (!File.Exists(folder.Archive(manifest)))
            {
                RequireSpace(folder, manifest);
                await Download(folder, manifest, cancel);
            }
            await Verify(folder, manifest, cancel);
            await Task.Run(() => Unpack(folder, manifest, cancel), cancel);
            folder.MarkStaged(manifest);
            File.Delete(folder.Archive(manifest));
            settings.Log.Write($"{manifest.Version} is unpacked and ready to install.");
        }
        catch (UpdateException error) { Record(error); throw; }
        catch (Exception error) when (UpdateFolder.IsFileError(error))
        {
            var failure = new UpdateException($"The update could not be written to the game's folder: {error.Message}", error);
            Record(failure); throw failure;
        }
    }

    private void Record(UpdateException error) => settings.Log.Write($"Failed: {error.Message}{(error.InnerException is { } inner ? $" ({inner})" : "")}");

    private static void RequireWritable(UpdateFolder folder)
    {
        try
        {
            Directory.CreateDirectory(folder.Root);
            // The swap renames files in the installation folder itself, so that must be writable too.
            var probe = Path.Combine(folder.Install, $"update-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, ""); File.Delete(probe);
        }
        catch (Exception error) when (UpdateFolder.IsFileError(error))
        {
            throw new UpdateException("The game's folder cannot be written to, so it cannot update itself. Move the game to a folder you own, or download the new version by hand.", error);
        }
    }

    private void RequireSpace(UpdateFolder folder, UpdateManifest manifest)
    {
        var partial = new FileInfo(folder.Partial(manifest));
        var needed = (long)(manifest.Size * SpaceFactor) - (partial.Exists ? partial.Length : 0);
        if (FreeSpace(folder.Install) is { } free && free < needed)
            throw new UpdateException($"There is not enough free space on the game's drive: the update needs {Size(needed)} and {Size(free)} is free.");
    }

    /// <summary>Downloads into a partial file, resuming one left by an earlier try, and keeps it when interrupted.</summary>
    private async Task Download(UpdateFolder folder, UpdateManifest manifest, CancellationToken cancel)
    {
        var path = folder.Partial(manifest);
        await using (var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true))
        {
            if (file.Length > manifest.Size) file.SetLength(0);
            if (file.Length < manifest.Size)
                await Guard(async stalled => { await Receive(file, manifest, stalled); return true; }, cancel);
        }
        File.Move(path, folder.Archive(manifest));
    }

    private async Task Receive(FileStream file, UpdateManifest manifest, Stall stalled)
    {
        var from = file.Length;
        var request = new HttpRequestMessage(HttpMethod.Get, settings.ArchiveUrl(manifest));
        if (from > 0) request.Headers.Range = new RangeHeaderValue(from, null);
        using var response = await Send(request, stalled);
        Require(response);
        if (response.StatusCode != HttpStatusCode.PartialContent || response.Content.Headers.ContentRange?.From != from) from = 0;
        settings.Log.Write($"Downloading {manifest.File} from byte {from} of {manifest.Size}.");
        // A server that ignores the range sends the whole file again.
        file.SetLength(from); file.Position = from;
        await using var body = await response.Content.ReadAsStreamAsync(stalled.Token);
        var buffer = new byte[1 << 17];
        Progress = (UpdateStep.Downloading, from, manifest.Size);
        int read;
        while ((read = await ReadSome(body, buffer, stalled)) > 0)
        {
            if (file.Position + read > manifest.Size) { file.SetLength(0); throw new UpdateException("The downloaded file does not match the published update. Try again later."); }
            await file.WriteAsync(buffer.AsMemory(0, read), stalled.Token);
            Progress = (UpdateStep.Downloading, file.Position, manifest.Size);
        }
        if (file.Position < manifest.Size) throw new UpdateException(Interrupted);
    }

    private async Task Verify(UpdateFolder folder, UpdateManifest manifest, CancellationToken cancel)
    {
        var path = folder.Archive(manifest);
        var matches = false;
        await using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, useAsync: true))
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[1 << 20];
            long done = 0;
            int read;
            while ((read = await file.ReadAsync(buffer, cancel)) > 0)
            {
                hash.AppendData(buffer, 0, read); done += read;
                Progress = (UpdateStep.Verifying, done, manifest.Size);
            }
            matches = done == manifest.Size && Convert.ToHexStringLower(hash.GetHashAndReset()) == manifest.Sha256;
        }
        if (matches) { settings.Log.Write("The download matches its hash."); return; }
        File.Delete(path);
        throw new UpdateException("The downloaded file does not match the published update, so it was deleted. Try again later.");
    }

    private void Unpack(UpdateFolder folder, UpdateManifest manifest, CancellationToken cancel)
    {
        folder.DiscardStaged();
        Directory.CreateDirectory(folder.Staged);
        try
        {
            if (folder.Platform == UpdatePlatform.Linux) UnpackTar(folder, manifest, cancel);
            else UnpackZip(folder, manifest, cancel);
        }
        catch (Exception error) when (error is InvalidDataException or EndOfStreamException)
        {
            throw new UpdateException("The downloaded update could not be unpacked.", error);
        }
        if (!folder.Platform.HoldsGame(folder.Staged)) throw new UpdateException("The downloaded update is missing game files.");
    }

    private void UnpackZip(UpdateFolder folder, UpdateManifest manifest, CancellationToken cancel)
    {
        using var archive = ZipFile.OpenRead(folder.Archive(manifest));
        var total = archive.Entries.Sum(entry => entry.Length);
        long done = 0;
        foreach (var entry in archive.Entries)
        {
            var target = Target(folder, entry.FullName);
            if (entry.FullName.EndsWith('/')) { Directory.CreateDirectory(target); continue; }
            using var from = entry.Open();
            Unpack(from, target, read => Progress = (UpdateStep.Unpacking, done += read, total), cancel);
        }
    }

    /// <summary>Unpacks folders and plain files, with their permissions; links and anything else are refused.</summary>
    private void UnpackTar(UpdateFolder folder, UpdateManifest manifest, CancellationToken cancel)
    {
        using var file = File.OpenRead(folder.Archive(manifest));
        using var unzipped = new GZipStream(file, CompressionMode.Decompress);
        using var archive = new TarReader(unzipped);
        // Tar holds no total, so progress goes by the compressed bytes.
        while (archive.GetNextEntry() is { } entry)
        {
            var target = Target(folder, entry.Name);
            if (entry.EntryType is TarEntryType.Directory) { Directory.CreateDirectory(target); continue; }
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile)) throw new InvalidDataException($"{entry.Name} is not a plain file.");
            Unpack(entry.DataStream ?? Stream.Null, target, _ => Progress = (UpdateStep.Unpacking, file.Position, file.Length), cancel);
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(target, entry.Mode & ReadOnlyToOthers | UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    private const UnixFileMode ReadOnlyToOthers = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    /// <summary>Where an archive's entry goes, always inside the staged folder.</summary>
    private static string Target(UpdateFolder folder, string name)
    {
        var root = Path.GetFullPath(folder.Staged) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(Path.Combine(folder.Staged, name));
        if (!target.StartsWith(root, StringComparison.Ordinal) && target + Path.DirectorySeparatorChar != root)
            throw new InvalidDataException($"{name} is outside the archive.");
        return target;
    }

    private static void Unpack(Stream from, string target, Action<int> progress, CancellationToken cancel)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        using var to = File.Create(target);
        var buffer = new byte[1 << 17];
        int read;
        while ((read = from.Read(buffer)) > 0)
        {
            cancel.ThrowIfCancellationRequested();
            to.Write(buffer, 0, read);
            progress(read);
        }
    }

    /// <summary>Cancels when the player does, or when nothing has arrived for <see cref="Patience"/>.</summary>
    private sealed class Stall(CancellationToken cancel, TimeSpan patience) : IDisposable
    {
        private readonly CancellationTokenSource _source = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        public CancellationToken Token => _source.Token;
        public void Restart() => _source.CancelAfter(patience);
        public void Dispose() => _source.Dispose();
    }

    private async Task<T> Guard<T>(Func<Stall, Task<T>> work, CancellationToken cancel)
    {
        using var stalled = new Stall(cancel, Patience);
        stalled.Restart();
        try { return await work(stalled); }
        catch (OperationCanceledException error) when (!cancel.IsCancellationRequested)
        {
            throw new UpdateException("The update server stopped answering. Update again to try again.", error);
        }
        catch (HttpRequestException error)
        {
            throw new UpdateException("The update server could not be reached. Check your internet connection and try again.", error);
        }
    }

    private async Task<HttpResponseMessage> Send(HttpRequestMessage request, Stall stalled)
    {
        using (request) return await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stalled.Token);
    }

    private static async Task<int> ReadSome(Stream body, byte[] buffer, Stall stalled)
    {
        int read;
        try { read = await body.ReadAsync(buffer, stalled.Token); }
        catch (IOException error) { throw new UpdateException(Interrupted, error); }
        stalled.Restart();
        return read;
    }

    private static void Require(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        throw new UpdateException(response.StatusCode == HttpStatusCode.NotFound ? "The update server has no published version."
            : $"The update server refused the request ({(int)response.StatusCode}). Try again later.");
    }

    public static string Size(long bytes) => bytes >= 1_000_000_000
        ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{bytes / 1e9:0.0} GB")
        : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{bytes / 1e6:0} MB");
}
