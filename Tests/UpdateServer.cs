using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Mech.Tests;

/// <summary>A local release server on a free port, with a throwaway signing key and faults to inject. Nothing leaves this machine.</summary>
internal sealed class UpdateServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly Dictionary<string, byte[]> _files = [];
    private readonly List<(string Path, long? From)> _requests = [];
    public string PublicKey { get; }
    public string Releases { get; }
    /// <summary>The requests served so far, with the byte each asked to start from.</summary>
    public (string Path, long? From)[] Requests { get { lock (_requests) return [.. _requests]; } }
    /// <summary>Archive responses stop after this many bytes: closing the connection, or with <see cref="Stalls"/> going silent.</summary>
    public int? CutAfter { get; set; }
    public bool Stalls { get; set; }
    public bool IgnoresRanges { get; set; }

    public UpdateServer()
    {
        PublicKey = _key.ExportSubjectPublicKeyInfoPem();
        _listener.Start();
        Releases = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
        _ = Accept();
    }

    /// <summary>A small archive laid out as a Windows export.</summary>
    public static byte[] GameArchive(string content, params (string Name, string Text)[] extra) => GameArchive(UpdatePlatform.Windows, content, extra);

    /// <summary>A small archive laid out as a platform's export. Padding makes it long enough to interrupt, and a name ending in "@" is a link.</summary>
    public static byte[] GameArchive(UpdatePlatform platform, string content, params (string Name, string Text)[] extra) => GameArchive(platform, content, 0, extra);

    public static byte[] GameArchive(UpdatePlatform platform, string content, int padding, params (string Name, string Text)[] extra)
    {
        var files = new[] { (platform.Executable, "exe " + content) }
            .Concat(platform.GameFiles[1..^1].Select(name => (name, "pck " + content)))
            .Append((platform.Runtime + "/Mech.dll", "dll " + content + new string('x', padding))).Append((platform.Runtime + "/empty.txt", "")).Concat(extra).ToArray();
        using var memory = new MemoryStream();
        if (platform == UpdatePlatform.Windows)
        {
            using var zip = new ZipArchive(memory, ZipArchiveMode.Create, true);
            foreach (var (name, text) in files)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name, CompressionLevel.NoCompression).Open());
                writer.Write(text);
            }
        }
        else
        {
            using var zipped = new GZipStream(memory, CompressionLevel.NoCompression, true);
            using var tar = new TarWriter(zipped, TarEntryFormat.Gnu);
            tar.WriteEntry(new GnuTarEntry(TarEntryType.Directory, "./"));
            tar.WriteEntry(new GnuTarEntry(TarEntryType.Directory, $"./{platform.Runtime}/"));
            foreach (var (name, text) in files)
                tar.WriteEntry(name.EndsWith('@') ? new GnuTarEntry(TarEntryType.SymbolicLink, "./" + name[..^1]) { LinkName = text }
                    : new GnuTarEntry(TarEntryType.RegularFile, "./" + name)
                    {
                        DataStream = new MemoryStream(Encoding.UTF8.GetBytes(text)),
                        // As an export's archive has them: the executable for everyone, the rest writable by the group.
                        Mode = (UnixFileMode)(name == platform.Executable ? 0b111_111_101 : 0b110_110_100),
                    });
        }
        return memory.ToArray();
    }

    public UpdateManifest Publish(string version, byte[] archive, byte[]? claimed = null, UpdatePlatform? platform = null)
    {
        platform ??= UpdatePlatform.Windows;
        BuildVersion.TryParse(version, out var parsed);
        var file = platform.ArchiveName(parsed);
        var hash = Convert.ToHexStringLower(SHA256.HashData(claimed ?? archive));
        var size = (claimed ?? archive).Length;
        var key = platform == UpdatePlatform.Linux ? "linux" : "windows";
        PublishPayload($$"""{"format":1,"version":"{{version}}","{{key}}":{"file":"{{file}}","size":{{size}},"sha256":"{{hash}}"} }""");
        lock (_files) _files[$"/download/v{version}/{file}"] = archive;
        return new(parsed, file, size, hash);
    }

    public void PublishPayload(string payload) => PublishRaw(Sign(payload, _key));
    public void PublishRaw(byte[] manifest) { lock (_files) _files["/latest/download/update.json"] = manifest; }

    public static byte[] Sign(string payload, ECDsa key)
    {
        var bytes = Encoding.UTF8.GetBytes(payload);
        var signature = key.SignData(bytes, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        return Encoding.UTF8.GetBytes($$"""{"payload":"{{Convert.ToBase64String(bytes)}}","signature":"{{Convert.ToBase64String(signature)}}"}""");
    }

    private async Task Accept()
    {
        try { while (true) _ = Serve(await _listener.AcceptTcpClientAsync(_stop.Token)); }
        catch (Exception error) when (error is OperationCanceledException or SocketException or ObjectDisposedException) { }
    }

    private async Task Serve(TcpClient client)
    {
        try
        {
            using var _ = client;
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            var path = (await reader.ReadLineAsync(_stop.Token))?.Split(' ') is [_, var asked, ..] ? asked : "";
            long? from = null;
            while (await reader.ReadLineAsync(_stop.Token) is { Length: > 0 } line)
                if (line.StartsWith("Range: bytes=", StringComparison.OrdinalIgnoreCase)) from = long.Parse(line["Range: bytes=".Length..].TrimEnd('-'));
            lock (_requests) _requests.Add((path, from));
            byte[]? body;
            lock (_files) body = _files.GetValueOrDefault(path);
            async Task Head(string status, long length, string extra = "") =>
                await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Length: {length}\r\n{extra}Connection: close\r\n\r\n"), _stop.Token);
            if (body is null) { await Head("404 Not Found", 0); return; }
            var start = IgnoresRanges ? 0 : (int)(from ?? 0);
            if (start > 0) await Head("206 Partial Content", body.Length - start, $"Content-Range: bytes {start}-{body.Length - 1}/{body.Length}\r\n");
            else await Head("200 OK", body.Length);
            var rest = body.AsMemory(start);
            var cut = path.StartsWith("/download/") ? CutAfter : null;
            await stream.WriteAsync(cut is { } limit && limit < rest.Length ? rest[..limit] : rest, _stop.Token);
            await stream.FlushAsync(_stop.Token);
            if (cut is not null && Stalls) await Task.Delay(Timeout.Infinite, _stop.Token);
        }
        catch (Exception error) when (error is OperationCanceledException or IOException or ObjectDisposedException) { }
    }

    public void Dispose() { _stop.Cancel(); _listener.Stop(); _key.Dispose(); }
}
