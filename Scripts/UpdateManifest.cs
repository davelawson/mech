using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace Mech;

/// <summary>A build version, <c>0.feature.build</c>, as stamped by each export.</summary>
public readonly record struct BuildVersion(int Major, int Feature, int Build) : IComparable<BuildVersion>
{
    public static bool TryParse(string? text, out BuildVersion version)
    {
        version = default;
        var parts = text?.Split('.') ?? [];
        if (parts.Length != 3) return false;
        var numbers = new int[3];
        for (var i = 0; i < 3; i++)
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i])) return false;
        version = new(numbers[0], numbers[1], numbers[2]);
        return true;
    }

    public int CompareTo(BuildVersion other) => (Major, Feature, Build).CompareTo((other.Major, other.Feature, other.Build));
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Major}.{Feature:00}.{Build:00}");
}

/// <summary>An update that cannot go on, with a message for the player.</summary>
public sealed class UpdateException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The latest published build: its version and one platform's archive: its name, size and hash.</summary>
public sealed record UpdateManifest(BuildVersion Version, string File, long Size, string Sha256)
{
    /// <summary>The name a release gives its manifest; <c>scripts/mech publish</c> uploads it.</summary>
    public const string FileName = "update.json";
    private const int Format = 1;

    private sealed record Envelope(string? Payload, string? Signature);
    private sealed record Payload(int Format, string? Version, Archive? Windows, Archive? Linux);
    private sealed record Archive(string? File, long Size, string? Sha256);
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Reads a published manifest: a base64 payload and its base64 ECDSA P-256 signature, in one file so the two always
    /// match. Nothing in the payload is trusted before its signature is checked against <paramref name="publicKey"/>.
    /// Without a platform only the version is read.</summary>
    public static UpdateManifest Read(byte[] data, string publicKey, UpdatePlatform? platform)
    {
        if (publicKey.Length == 0) throw new UpdateException("This build has no update key, so it cannot check for updates.");
        byte[] payload;
        try
        {
            var envelope = JsonSerializer.Deserialize<Envelope>(data, Json);
            payload = Convert.FromBase64String(envelope?.Payload ?? "");
            var signature = Convert.FromBase64String(envelope?.Signature ?? "");
            using var key = ECDsa.Create();
            key.ImportFromPem(publicKey);
            if (!key.VerifyData(payload, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence))
                throw new UpdateException("The update information is not signed by the game's publisher, so it was ignored.");
        }
        catch (Exception error) when (error is JsonException or FormatException or CryptographicException)
        {
            throw new UpdateException("The update information could not be read.", error);
        }
        try
        {
            var read = JsonSerializer.Deserialize<Payload>(payload, Json);
            if (read is { Format: Format } && BuildVersion.TryParse(read.Version, out var version))
            {
                if (platform is null) return new(version, "", 0, "");
                var archive = platform == UpdatePlatform.Linux ? read.Linux : read.Windows;
                if (archive is { File: { } file, Size: > 0, Sha256: { Length: 64 } hash } && file == platform.ArchiveName(version) && hash.All(char.IsAsciiHexDigit))
                    return new(version, file, archive.Size, hash.ToLowerInvariant());
            }
        }
        catch (JsonException error) { throw new UpdateException("The update information could not be read.", error); }
        throw new UpdateException("The update information is in a form this build does not understand. Download the new version by hand.");
    }
}
