using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Mech.Tests;

/// <summary>Updates without the engine: versions, signed manifests, downloading and resuming, unpacking, and replacing or restoring
/// the installed files, all against a local server and temporary folders.</summary>
internal static class UpdateChecks
{
    public static void Run(Action<bool, string> check)
    {
        CheckVersions(check);
        CheckManifest(check);
        foreach (var platform in new[] { UpdatePlatform.Windows, UpdatePlatform.Linux })
        {
            void Named(bool passed, string name) => check(passed, $"{platform.Executable}: {name}");
            CheckUpdater(platform, Named).GetAwaiter().GetResult();
            CheckInstaller(platform, Named);
            CheckCleanUp(platform, Named);
        }
        CheckLinuxArchive(check).GetAwaiter().GetResult();
        if (OperatingSystem.IsLinux()) CheckUncollectedGame(check);
    }

    /// <summary>A temporary installation of a small pretend game.</summary>
    internal sealed class Sandbox : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), $"mech-update-{Guid.NewGuid():N}");
        public string Install => Path.Combine(Root, "game");
        public UpdateFolder Folder { get; }
        public UpdateLog Log { get; }
        public UpdatePlatform Platform { get; }
        public Sandbox(UpdatePlatform? platform = null)
        {
            Platform = platform ?? UpdatePlatform.Windows; Folder = new(Install, Platform); Log = new(Path.Combine(Root, "update.log"));
            WriteGame(Install, "old");
            File.WriteAllText(Path.Combine(Install, "notes.txt"), "the player's");
        }
        public void WriteGame(string directory, string content)
        {
            Directory.CreateDirectory(Path.Combine(directory, Platform.Runtime));
            foreach (var (path, text) in Files(content)) File.WriteAllText(Path.Combine(directory, path), text);
        }
        private IEnumerable<(string Path, string Text)> Files(string content) => [(Platform.Executable, "exe " + content),
            .. Platform.GameFiles[1..^1].Select(name => (name, "pck " + content)), (Path.Combine(Platform.Runtime, "Mech.dll"), "dll " + content)];
        public bool Holds(string content) => Holds(Install, content) && File.ReadAllText(Path.Combine(Install, "notes.txt")) == "the player's";
        public bool Holds(string directory, string content) => Platform.HoldsGame(directory)
            && Files(content).All(file => File.ReadAllText(Path.Combine(directory, file.Path)).TrimEnd('x') == file.Text);
        public UpdateSettings Settings(UpdateServer server, string current = "0.01.04", string? install = null) =>
            new(server.Releases, server.PublicKey, Version(current), Platform, install ?? Install, Log);
        public void Dispose() { try { Directory.Delete(Root, true); } catch (Exception error) when (UpdateFolder.IsFileError(error)) { } }
    }

    private static BuildVersion Version(string text) => BuildVersion.TryParse(text, out var version) ? version : throw new FormatException(text);

    private static void CheckVersions(Action<bool, string> check)
    {
        check(Version("0.01.05").ToString() == "0.01.05" && Version("0.12.107").ToString() == "0.12.107", "versions keep their written form");
        check(Version("0.01.10").CompareTo(Version("0.01.09")) > 0 && Version("0.02.01").CompareTo(Version("0.01.99")) > 0
            && Version("0.01.100").CompareTo(Version("0.01.99")) > 0 && Version("0.01.05").CompareTo(Version("0.01.05")) == 0, "versions compare by number, not by text");
        foreach (var text in new[] { null, "", "0.01", "0.01.02.03", "0.01.x", "0.-1.02", " 0.01.02", "0.01.99999999999" })
            check(!BuildVersion.TryParse(text, out _), $"\"{text}\" is not a version");
    }

    private static UpdateException? Refused(Action action)
    {
        try { action(); return null; } catch (UpdateException error) { return error; }
    }
    private static async Task<UpdateException?> Refused(Task action)
    {
        try { await action; return null; } catch (UpdateException error) { return error; }
    }

    private static void CheckManifest(Action<bool, string> check)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var pem = key.ExportSubjectPublicKeyInfoPem();
        var hash = new string('a', 64);
        var windows = UpdatePlatform.Windows;
        string Payload(string version = "0.01.05", string file = "Mech-windows-x64-0.01.05.zip", string size = "10", int format = 1, string? sha = null) =>
            $$"""{"format":{{format}},"version":"{{version}}","windows":{"file":"{{file}}","size":{{size}},"sha256":"{{sha ?? hash}}"} }""";
        var manifest = UpdateManifest.Read(UpdateServer.Sign(Payload(), key), pem, windows);
        check(manifest == new UpdateManifest(Version("0.01.05"), "Mech-windows-x64-0.01.05.zip", 10, hash), "a signed manifest reads");
        check(Refused(() => UpdateManifest.Read(UpdateServer.Sign(Payload(), other), pem, windows))?.Message.Contains("not signed") == true, "another key's signature is refused");
        var signed = Encoding.UTF8.GetString(UpdateServer.Sign(Payload(), key));
        var tampered = signed.Replace(Convert.ToBase64String(Encoding.UTF8.GetBytes(Payload())), Convert.ToBase64String(Encoding.UTF8.GetBytes(Payload(size: "11"))));
        check(tampered != signed && Refused(() => UpdateManifest.Read(Encoding.UTF8.GetBytes(tampered), pem, windows))?.Message.Contains("not signed") == true, "a changed payload is refused");
        check(Refused(() => UpdateManifest.Read(UpdateServer.Sign(Payload(), key), "", windows)) is not null, "a build without a key refuses every manifest");
        foreach (var bytes in new[] { "", "not json", "{}", "[]", "{\"payload\":\"?\",\"signature\":\"\"}" })
            check(Refused(() => UpdateManifest.Read(Encoding.UTF8.GetBytes(bytes), pem, windows)) is not null, $"a malformed manifest is refused: {bytes}");
        foreach (var payload in new[] { Payload(version: "five"), Payload(file: "../evil.zip"), Payload(file: "Mech-windows-x64-0.01.04.zip"), Payload(size: "0"), Payload(size: "-1"),
            Payload(format: 2), Payload(sha: "abc"), Payload(sha: new string('z', 64)), "{}", "null", "nonsense" })
            check(Refused(() => UpdateManifest.Read(UpdateServer.Sign(payload, key), pem, windows)) is not null, $"a signed but unusable payload is refused: {payload}");
        var linuxHash = new string('b', 64);
        var both = UpdateServer.Sign($$"""{"format":1,"version":"0.01.05","windows":{"file":"Mech-windows-x64-0.01.05.zip","size":10,"sha256":"{{hash}}"},"linux":{"file":"Mech-linux-x64-0.01.05.tar.gz","size":20,"sha256":"{{linuxHash}}"} }""", key);
        check(UpdateManifest.Read(both, pem, windows) == manifest && UpdateManifest.Read(both, pem, UpdatePlatform.Linux) == new UpdateManifest(Version("0.01.05"), "Mech-linux-x64-0.01.05.tar.gz", 20, linuxHash),
            "each platform reads its own archive");
        check(Refused(() => UpdateManifest.Read(UpdateServer.Sign(Payload(), key), pem, UpdatePlatform.Linux)) is not null, "a release without the platform's archive is refused");
        check(UpdateManifest.Read(both, pem, null).Version == Version("0.01.05"), "a platform without downloads still reads the version");
    }

    private static async Task CheckUpdater(UpdatePlatform platform, Action<bool, string> check)
    {
        var none = CancellationToken.None;
        using var server = new UpdateServer();
        using (var box = new Sandbox(platform))
        {
            var updater = new Updater(box.Settings(server));
            check((await Refused(updater.CheckAsync(none)))?.Message.Contains("no published version") == true, "a server with no release says so");
            server.Publish("0.01.04", UpdateServer.GameArchive(platform, "new"), platform: platform);
            check(await updater.CheckAsync(none) is null, "the same version is not an update");
            server.Publish("0.01.03", UpdateServer.GameArchive(platform, "new"), platform: platform);
            check(await updater.CheckAsync(none) is null, "an older version is not an update");
            server.PublishRaw(new byte[70_000]);
            check(await Refused(updater.CheckAsync(none)) is not null, "an overlong manifest is refused");
            var manifest = server.Publish("0.01.05", UpdateServer.GameArchive(platform, "new"), platform: platform);
            check(await updater.CheckAsync(none) == manifest, "a newer version is found");
            check(!Directory.Exists(box.Folder.Root), "checking writes nothing to the installation");

            await updater.PrepareAsync(manifest, none);
            check(box.Folder.IsStaged(manifest) && box.Holds(box.Folder.Staged, "new") && box.Holds("old"), "the update is unpacked beside the untouched installation");
            check(!File.Exists(box.Folder.Archive(manifest)) && !File.Exists(box.Folder.Partial(manifest)), "the archive is deleted once unpacked");
            var requests = server.Requests.Length;
            await updater.PrepareAsync(manifest, none);
            check(server.Requests.Length == requests, "an unpacked update is not downloaded again");
            var newer = server.Publish("0.01.06", UpdateServer.GameArchive(platform, "newer"), platform: platform);
            await updater.PrepareAsync(newer, none);
            check(!box.Folder.IsStaged(manifest) && box.Folder.IsStaged(newer) && box.Holds(box.Folder.Staged, "newer"), "a newer version replaces the unpacked one");
        }
        using (var box = new Sandbox(platform))
        {
            var archive = UpdateServer.GameArchive(platform, "new", 400_000);
            var manifest = server.Publish("0.01.05", archive, platform: platform);
            var updater = new Updater(box.Settings(server)) { Patience = TimeSpan.FromMilliseconds(80) };
            server.CutAfter = 100_000;
            check((await Refused(updater.PrepareAsync(manifest, none)))?.Message.Contains("interrupted") == true && new FileInfo(box.Folder.Partial(manifest)).Length == 100_000,
                "a dropped connection keeps what arrived");
            server.Stalls = true;
            check((await Refused(updater.PrepareAsync(manifest, none)))?.Message.Contains("stopped answering") == true && server.Requests[^1].From == 100_000
                && new FileInfo(box.Folder.Partial(manifest)).Length == 200_000, "a silent server times out, and the download went on from where it stopped");
            using var cancel = new CancellationTokenSource(50);
            var patient = new Updater(box.Settings(server));
            var cancelled = false;
            try { await patient.PrepareAsync(manifest, cancel.Token); } catch (OperationCanceledException) { cancelled = true; }
            check(cancelled && new FileInfo(box.Folder.Partial(manifest)).Length == 300_000, "cancelling keeps what arrived");
            server.CutAfter = null; server.Stalls = false; server.IgnoresRanges = true;
            await updater.PrepareAsync(manifest, none);
            check(box.Holds(box.Folder.Staged, "new"), "a server that ignores ranges is downloaded from the start");
            server.IgnoresRanges = false;
        }
        using (var box = new Sandbox(platform))
        {
            var archive = UpdateServer.GameArchive(platform, "new");
            var manifest = server.Publish("0.01.05", archive, platform: platform);
            var updater = new Updater(box.Settings(server));
            Directory.CreateDirectory(box.Folder.Root);
            File.WriteAllBytes(box.Folder.Partial(manifest), archive[..^5]);
            File.WriteAllText(Path.Combine(box.Folder.Root, platform.ArchiveName(Version("0.01.02")) + ".12345678.part"), "stale");
            await updater.PrepareAsync(manifest, none);
            check(server.Requests[^1].From == archive.Length - 5 && box.Holds(box.Folder.Staged, "new"), "a partial file is resumed to a verified whole");
            check(Directory.GetFiles(box.Folder.Root, "*.part").Length == 0, "another version's partial file is discarded");
            box.Folder.DiscardStaged();
            File.WriteAllBytes(box.Folder.Partial(manifest), archive);
            var requests = server.Requests.Length;
            await updater.PrepareAsync(manifest, none);
            check(server.Requests.Length == requests && box.Folder.IsStaged(manifest), "a complete partial file needs no request");
            box.Folder.DiscardStaged();
            File.WriteAllBytes(box.Folder.Partial(manifest), new byte[archive.Length - 5]);
            check((await Refused(updater.PrepareAsync(manifest, none)))?.Message.Contains("does not match") == true && !File.Exists(box.Folder.Partial(manifest))
                && !File.Exists(box.Folder.Archive(manifest)) && !Directory.Exists(box.Folder.Staged), "a download with the wrong hash is deleted and never unpacked");
            check(await Refused(updater.PrepareAsync(manifest, none)) is null, "the next try starts over");
        }
        using (var box = new Sandbox(platform))
        {
            var archive = UpdateServer.GameArchive(platform, "new");
            var updater = new Updater(box.Settings(server));
            var longer = server.Publish("0.01.05", archive, claimed: archive[..^10], platform: platform);
            check((await Refused(updater.PrepareAsync(longer, none)))?.Message.Contains("does not match") == true, "a file longer than published is refused");
            var escaping = server.Publish("0.01.06", UpdateServer.GameArchive(platform, "new", ("../../escaped.txt", "out")), platform: platform);
            check((await Refused(updater.PrepareAsync(escaping, none)))?.Message.Contains("unpacked") == true && !File.Exists(Path.Combine(box.Root, "escaped.txt"))
                && !File.Exists(Path.Combine(box.Install, "escaped.txt")), "an archive cannot write outside the update folder");
            var garbage = server.Publish("0.01.07", Encoding.ASCII.GetBytes("this is not an archive"), platform: platform);
            check((await Refused(updater.PrepareAsync(garbage, none)))?.Message.Contains("unpacked") == true && !box.Folder.IsStaged(garbage), "a file that is not an archive is refused");
            check(box.Holds("old"), "failures leave the installation as it was");

            var manifest = server.Publish("0.01.08", archive, platform: platform);
            var requests = server.Requests.Length;
            var full = new Updater(box.Settings(server)) { FreeSpace = _ => (long)(manifest.Size * Updater.SpaceFactor) - 1 };
            check((await Refused(full.PrepareAsync(manifest, none)))?.Message.Contains("free space") == true && server.Requests.Length == requests, "too little space stops before the download");
            check(await Refused(new Updater(box.Settings(server)) { FreeSpace = _ => (long)(manifest.Size * Updater.SpaceFactor) + 1 }.PrepareAsync(manifest, none)) is null, "just enough space is enough");
            var missing = new Updater(box.Settings(server, install: Path.Combine(box.Install, "notes.txt")));
            check((await Refused(missing.PrepareAsync(manifest, none)))?.Message.Contains("cannot be written to") == true, "an unwritable folder stops before the download");
            check((await Refused(new Updater(box.Settings(server) with { Install = null }).PrepareAsync(manifest, none))) is not null, "a build with nothing to replace prepares nothing");
            var gone = new Updater(box.Settings(server) with { Releases = "http://127.0.0.1:1" });
            check((await Refused(gone.CheckAsync(none)))?.Message.Contains("could not be reached") == true, "an unreachable server says so");
            check(File.ReadAllText(box.Log.Path).Contains("free space"), "failures are logged");
        }
    }

    private static void CheckInstaller(UpdatePlatform platform, Action<bool, string> check)
    {
        var token = Guid.NewGuid().ToString("N");
        var arguments = UpdateInstaller.Arguments(42, token);
        check(arguments[..2] is ["--headless", "--"] && UpdateInstaller.Parse(arguments[2..]) == (42, token), "install arguments round-trip");
        check(UpdateInstaller.Parse(["--pid=42", $"--token={token}"]) is null && UpdateInstaller.Parse([UpdateInstaller.Flag, "--pid=x", $"--token={token}"]) is null
            && UpdateInstaller.Parse([UpdateInstaller.Flag, "--pid=42", "--token=../../evil"]) is null, "incomplete install arguments are refused");
        var version = Version("0.01.05");
        using (var box = new Sandbox(platform))
        {
            check(UpdateFolder.OfStaged(box.Folder.Staged + Path.DirectorySeparatorChar, platform)?.Install == box.Install && UpdateFolder.OfStaged(box.Install, platform) is null, "only a game in the staged folder installs");
            box.WriteGame(box.Folder.Staged, "new");
            File.WriteAllText(Path.Combine(box.Install, platform.Runtime, "Removed.dll"), "gone in the new version");
            check(new UpdateInstaller(box.Folder, box.Log).Run(int.MaxValue, token, version) && box.Holds("new"), "the staged game replaces the installed one and the player's files stay");
            check(!File.Exists(Path.Combine(box.Install, platform.Runtime, "Removed.dll")), "runtime files gone from the new version go too");
            check(File.Exists(box.Folder.Ready(token)) && box.Holds(box.Folder.Backup, "old") && File.Exists(box.Folder.Readme), "it signalled, and the old files are kept until the new version starts");
            check(UpdateFolder.ReadText(box.Folder.InstalledMarker) == "0.01.05" && box.Folder.TakeFailure() is null, "the installed version is marked");
        }
        // Every possible step of the swap fails in turn.
        for (var step = 1; step <= platform.GameFiles.Length * 2; step++)
        {
            using var box = new Sandbox(platform);
            box.WriteGame(box.Folder.Staged, "new");
            var moves = 0;
            var installer = new UpdateInstaller(box.Folder, box.Log)
            {
                FilePatience = TimeSpan.Zero, FileRetryInterval = TimeSpan.Zero,
                Move = (from, to) =>
                {
                    if (++moves == step) throw new IOException("in use");
                    if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to);
                }
            };
            check(installer.Run(int.MaxValue, token, version) && box.Holds("old"), $"a swap that fails at step {step} puts every old file back");
            check(box.Folder.TakeFailure() is { } message && message.Contains("0.01.05") && message.Contains("in use") && box.Folder.TakeFailure() is null, $"failure {step} is told once");
            check(!File.Exists(box.Folder.InstalledMarker) && !File.Exists(box.Folder.Readme) && !Directory.Exists(box.Folder.Backup) && box.Holds(box.Folder.Staged, "new"),
                $"failure {step} leaves the update ready to try again");
        }
        using (var box = new Sandbox(platform))
        {
            box.WriteGame(box.Folder.Staged, "new");
            var tries = 0;
            new UpdateInstaller(box.Folder, box.Log) { Move = (from, to) =>
            {
                if (++tries <= 2) throw new UnauthorizedAccessException("scanning");
                if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to);
            } }.Replace(version);
            check(box.Holds("new"), "a file briefly held open is tried again");
        }
        using (var box = new Sandbox(platform))
        {
            // A swap that cannot be undone either keeps the backup and the instructions.
            box.WriteGame(box.Folder.Staged, "new");
            var moves = 0;
            new UpdateInstaller(box.Folder, box.Log) { FilePatience = TimeSpan.Zero, FileRetryInterval = TimeSpan.Zero, Move = (from, to) =>
            {
                if (++moves > 2) throw new IOException("stuck");
                if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to);
            } }.Run(int.MaxValue, token, version);
            check(Path.Exists(Path.Combine(box.Folder.Backup, platform.GameFiles[1])) && File.ReadAllText(box.Folder.Readme).Contains("backup") && platform.GameFiles.All(File.ReadAllText(box.Folder.Readme).Contains), "a stuck swap keeps the backup and says how to restore it");
        }
        using (var box = new Sandbox(platform))
        {
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(box.Folder.Staged).FullName, platform.Executable), "exe new");
            new UpdateInstaller(box.Folder, box.Log).Run(int.MaxValue, token, version);
            check(box.Holds("old") && box.Folder.TakeFailure()?.Contains("missing game files") == true, "an incomplete staged game replaces nothing");
        }
        using (var box = new Sandbox(platform))
        {
            box.WriteGame(box.Folder.Staged, "new");
            // This process stands in for an old game that never exits.
            var patient = new UpdateInstaller(box.Folder, box.Log) { ExitPatience = TimeSpan.FromMilliseconds(100) };
            check(!patient.Run(Environment.ProcessId, token, version) && box.Holds("old") && !Directory.Exists(box.Folder.Backup), "nothing is replaced while the old game still runs");
        }
    }

    private static void CheckCleanUp(UpdatePlatform platform, Action<bool, string> check)
    {
        var version = Version("0.01.05");
        using var box = new Sandbox(platform);
        box.WriteGame(box.Folder.Staged, "new");
        box.Folder.CleanUp(version, TimeSpan.Zero);
        check(Directory.Exists(box.Folder.Staged), "cleanup leaves an update that is not installed");
        new UpdateInstaller(box.Folder, box.Log).Replace(version);
        box.Folder.CleanUp(Version("0.01.04"), TimeSpan.Zero);
        check(box.Holds(box.Folder.Backup, "old"), "another version's start leaves the backup");
        box.Folder.CleanUp(version, TimeSpan.Zero);
        check(!Directory.Exists(box.Folder.Root) && box.Holds("new"), "the new version's start clears the update folder");
        box.Folder.CleanUp(version, TimeSpan.Zero);
        check(box.Holds("new"), "cleanup without an update folder does nothing");
    }

    private static async Task CheckLinuxArchive(Action<bool, string> check)
    {
        var linux = UpdatePlatform.Linux; var none = CancellationToken.None;
        using var server = new UpdateServer();
        using var box = new Sandbox(linux);
        var updater = new Updater(box.Settings(server));
        foreach (var (version, target) in new[] { ("0.01.05", "/etc/passwd"), ("0.01.06", "../.."), ("0.01.07", "Mech.dll") })
        {
            var link = server.Publish(version, UpdateServer.GameArchive(linux, "new", (linux.Runtime + "/link@", target)), platform: linux);
            check((await Refused(updater.PrepareAsync(link, none)))?.Message.Contains("unpacked") == true && !box.Folder.IsStaged(link), $"an archive with a link to {target} is refused");
        }
        var manifest = server.Publish("0.01.08", UpdateServer.GameArchive(linux, "new"), platform: linux);
        await updater.PrepareAsync(manifest, none);
        check(new FileInfo(Path.Combine(box.Folder.Staged, linux.Runtime, "empty.txt")) is { Exists: true, Length: 0 }, "empty files are unpacked too");
        if (OperatingSystem.IsWindows()) return;
        const UnixFileMode executable = (UnixFileMode)0b111_101_101, plain = (UnixFileMode)0b110_100_100;
        check(File.GetUnixFileMode(box.Folder.StagedExecutable) == executable && File.GetUnixFileMode(Path.Combine(box.Folder.Staged, linux.Runtime, "Mech.dll")) == plain,
            "the unpacked game can be run, and written only by its owner");
        new UpdateInstaller(box.Folder, box.Log).Replace(Version("0.01.08"));
        check(box.Holds("new") && File.GetUnixFileMode(box.Folder.Executable) == executable, "the installed game can be run");
    }

    /// <summary>An exited game whose launcher has not collected it is still listed as a process.</summary>
    private static void CheckUncollectedGame(Action<bool, string> check)
    {
        using var launcher = Process.Start(new ProcessStartInfo("/bin/sh") { ArgumentList = { "-c", "sleep 0.05 & echo $!; exec sleep 30" }, RedirectStandardOutput = true })!;
        try
        {
            var pid = int.Parse(launcher.StandardOutput.ReadLine()!);
            using var box = new Sandbox(UpdatePlatform.Linux);
            box.WriteGame(box.Folder.Staged, "new");
            var installer = new UpdateInstaller(box.Folder, box.Log) { ExitPatience = TimeSpan.FromSeconds(10), ExitPollInterval = TimeSpan.FromMilliseconds(10) };
            check(installer.Run(pid, Guid.NewGuid().ToString("N"), Version("0.01.05")) && box.Holds("new") && Directory.Exists($"/proc/{pid}"), "an exited game its launcher has not collected is not waited for");
        }
        finally { launcher.Kill(); }
    }
}
