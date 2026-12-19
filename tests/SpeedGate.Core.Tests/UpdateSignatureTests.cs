using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace SpeedGate.Core.Tests;

public sealed class UpdateSignatureTests
{
    [Fact]
    public void Published057StampUsesEmbeddedKeyAndRejectsTampering()
    {
        const string stamp = "SpeedGate-win-x64|0.5.7|58c3de1d450a53fd75a738fd72d706ee7c63b6f114139ca158b46c0ba9098160|MEYCIQDNnymFHJBaqvgBf5MTmlq1Y4xr9Fz+xaCnxY2e5KVoOgIhAJ808JE4gJgmeB2S4BBh3azcy2Dm40S0MlEMhqH/cqyj";
        var previous = new Version(0, 5, 6);
        var signed = UpdateSignature.Read(stamp, previous);
        Assert.NotNull(signed);
        Assert.Equal(new Version(0, 5, 7), signed.Version);
        Assert.Null(UpdateSignature.Read(stamp.Replace("0.5.7", "0.5.8"), previous));
        Assert.Null(UpdateSignature.Read(stamp, signed.Version));
    }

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
