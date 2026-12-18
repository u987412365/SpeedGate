using System.Security.Cryptography;
using System.Text;

namespace SpeedGate.Core;

// 릴리즈 본문에 서명된 버전과 다이제스트만 허용한다. URL과 파일명은 외부 입력을 사용하지 않는다.
public sealed record UpdateSignature(Version Version, string Hash, string Stamp)
{
    private const string PublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEu7S1fmkNabihvMOu8QzOUGe+JAriJ1GXqvidiSr4JHnca+TGFzm782fFOIABm1v6YGC1dEAuT3x6a1yp88auZA==";
    public string FileName => "SpeedGate.exe";
    public string CacheFileName => $"SpeedGate-v{Version}-win-x64.exe";
    public const long MaxBytes = 256L * 1024 * 1024;

    public static UpdateSignature? Read(string body, Version current)
    {
        using var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKey), out _);
        return Verify(body, current, key);
    }

    public static UpdateSignature? Verify(string body, Version current, ECDsa key)
    {
        string? stamp = body.Split('\n', StringSplitOptions.TrimEntries)
            .FirstOrDefault(line => line.StartsWith("SpeedGate-win-x64|", StringComparison.Ordinal));
        if (stamp == null || stamp.Length > 320) return null;
        var parts = stamp.Split('|');
        if (parts.Length != 4 || !Version.TryParse(parts[1], out var version) || version <= current ||
            version.Build < 0 || version.Revision >= 0 || version.ToString() != parts[1] ||
            parts[2].Length != 64 || !parts[2].All(char.IsAsciiHexDigit)) return null;
        Span<byte> signature = stackalloc byte[80];
        if (!Convert.TryFromBase64String(parts[3], signature, out int count)) return null;
        var message = Encoding.UTF8.GetBytes(stamp[..stamp.LastIndexOf('|')]);
        return key.VerifyData(message, signature[..count], HashAlgorithmName.SHA256,
            DSASignatureFormat.Rfc3279DerSequence) ? new(version, parts[2], stamp) : null;
    }

    public bool Matches(Stream stream) =>
        stream.Length is > 0 and <= MaxBytes &&
        Convert.ToHexString(SHA256.HashData(stream)).Equals(Hash, StringComparison.OrdinalIgnoreCase);
}
