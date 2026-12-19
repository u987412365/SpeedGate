using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using SpeedGate.Core;

namespace SpeedGate.Network;

internal sealed class PacketPump(decimal mbps = 50)
{
    private readonly RateBudget _budget = new(mbps);
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private long _bytes;

    internal long BytesSent => Interlocked.Read(ref _bytes);

    internal async Task RunAsync(string[] filters, CancellationToken stop)
    {
        using var group = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var workers = filters.Select(filter => Task.Factory.StartNew(
            () => Run(filter, group.Token), CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        // 한 필터라도 종료되면 나머지도 해제하고 모든 핸들이 닫힌 후 오류를 전달한다.
        await Task.WhenAny(workers).ConfigureAwait(false);
        group.Cancel();
        await Task.WhenAll(workers).ConfigureAwait(false);
    }

    private void Run(string filter, CancellationToken stop)
    {
        if (stop.IsCancellationRequested)
        {
            return;
        }
        var packet = new byte[65535 + 40];
        var address = new byte[80]; // WINDIVERT_ADDRESS v2
        using var handle = WinDivertNative.Open(filter);
        using var registration = stop.Register(() => WinDivertNative.WinDivertShutdown(handle, 1));
        while (true)
        {
            if (!WinDivertNative.WinDivertRecv(handle, packet, (uint)packet.Length, out uint length, address))
            {
                int error = Marshal.GetLastWin32Error();
                if (stop.IsCancellationRequested && error is 232 or 995 or 6)
                {
                    return;
                }
                throw new Win32Exception(error);
            }

            // 해제 시 큐에 있던 패킷은 지연 없이 원형 그대로 전달한다.
            if (!stop.IsCancellationRequested)
            {
                TimeSpan wait;
                lock (_budget)
                {
                    wait = _budget.Reserve((int)length, _clock.Elapsed);
                }
                if (wait > TimeSpan.Zero)
                {
                    stop.WaitHandle.WaitOne((int)Math.Ceiling(wait.TotalMilliseconds));
                }
            }
            if (!WinDivertNative.WinDivertSend(handle, packet, length, out uint sent, address) || sent != length)
            {
                throw new Win32Exception();
            }
            Interlocked.Add(ref _bytes, sent);
        }
    }
}
