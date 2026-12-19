using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using SpeedGate.Core;

namespace SpeedGate.Desktop;

internal static class Updates
{
    private static readonly Version Current = new(typeof(Updates).Assembly.GetName().Version!.ToString(3));
    private const string Repo = "u987412365/SpeedGate";
    private const string Marker = "current.txt";

    private static string DirectoryPath(bool create)
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (!Path.IsPathFullyQualified(root)) throw new InvalidDataException();
        var dir = new DirectoryInfo(Path.Combine(root, "SpeedGate.Updates"));
        if (create) dir.Create();
        if (dir.Exists && dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException();
        return dir.FullName;
    }

    // 원래의 휴대용 파일을 덮어쓰지 않는다. 이전 실행에서 완전히 검증한 최신본만 연다.
    public static bool StartPrepared()
    {
        try
        {
            var dir = DirectoryPath(false);
            var marker = new FileInfo(Path.Combine(dir, Marker));
            if (!marker.Exists || marker.Length > 1024 || marker.Attributes.HasFlag(FileAttributes.ReparsePoint))
                return false;
            var update = UpdateSignature.Read(File.ReadAllText(marker.FullName), Current);
            if (update == null) return false;
            var path = Path.Combine(dir, update.CacheFileName);
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) return false;
            using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (!update.Matches(file) || FileVersionInfo.GetVersionInfo(path).FileVersion != $"{update.Version}.0")
                return false;
            using var child = Process.Start(new ProcessStartInfo(path) { UseShellExecute = false, WorkingDirectory = dir });
            return child != null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    internal sealed record Offer(UpdateSignature Update, long Size, string Notes);

    private static HttpClient CreateClient()
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            MaxResponseContentBufferSize = 1024 * 1024,
            Timeout = TimeSpan.FromSeconds(20)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"SpeedGate/{Current}");
        return client;
    }

    public static async Task<Offer?> CheckAsync(CancellationToken ct)
    {
        using var client = CreateClient();
        using var json = JsonDocument.Parse(await client.GetByteArrayAsync(
            $"https://api.github.com/repos/{Repo}/releases/latest", ct));
        var release = json.RootElement;
        var tag = release.GetProperty("tag_name").GetString();
        if (release.GetProperty("draft").GetBoolean() || release.GetProperty("prerelease").GetBoolean() ||
            tag is not ['v', ..]) throw new InvalidDataException();
        var body = release.GetProperty("body").GetString() ?? "";
        var update = UpdateSignature.Read(body, new Version(0, 0, 0));
        if (update == null || tag != $"v{update.Version}") throw new InvalidDataException();
        if (update.Version <= Current) return null;
        var asset = release.GetProperty("assets").EnumerateArray().Single(a =>
            a.GetProperty("name").GetString() == update.FileName);
        long size = asset.GetProperty("size").GetInt64();
        if (size is <= 0 or > UpdateSignature.MaxBytes ||
            asset.GetProperty("digest").GetString() != $"sha256:{update.Hash}") throw new InvalidDataException();

        string notes = body.Split("### 업데이트 검증", 2)[0].Trim();
        return new Offer(update, size, notes);
    }

    public static async Task InstallAsync(Offer offer, IProgress<int> progress, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        var ct = timeout.Token;
        using var client = CreateClient();
        var (update, size, _) = offer;
        var next = update.Version;
        string tag = $"v{next}";
        using var response = await DownloadAsync(client, new Uri(
            $"https://github.com/{Repo}/releases/download/{tag}/{update.FileName}"), ct);
        response.EnsureSuccessStatusCode();
        string dir = DirectoryPath(true);
        string stage = Path.Combine(dir, Path.GetRandomFileName());
        string marker = stage + ".txt";
        try
        {
            await using (var file = new FileStream(stage, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                using var input = await response.Content.ReadAsStreamAsync(ct);
                byte[] buffer = new byte[81920];
                int lastPercent = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, ct)) != 0)
                {
                    if (file.Length + read > size) throw new InvalidDataException();
                    await file.WriteAsync(buffer.AsMemory(0, read), ct);
                    int percent = (int)(file.Position * 100 / size);
                    if (percent > lastPercent)
                    {
                        lastPercent = percent;
                        progress.Report(percent);
                    }
                }
                file.Position = 0;
                if (file.Length != size || !update.Matches(file)) throw new InvalidDataException();
            }
            if (FileVersionInfo.GetVersionInfo(stage).FileVersion != $"{next}.0") throw new InvalidDataException();
            File.Move(stage, Path.Combine(dir, update.CacheFileName), true);
            await using (var metadata = File.Open(marker, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await metadata.WriteAsync(System.Text.Encoding.UTF8.GetBytes(update.Stamp), ct);
            }
            File.Move(marker, Path.Combine(dir, Marker), true);
            ct.ThrowIfCancellationRequested();
            if (!StartPrepared()) throw new InvalidDataException();
        }
        finally
        {
            File.Delete(stage);
            File.Delete(marker);
        }
    }

    private static async Task<HttpResponseMessage> DownloadAsync(HttpClient client, Uri url, CancellationToken ct)
    {
        using var redirect = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (redirect.StatusCode is not (HttpStatusCode.Redirect or HttpStatusCode.TemporaryRedirect or HttpStatusCode.Moved) ||
            redirect.Headers.Location is not { IsAbsoluteUri: true } target ||
            target.Scheme != Uri.UriSchemeHttps || target.Host != "release-assets.githubusercontent.com" ||
            !target.IsDefaultPort) throw new InvalidDataException();
        return await client.GetAsync(target, HttpCompletionOption.ResponseHeadersRead, ct);
    }
}
