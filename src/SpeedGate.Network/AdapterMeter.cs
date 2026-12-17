using System.Net.NetworkInformation;

namespace SpeedGate.Network;

public sealed record AdapterDelta(string Name, Bytes Traffic);

internal sealed class AdapterMeter
{
    private Dictionary<string, Bytes> _previous = [];

    public AdapterDelta[] Sample()
    {
        var names = new Dictionary<string, string>();
        var current = new Dictionary<string, Bytes>();
        try
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up ||
                    adapter.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                {
                    continue;
                }

                names[adapter.Id] = adapter.Name;
                var stats = adapter.GetIPStatistics();
                current[adapter.Id] = new Bytes(stats.BytesReceived, stats.BytesSent);
            }
        }
        catch (NetworkInformationException)
        {
            current.Clear();
        }
        return Difference(current, names);
    }

    internal AdapterDelta[] Difference(Dictionary<string, Bytes> current, Dictionary<string, string> names)
    {
        var deltas = new List<AdapterDelta>();
        foreach (var (id, now) in current)
        {
            if (_previous.TryGetValue(id, out var prior)
                && now.Received >= prior.Received && now.Sent >= prior.Sent)
            {
                deltas.Add(new AdapterDelta(names[id],
                    new Bytes(now.Received - prior.Received, now.Sent - prior.Sent)));
            }
        }
        _previous = current;
        // VPN과 가상 스위치에서 같은 전송을 다시 셀 수 있으므로 인터페이스별로 유지한다.
        return deltas.OrderByDescending(a => a.Traffic.Received + a.Traffic.Sent)
            .ThenBy(a => a.Name, StringComparer.Ordinal).ToArray();
    }
}
