using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace SpeedGate.Network;

public sealed record AdapterDelta(string Id, string Name, Bytes Traffic);

internal enum RoutePriority { Local, Gateway, Preferred }

internal sealed record AdapterInfo(string Name, RoutePriority Route = RoutePriority.Local);

internal sealed class AdapterMeter
{
    private Dictionary<string, Bytes> _previous = [];
    private string? _selected;

    [DllImport("iphlpapi.dll")]
    private static extern uint GetBestInterface(uint destination, out uint index);

    public AdapterDelta[] Sample()
    {
        var info = new Dictionary<string, AdapterInfo>();
        var current = new Dictionary<string, Bytes>();
        // 1.1.1.1에 대한 로컬 경로 조회만 수행한다. 네트워크 요청을 보내지 않는다.
        uint route = GetBestInterface(0x01010101, out uint index) == 0 ? index : 0;
        NetworkInterface[] interfaces;
        try
        {
            interfaces = NetworkInterface.GetAllNetworkInterfaces();
        }
        catch (NetworkInformationException)
        {
            _previous.Clear();
            return [];
        }

        foreach (var adapter in interfaces)
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                adapter.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel ||
                IsFilter(adapter.Name) || IsFilter(adapter.Description))
            {
                continue;
            }

            try
            {
                var properties = adapter.GetIPProperties();
                bool preferred = route != 0 && adapter.Supports(NetworkInterfaceComponent.IPv4)
                    && properties.GetIPv4Properties()?.Index == route;
                var priority = preferred ? RoutePriority.Preferred :
                    properties.GatewayAddresses.Count > 0 ? RoutePriority.Gateway : RoutePriority.Local;
                var stats = adapter.GetIPStatistics();
                info[adapter.Id] = new AdapterInfo(adapter.Name, priority);
                current[adapter.Id] = new Bytes(stats.BytesReceived, stats.BytesSent);
            }
            catch (NetworkInformationException)
            {
                // 열거 도중 분리된 장치가 있어도 나머지 장치의 측정을 계속한다.
            }
        }
        return Difference(current, info);
    }

    internal static bool IsFilter(string text)
    {
        return text.Contains("LightWeight Filter", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Light Weight Filter", StringComparison.OrdinalIgnoreCase)
            || text.Contains("WFP Native MAC Layer", StringComparison.OrdinalIgnoreCase)
            || text.Contains("WFP 802.3 MAC Layer", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Packet Scheduler", StringComparison.OrdinalIgnoreCase)
            || text.Contains("패킷 스케줄러", StringComparison.Ordinal)
            || text.Contains("NDIS Capture", StringComparison.OrdinalIgnoreCase);
    }

    internal AdapterDelta[] Difference(Dictionary<string, Bytes> current, Dictionary<string, AdapterInfo> info)
    {
        var deltas = new List<AdapterDelta>();
        foreach (var (id, now) in current)
        {
            if (_previous.TryGetValue(id, out var prior)
                && now.Received >= prior.Received && now.Sent >= prior.Sent)
            {
                deltas.Add(new AdapterDelta(id, info[id].Name,
                    new Bytes(now.Received - prior.Received, now.Sent - prior.Sent)));
            }
        }
        _previous = current;

        // 게이트웨이가 있는 연결은 매초 트래픽 순위나 경로 메트릭이 바뀌어도 유지한다.
        var ordered = deltas.OrderByDescending(a => info[a.Id].Route != RoutePriority.Local)
            .ThenByDescending(a => a.Id == _selected)
            .ThenByDescending(a => info[a.Id].Route)
            .ThenByDescending(a => a.Traffic.Received + a.Traffic.Sent)
            .ThenBy(a => a.Name, StringComparer.Ordinal).ToArray();
        _selected = ordered.FirstOrDefault()?.Id;
        return ordered;
    }
}
