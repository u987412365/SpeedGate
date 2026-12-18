using System.Buffers.Binary;
using System.ComponentModel;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace SpeedGate.Network;

internal static class UdpEndpoints
{
    // 이중 스택 소켓과 와일드카드 바인딩 때문에 양쪽 주소 패밀리에서 소유자가
    // 하나인 포트만 사용한다. 원격 HTTPS 포트 외의 UDP는 통과시킨다.
    internal static ushort[] Read(int pid) => Read(new HashSet<int> { pid });

    internal static ushort[] Read(IReadOnlySet<int> selected)
    {
        var owners = new Dictionary<ushort, int>();
        if (Socket.OSSupportsIPv4) Collect(owners, false);
        if (Socket.OSSupportsIPv6) Collect(owners, true);
        return owners.Where(p => p.Value > 4 && selected.Contains(p.Value)).Select(p => p.Key).Order().ToArray();
    }

    private static void Collect(Dictionary<ushort, int> owners, bool ipv6)
    {
        int size = 0;
        byte[]? buffer = null;
        for (int attempt = 0; attempt < 4; attempt++)
        {
            int error = GetExtendedUdpTable(buffer, ref size, false, ipv6 ? 23 : 2, 1, 0);
            if (error == 122 && size is >= 4 and <= 16_777_216)
            {
                buffer = new byte[size];
                continue;
            }
            if (error != 0 || buffer == null) throw new Win32Exception(error);
            Merge(owners, buffer, ipv6);
            return;
        }
        throw new Win32Exception(122);
    }

    internal static void Merge(Dictionary<ushort, int> owners, ReadOnlySpan<byte> table, bool ipv6)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(table);
        int stride = ipv6 ? 28 : 12;
        if (count < 0 || count > (table.Length - 4) / stride) throw new InvalidDataException();
        for (int i = 0; i < count; i++)
        {
            var row = table.Slice(4 + i * stride, stride);
            ushort port = BinaryPrimitives.ReadUInt16BigEndian(row[^8..]);
            int owner = BinaryPrimitives.ReadInt32LittleEndian(row[^4..]);
            if (port == 0) continue;
            if (!owners.TryAdd(port, owner) && owners[port] != owner) owners[port] = 0;
        }
    }

    internal static IEnumerable<string> Filters(ushort[] ports, bool upload)
    {
        string direction = upload ? "outbound" : "inbound";
        string remote = upload ? "Dst" : "Src";
        string local = upload ? "Src" : "Dst";
        foreach (var chunk in ports.Chunk(32))
        {
            yield return $"{direction} and !loopback and udp and udp.{remote}Port == 443 and (" +
                string.Join(" or ", chunk.Select(p => $"udp.{local}Port == {p}")) + ")";
        }
    }

    [DllImport("iphlpapi.dll")]
    private static extern int GetExtendedUdpTable([Out] byte[]? table, ref int size, bool sort, int family, int tableClass, int reserved);
}
