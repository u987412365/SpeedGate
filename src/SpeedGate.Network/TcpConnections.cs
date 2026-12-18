using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace SpeedGate.Network;

internal sealed record TcpFlow(IPAddress Local, ushort LocalPort, IPAddress Remote, ushort RemotePort)
{
    internal string Match => Tuple(false);

    internal string Tuple(bool upload)
    {
        var family = Local.AddressFamily == AddressFamily.InterNetwork ? "ip" : "ipv6";
        var (src, dst) = upload ? ("Dst", "Src") : ("Src", "Dst");
        return $"({family}.{dst}Addr == {Local} and {family}.{src}Addr == {Remote} and " +
            $"tcp.{dst}Port == {LocalPort} and tcp.{src}Port == {RemotePort})";
    }
}

internal static class TcpConnections
{
    private const int Established = 5;
    private const int OwnerPidAll = 5;
    private const int InsufficientBuffer = 122;

    internal static Process? FindService()
    {
        // 실행 파일명만 일치하는 다른 프로세스는 허용하지 않는다.
        nint manager = OpenSCManagerW(null, null, 1);
        if (manager == 0)
        {
            throw new Win32Exception();
        }
        try
        {
            nint service = OpenServiceW(manager, "GamingServicesNet", 4);
            if (service == 0)
            {
                int error = Marshal.GetLastWin32Error();
                return error == 1060 ? null : throw new Win32Exception(error);
            }
            try
            {
                // SERVICE_STATUS_PROCESS: current state = DWORD 1, PID = DWORD 7
                var status = new int[9];
                if (!QueryServiceStatusEx(service, 0, status, 36, out _))
                {
                    throw new Win32Exception();
                }
                if (status[1] != 4 || status[7] <= 0)
                {
                    return null;
                }
                var process = Process.GetProcessById(status[7]);
                try
                {
                    if (process.ProcessName.Equals("gamingservicesnet", StringComparison.OrdinalIgnoreCase)
                        && !process.HasExited)
                    {
                        return process;
                    }
                }
                catch
                {
                    process.Dispose();
                    throw;
                }
                process.Dispose();
                return null;
            }
            finally
            {
                CloseServiceHandle(service);
            }
        }
        finally
        {
            CloseServiceHandle(manager);
        }
    }

    internal static TcpFlow[] Read(int pid) => Read(new HashSet<int> { pid });

    internal static TcpFlow[] Read(IReadOnlySet<int> owners)
    {
        var flows = new List<TcpFlow>();
        if (Socket.OSSupportsIPv4)
        {
            ReadTable(false, owners, flows);
        }
        if (Socket.OSSupportsIPv6)
        {
            ReadTable(true, owners, flows);
        }
        return flows.Distinct().OrderBy(f => f.LocalPort).ThenBy(f => f.Match, StringComparer.Ordinal).ToArray();
    }

    private static void ReadTable(bool ipv6, IReadOnlySet<int> owners, List<TcpFlow> flows)
    {
        int size = 0;
        byte[]? buffer = null;
        for (int attempt = 0; attempt < 4; attempt++)
        {
            int error = GetExtendedTcpTable(buffer, ref size, false, ipv6 ? 23 : 2, OwnerPidAll, 0);
            if (error == InsufficientBuffer && size is >= 4 and <= 16_777_216)
            {
                buffer = new byte[size];
                continue;
            }
            if (error != 0 || buffer == null)
            {
                throw new Win32Exception(error);
            }

            int count = BinaryPrimitives.ReadInt32LittleEndian(buffer);
            int stride = ipv6 ? 56 : 24;
            if (count < 0 || count > (buffer.Length - 4) / stride)
            {
                throw new InvalidDataException();
            }
            for (int i = 0; i < count; i++)
            {
                var row = buffer.AsSpan(4 + i * stride, stride);
                int pid = BinaryPrimitives.ReadInt32LittleEndian(row[^4..]);
                if (owners.Contains(pid) && Parse(row, ipv6, pid) is { } flow)
                {
                    flows.Add(flow);
                }
            }
            return;
        }
        throw new Win32Exception(InsufficientBuffer);
    }

    internal static TcpFlow? Parse(ReadOnlySpan<byte> row, bool ipv6, int pid)
    {
        // MIB_TCPROW_OWNER_PID, MIB_TCP6ROW_OWNER_PID. 포트는 네트워크 바이트 순서다.
        if (pid <= 0 || row.Length != (ipv6 ? 56 : 24) ||
            BinaryPrimitives.ReadInt32LittleEndian(row[^4..]) != pid ||
            BinaryPrimitives.ReadInt32LittleEndian(row[(ipv6 ? 48 : 0)..]) != Established)
        {
            return null;
        }

        var local = new IPAddress(ipv6 ? row[..16] : row[4..8]);
        var remote = new IPAddress(ipv6 ? row[24..40] : row[12..16]);
        ushort source = BinaryPrimitives.ReadUInt16BigEndian(row[(ipv6 ? 20 : 8)..]);
        ushort destination = BinaryPrimitives.ReadUInt16BigEndian(row[(ipv6 ? 44 : 16)..]);
        if (source == 0 || destination == 0 || IPAddress.IsLoopback(remote) ||
            IPAddress.IsLoopback(local) || local.Equals(remote) || remote.IsIPv6LinkLocal ||
            local.IsIPv6LinkLocal || local.Equals(IPAddress.Any) || local.Equals(IPAddress.IPv6Any) ||
            remote.Equals(IPAddress.Any) || remote.Equals(IPAddress.IPv6Any))
        {
            return null;
        }
        return new TcpFlow(local, source, remote, destination);
    }

    [DllImport("iphlpapi.dll")]
    private static extern int GetExtendedTcpTable([Out] byte[]? table, ref int size, bool sort, int family, int tableClass, int reserved);

    [DllImport("advapi32.dll", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint OpenSCManagerW(string? machine, string? database, int access);

    [DllImport("advapi32.dll", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint OpenServiceW(nint manager, string name, int access);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool QueryServiceStatusEx(nint service, int level, [Out] int[] status, int length, out int needed);

    [DllImport("advapi32.dll")]
    private static extern bool CloseServiceHandle(nint handle);
}
