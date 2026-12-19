using System.Diagnostics;
using SpeedGate.Contracts;

namespace SpeedGate.App.ViewModels;

// Worker에서만 호출한다. UI 스레드에서 유휴 프로세스를 열지 않는다.
public sealed class ProcessLifetime
{
    private readonly Dictionary<int, ProcessRate> _known = [];
    private DateTime _nextCheck;

    public IReadOnlySet<string>? RunningNames { get; private set; }

    private static HashSet<string>? ReadRunningNames()
    {
        Process[] processes;
        try
        {
            processes = Process.GetProcesses();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var process in processes)
        {
            using (process)
            {
                try { names.Add(process.ProcessName); }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // 조회 중 종료되거나 접근할 수 없는 항목은 건너뛴다.
                }
            }
        }
        return names;
    }

    public HashSet<int> Update(TrafficSnapshot snapshot, ProcessDetails[] details, bool checkFavorites = false)
    {
        var ended = new HashSet<int>();
        foreach (var (row, detail) in snapshot.Processes.Zip(details))
        {
            if (_known.TryGetValue(row.Pid, out var prior) &&
                (prior.Name != row.Name || detail.Started > prior.Observed))
                ended.Add(row.Pid);
            _known[row.Pid] = row;
        }
        if (snapshot.SampleTime < _nextCheck) return ended;
        _nextCheck = snapshot.SampleTime.AddSeconds(5);
        // 통신 기록이 없는 즐겨찾기도 구분한다. 게시한 집합은 수정하지 않는다.
        RunningNames = checkFavorites ? ReadRunningNames() : null;
        foreach (var (pid, row) in _known.ToArray())
        {
            if (row.Observed >= snapshot.SampleTime) continue;
            bool expired = snapshot.SampleTime - row.Observed > TimeSpan.FromSeconds(60);
            try
            {
                using var process = Process.GetProcessById(pid);
                if (row.Name != "식별 불가" && !process.HasExited && process.StartTime <= row.Observed) continue;
                if (row.Name == "식별 불가" && !expired) continue;
            }
            catch (ArgumentException) { } // 이미 종료됨
            catch (Exception) { if (!expired) continue; }
            _known.Remove(pid);
            ended.Add(pid);
        }
        return ended;
    }
}
