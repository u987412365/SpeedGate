using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace SpeedGate.Network;

internal static class WinDivertNative
{
    // 검색 경로의 동명 DLL을 사용하지 않는다.
    private const string Library = "SpeedGate.WinDivert";
    private static readonly Lock OpenLock = new();
    private static readonly Lazy<nint> Module = new(LoadVerified);

    static WinDivertNative()
    {
        NativeLibrary.SetDllImportResolver(typeof(WinDivertNative).Assembly,
            (name, _, _) => name == Library ? Module.Value : 0);
    }

    private static nint LoadVerified()
    {
        string root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (!Path.IsPathFullyQualified(root))
        {
            throw new DirectoryNotFoundException();
        }
        var dir = Directory.CreateDirectory(Path.Combine(root, "SpeedGate.WinDivert.2.2.2-A"));
        if (dir.Attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            throw new UnauthorizedAccessException();
        }
        var assembly = typeof(WinDivertNative).Assembly;
        var dll = Extract(assembly, dir.FullName, "WinDivert.dll",
            "C1E060EE19444A259B2162F8AF0F3FE8C4428A1C6F694DCE20DE194AC8D7D9A2");
        Extract(assembly, dir.FullName, "WinDivert64.sys",
            "8DA085332782708D8767BCACE5327A6EC7283C17CFB85E40B03CD2323A90DDC2");
        Extract(assembly, dir.FullName, "LICENSE.txt", null);
        return NativeLibrary.Load(dll, assembly, DllImportSearchPath.System32);
    }

    private static string Extract(Assembly assembly, string directory, string name, string? hash)
    {
        string path = Path.Combine(directory, name);
        if (!File.Exists(path))
        {
            using var source = assembly.GetManifestResourceStream("Native." + name)
                ?? throw new InvalidDataException();
            using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            source.CopyTo(file);
        }

        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
        {
            throw new UnauthorizedAccessException();
        }
        if (hash != null)
        {
            using var file = File.OpenRead(path);
            if (Convert.ToHexString(SHA256.HashData(file)) != hash)
            {
                throw new CryptographicException();
            }
        }
        return path;
    }

    internal sealed class Handle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public Handle() : base(true) { }

        protected override bool ReleaseHandle() => WinDivertClose(handle);
    }

    [DllImport(Library, ExactSpelling = true, SetLastError = true)]
    internal static extern bool WinDivertHelperCompileFilter([MarshalAs(UnmanagedType.LPStr)] string filter,
        int layer, nint compiled, uint size, out nint error, out uint position);

    internal static Handle Open(string filter)
    {
        // 첫 핸들이 드라이버 서비스를 설치하고 시작하는 동안 다른 필터의 열기 요청을 대기시킨다.
        lock (OpenLock)
        {
            return OpenCore(filter);
        }
    }

    private static Handle OpenCore(string filter)
    {
        var handle = WinDivertOpen(filter, 0, 0, 0);
        if (handle.IsInvalid)
        {
            throw new Win32Exception();
        }
        // 큐 크기 2 MiB, 최대 지연 설정 1000 ms, 최대 2048개
        if (!WinDivertSetParam(handle, 2, 2 * 1024 * 1024) ||
            !WinDivertSetParam(handle, 1, 1000) || !WinDivertSetParam(handle, 0, 2048))
        {
            int error = Marshal.GetLastWin32Error();
            handle.Dispose();
            throw new Win32Exception(error);
        }
        return handle;
    }

    [DllImport(Library, ExactSpelling = true, SetLastError = true)]
    private static extern Handle WinDivertOpen([MarshalAs(UnmanagedType.LPStr)] string filter, int layer, short priority, ulong flags);

    [DllImport(Library, SetLastError = true)]
    private static extern bool WinDivertSetParam(Handle handle, int parameter, ulong value);

    [DllImport(Library, SetLastError = true)]
    internal static extern bool WinDivertRecv(Handle handle, [Out] byte[] packet, uint capacity, out uint length, [Out] byte[] address);

    [DllImport(Library, SetLastError = true)]
    internal static extern bool WinDivertSend(Handle handle, byte[] packet, uint length, out uint sent, byte[] address);

    [DllImport(Library, SetLastError = true)]
    internal static extern bool WinDivertShutdown(Handle handle, int how);

    [DllImport(Library)]
    private static extern bool WinDivertClose(nint handle);
}
