using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace SpeedGate.Core.Tests;

public sealed class UpdateSignatureTests
{
    [Fact]
    public void OnlyNewerSignedVersionAndMatchingContentAreAccepted()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        byte[] data = [1, 2, 3];
        string hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        var payload = $"SpeedGate-win-x64|1.2.3|{hash}";
        var signature = key.SignData(Encoding.UTF8.GetBytes(payload), HashAlgorithmName.SHA256,
            DSASignatureFormat.Rfc3279DerSequence);
        string notes = $"notes\r\n```\r\n{payload}|{Convert.ToBase64String(signature)}\r\n```";
        var old = new Version(1, 2, 2);
        var signed = UpdateSignature.Verify(notes, old, key);
        Assert.NotNull(signed);
        Assert.Equal("SpeedGate.exe", signed.FileName);
        Assert.Equal("SpeedGate-v1.2.3-win-x64.exe", signed.CacheFileName);
        Assert.True(signed.Matches(new MemoryStream(data)));
        Assert.False(signed.Matches(new MemoryStream([1, 2, 4])));
        Assert.Null(UpdateSignature.Read(notes, old));
        Assert.Null(UpdateSignature.Verify(notes.Replace("1.2.3", "1.2.4"), old, key));
        Assert.Null(UpdateSignature.Verify(notes, signed.Version, key));
        Assert.Null(UpdateSignature.Verify(notes, new Version(1, 3, 0), key));
        Assert.Null(UpdateSignature.Verify("unsigned", old, key));
    }
}
