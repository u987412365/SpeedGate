using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SpeedGate.Contracts;

namespace SpeedGate.App.ViewModels;

public sealed record ProcessDetails(string Title, ImageSource? Icon)
{
    // 한 번에 한 Worker가 조회한다. 경로는 화면, 설정, 로그에 남기지 않는다.
    private static readonly Dictionary<string, ProcessDetails> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static ProcessDetails Read(ProcessRate row)
    {
        string title = row.Name.ToLowerInvariant() switch
        {
            "gamingservicesnet" => "Xbox Gaming Services · 네트워크",
            "gamingservices" => "Gaming Services · 시스템",
            _ => row.Name
        };
        try
        {
            if (row.Pid <= 4 || row.Name == "식별 불가")
            {
                return new(title, null);
            }
            using var process = Process.GetProcessById(row.Pid);
            if (process.StartTime > row.Observed || process.MainModule?.FileName is not string path ||
                path.StartsWith(@"\\") || !System.IO.Path.IsPathFullyQualified(path))
            {
                return new(title, null);
            }
            if (Cache.TryGetValue(path, out var known))
            {
                return known;
            }
            if (title == row.Name && FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim() is { Length: > 0 } label)
            {
                title = label;
            }
            BitmapSource? icon = null;
            if (ExtractIconEx(path, 0, out var handle, 0, 1) == 1 && handle != 0)
            {
                try
                {
                    icon = Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    icon.Freeze();
                }
                finally
                {
                    DestroyIcon(handle);
                }
            }
            if (Cache.Count >= 256)
            {
                Cache.Clear();
            }
            return Cache[path] = new(title, icon);
        }
        catch (Exception)
        {
            // 보호된 실행 파일의 메타데이터를 읽지 못해도 측정은 계속한다.
            return new(title, null);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string file, int index, out nint large, nint small, uint count);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(nint handle);
}
