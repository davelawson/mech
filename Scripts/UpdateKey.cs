namespace Mech;

/// <summary>The public half of the key that signs updates, written by <c>scripts/mech publish-key</c>.</summary>
internal static class UpdateKey
{
    public const string Public = """
        -----BEGIN PUBLIC KEY-----
        MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE54zvpETuExcPhsWgOb8D9oXns/kr
        PCFG/KKJSD4Dr8gnXVqBqtf6L9jg5GO3x4DPpFZC0OoX6Avc2dujTl89yQ==
        -----END PUBLIC KEY-----
        """;
}
