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
    public DateTime? Started { get; init; }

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
            var started = process.StartTime;
            if (started > row.Observed) return new(title, null);
            // MainModule은 대상 메모리를 읽을 권한이 필요하다. 경로만 제한된 조회 권한으로 얻는다.
            using var query = OpenProcess(0x1000, false, row.Pid);
            var pathBuffer = new System.Text.StringBuilder(1024);
            int size = pathBuffer.Capacity;
            string? path = !query.IsInvalid && QueryFullProcessImageNameW(query, 0, pathBuffer, ref size)
                ? pathBuffer.ToString() : null;
            if (path == null || path.StartsWith(@"\\") || !System.IO.Path.IsPathFullyQualified(path))
            {
                return new(title, WindowIcon(process)) { Started = started };
            }
            if (Cache.TryGetValue(path, out var known)) return known with { Started = started };
            try
            {
                if (title == row.Name && FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim() is { Length: > 0 } label)
                    title = label;
            }
            catch (Exception) { /* 설명이 없어도 아이콘은 별도로 조회한다. */ }

            BitmapSource? icon = null;
            if (ExtractIconEx(path, 0, out var handle, 0, 1) == 1 && handle != 0)
                icon = TakeIcon(handle);
            icon ??= WindowIcon(process);
            if (icon == null && SHGetFileInfoW(path, 0, out var info, (uint)Marshal.SizeOf<ShellInfo>(), 0x100) != 0)
                icon = TakeIcon(info.Icon);

            var result = new ProcessDetails(title, icon);
            if (icon != null)
            {
                if (Cache.Count >= 256) Cache.Clear();
                Cache[path] = result;
            }
            return result with { Started = started };
        }
        catch (Exception)
        {
            // 보호된 실행 파일의 메타데이터를 읽지 못해도 측정은 계속한다.
            return new(title, null);
        }
    }

    private static BitmapSource? WindowIcon(Process process)
    {
        var window = process.MainWindowHandle;
        if (window == 0) return null;
        var icon = GetClassLongPtrW(window, -14);
        if (icon == 0) icon = GetClassLongPtrW(window, -34);
        return icon == 0 ? null : TakeIcon(CopyIcon(icon));
    }

    private static BitmapSource? TakeIcon(nint handle)
    {
        if (handle == 0) return null;
        try
        {
            var image = Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        catch (Exception) { return null; }
        finally { DestroyIcon(handle); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellInfo
    {
        public nint Icon;
        public int Index;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
    }

    [DllImport("kernel32.dll")]
    private static extern Microsoft.Win32.SafeHandles.SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern bool QueryFullProcessImageNameW(Microsoft.Win32.SafeHandles.SafeProcessHandle process,
        uint flags, System.Text.StringBuilder path, ref int size);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nuint SHGetFileInfoW(string path, uint attributes, out ShellInfo info, uint size, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetClassLongPtrW(nint window, int index);

    [DllImport("user32.dll")]
    private static extern nint CopyIcon(nint icon);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string file, int index, out nint large, nint small, uint count);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(nint handle);
}
