using System.Net.NetworkInformation;

namespace SpeedGate.Network;

internal sealed class AdapterMeter
{
    private Dictionary<string, Bytes> _previous = [];

    public Bytes? Sample()
    {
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

                var stats = adapter.GetIPStatistics();
                current[adapter.Id] = new Bytes(stats.BytesReceived, stats.BytesSent);
            }
        }
        catch (NetworkInformationException)
        {
            current.Clear();
        }
        return Difference(current);
    }

    internal Bytes? Difference(Dictionary<string, Bytes> current)
    {
        long received = 0, sent = 0;
        bool available = false;
        foreach (var (id, now) in current)
        {
            if (_previous.TryGetValue(id, out var prior)
                && now.Received >= prior.Received && now.Sent >= prior.Sent)
            {
                received += now.Received - prior.Received;
                sent += now.Sent - prior.Sent;
                available = true;
            }
        }
        _previous = current;
        return available ? new Bytes(received, sent) : null;
    }
}
