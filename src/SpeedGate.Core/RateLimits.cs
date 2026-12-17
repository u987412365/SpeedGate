using System.Globalization;

namespace SpeedGate.Core;

public sealed record RateLimits(decimal Download, decimal Upload)
{
    public bool IsValid => Valid(Download) && Valid(Upload) && (Download > 0 || Upload > 0);

    private static bool Valid(decimal value) => value == 0 || value is >= 1 and <= 1000;

    public static RateLimits? Parse(string down, string up)
    {
        static bool Read(string text, out decimal value) =>
            decimal.TryParse(text.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);

        if (!Read(down, out var download) || !Read(up, out var upload))
        {
            return null;
        }
        var limits = new RateLimits(download, upload);
        return limits.IsValid ? limits : null;
    }
}
