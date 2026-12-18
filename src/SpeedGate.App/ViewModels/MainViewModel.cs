using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SpeedGate.Contracts;
using SpeedGate.Core;

namespace SpeedGate.App.ViewModels;

public sealed record AdapterOption(string? Id, string Label);

public sealed partial class ActiveRule(ProcessRate target, RateLimits limits) : ObservableObject
{
    private volatile RateLimits _limits = limits;
    public RateLimits Limits => _limits;
    public ProcessRate Target { get; } = target;
    internal CancellationTokenSource Stop { get; } = new();
    public string Label => $"{Target.Name} ({Target.Pid})  ·  ↓{Display(Limits.Download)} ↑{Display(Limits.Upload)}";
    private static string Display(decimal value) => value == 0 ? "무제한" : value.ToString(CultureInfo.InvariantCulture);

    [ObservableProperty]
    private string _status = "연결 확인 중…";

    internal void Change(RateLimits value)
    {
        _limits = value;
        Status = "변경 중…";
        OnPropertyChanged(nameof(Label));
    }
}

public sealed record ProcessRow(ProcessRate Process, ProcessDetails Details, ActiveRule? Rule, string Unit, bool Admin)
{
    public int Pid => Process.Pid;
    public int GroupSize { get; init; }
    public bool Expanded { get; init; }
    public string PidLabel => GroupSize > 1 ? $"{GroupSize}개" : Pid.ToString();
    public string File => Process.Name == "식별 불가" ? "—" : Process.Name + ".exe";
    public string Down => DisplayRate.Format(Process.DownloadMbps, Unit, true);
    public string Up => DisplayRate.Format(Process.UploadMbps, Unit, true);
    public bool Active => Rule != null;
    public bool CanEdit => GroupSize > 1 || Active || (Admin && Process.CanLimit);
    public bool IsGroup => GroupSize > 1;
    public string ToggleLabel => Expanded ? "접기" : "펼치기";
    public string Action => Active ? "편집" : CanEdit ? "제한 설정" : "제한 불가";
    public string Hint => GroupSize > 1 ? "같은 실행 파일명으로 묶은 합계입니다. 제한은 개별 PID에만 적용합니다." : Rule?.Status ?? (!Admin ? "관리자 권한이 필요합니다." :
        !Process.CanLimit ? "보호된 프로세스이거나 대상을 확인할 수 없습니다." : "전송 속도 제한 설정");
    public string Limit
    {
        get
        {
            if (GroupSize > 1) return "합계";
            if (Rule == null)
            {
                return Process.CanLimit ? "무제한" : "—";
            }
            string Part(decimal rate, string arrow) => rate == 0 ? "" :
                arrow + DisplayRate.Convert(rate, Unit).ToString("0.###", CultureInfo.InvariantCulture) + " ";
            return Part(Rule.Limits.Download, "↓") + Part(Rule.Limits.Upload, "↑") + Unit;
        }
    }
}

public sealed record EditorResult(RateLimits? Limits);

public sealed partial class MainViewModel(
    bool admin, Func<ProcessRow, EditorResult?> edit, Func<string, bool> confirm,
    Func<ProcessRate, Func<RateLimits>, IProgress<string>, CancellationToken, Task<string>> limit) : ObservableObject
{
    public string VersionLabel => $"v{typeof(MainViewModel).Assembly.GetName().Version!.ToString(3)}";
    public string Privilege => admin ? "관리자 권한" : "일반 권한";
    private readonly List<ActiveRule> _rules = [];
    private readonly Dictionary<int, (ProcessRate Rate, ProcessDetails Details)> _recent = [];
    private readonly TrafficHistory _history = new();
    private DateTime _time;
    private readonly HashSet<int> _busy = [];
    private readonly HashSet<string> _expanded = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _order = [];
    private string _sort = "";
    private bool _descending = true;

    [ObservableProperty] private string _updateStatus = "";
    [ObservableProperty] private string _limitStatus = "";
    [ObservableProperty] private string _search = "";
    [ObservableProperty] private string _unit = "Mbps";
    [ObservableProperty] private string _filter = "main";
    [ObservableProperty] private string _allText = "전체";
    [ObservableProperty] private string _liveText = "통신 중";
    [ObservableProperty] private string _limitedText = "제한 중";
    [ObservableProperty] private string _summary = "측정 준비 중";
    [ObservableProperty] private string _downHeader = "다운로드 (Mbps)";
    [ObservableProperty] private string _upHeader = "업로드 (Mbps)";
    [ObservableProperty] private string _download = "—";
    [ObservableProperty] private string _upload = "—";
    [ObservableProperty] private string _peakDown = "—";
    [ObservableProperty] private string _peakUp = "—";
    [ObservableProperty] private RatePoint[] _historyPoints = [];
    [ObservableProperty] private string _status = "측정 준비 중";
    [ObservableProperty] private string _message = "약 3초 후 첫 측정값이 표시됩니다.";
    public ObservableCollection<ProcessRow> Rows { get; } = [];

    public string[] Units { get; } = ["Mbps", "MB/s", "Kbps"];
    partial void OnSearchChanged(string value) => Refresh();
    partial void OnFilterChanged(string value) => Refresh();
    partial void OnUnitChanged(string value)
    {
        UpdateAdapter();
        Refresh();
    }

    [RelayCommand]
    private void Show(string group) => Filter = group;

    [RelayCommand]
    private void Sort(string column)
    {
        if (column == _sort && !_descending)
        {
            _sort = "";
        }
        else
        {
            _descending = column != _sort;
            _sort = column;
        }
        Refresh();
    }

    private void Refresh()
    {
        var rows = _recent.Values.Select(item => new ProcessRow(item.Rate, item.Details,
            _rules.Find(r => r.Target.Pid == item.Rate.Pid && r.Target.Name == item.Rate.Name &&
                (item.Details.Started == null || item.Details.Started <= r.Target.Observed)), Unit, admin)).ToArray();
        static bool Live(ProcessRow row) => row.Process.DownloadMbps > 0 || row.Process.UploadMbps > 0;
        AllText = $"전체  {rows.Length}";
        LiveText = $"통신 중  {rows.Count(Live)}";
        LimitedText = $"제한 중  {_rules.Count}";
        Summary = $"속도 제한 {_rules.Count} / 4   ·   전체 어댑터   ·   {_time:HH:mm:ss} 기준";
        string arrow = _descending ? " ↓" : " ↑";
        DownHeader = $"다운로드 ({Unit})" + (_sort == "down" ? arrow : "");
        UpHeader = $"업로드 ({Unit})" + (_sort == "up" ? arrow : "");
        string query = Search.Trim();
        bool Match(string value) => value.Contains(query, StringComparison.OrdinalIgnoreCase);
        var names = rows.Select(r => r.Process.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _order.RemoveAll(name => !names.Contains(name));
        _expanded.RemoveWhere(name => !names.Contains(name));
        foreach (var name in rows.OrderByDescending(r => r.Process.DownloadMbps + r.Process.UploadMbps)
            .Select(r => r.Process.Name.ToUpperInvariant()).Distinct().Except(_order).ToArray())
        {
            _order.Add(name);
        }
        var rank = _order.Select((name, i) => (name, i)).ToDictionary(e => e.name, e => e.i);
        bool Include(ProcessRow r) => Filter switch
        {
            "main" => query.Length > 0 || r.Active || _busy.Contains(r.Pid),
            "live" => Live(r),
            "limited" => r.Active,
            _ => true
        };
        var filtered = rows.Where(r => Include(r) &&
                (Match(r.File) || Match(r.Details.Title) || Match(r.Pid.ToString())))
            .OrderBy(r => r.Pid).ToArray();
        var groups = filtered.Where(r => !r.Active)
            .GroupBy(r => r.Process.Name.ToUpperInvariant())
            .Select(group =>
            {
                var first = group.First();
                if (group.Count() == 1) return new[] { first };
                var total = first.Process with
                {
                    DownloadMbps = group.Sum(r => r.Process.DownloadMbps),
                    UploadMbps = group.Sum(r => r.Process.UploadMbps)
                };
                var header = first with { Process = total, GroupSize = group.Count(), Expanded = _expanded.Contains(group.Key) };
                return header.Expanded ? group.Prepend(header).ToArray() : [header];
            });
        decimal Key(ProcessRow r) => _sort switch
        {
            "down" => r.Process.DownloadMbps * (_descending ? -1 : 1),
            "up" => r.Process.UploadMbps * (_descending ? -1 : 1),
            _ => rank[r.Process.Name.ToUpperInvariant()]
        };
        // 목록을 매초 다시 바인딩하면 스크롤과 포커스가 초기화된다.
        int index = 0;
        foreach (var next in filtered.Where(r => r.Active).Concat(groups.OrderBy(g => Key(g[0])).SelectMany(g => g)))
        {
            if (index == Rows.Count)
            {
                Rows.Add(next);
            }
            else if (Rows[index] != next)
            {
                Rows[index] = next;
            }
            index++;
        }
        while (Rows.Count > index)
        {
            Rows.RemoveAt(Rows.Count - 1);
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ConfigureAsync(ProcessRow row)
    {
        if (row.GroupSize > 1)
        {
            if (!_expanded.Add(row.Process.Name)) _expanded.Remove(row.Process.Name);
            Refresh();
            return;
        }
        if (!row.CanEdit || edit(row) is not { } result)
        {
            return;
        }
        var target = row.Process;
        if (row.Rule is { } current)
        {
            if (!_rules.Contains(current) || current.Stop.IsCancellationRequested)
            {
                LimitStatus = "대상 제한이 이미 종료됐습니다.";
                return;
            }
            if (result.Limits == null)
            {
                current.Status = "해제 중…";
                current.Stop.Cancel();
            }
            else if (current.Limits != result.Limits)
            {
                current.Change(result.Limits);
                LimitStatus = "변경을 요청했습니다.";
            }
            Refresh();
            return;
        }
        if (result.Limits == null || _rules.Count >= 4 || _rules.Any(r => r.Target.Pid == target.Pid))
        {
            LimitStatus = "서로 다른 PID를 최대 4개까지 제한할 수 있습니다.";
            return;
        }
        var rule = new ActiveRule(target, result.Limits);
        using var cancel = rule.Stop;
        if (!confirm(rule.Label))
        {
            return;
        }
        if (!_recent.TryGetValue(target.Pid, out var latest) || latest.Rate.Name != target.Name ||
            latest.Details.Started > target.Observed)
        {
            LimitStatus = "제한 취소 · 대상이 종료되거나 변경됐습니다.";
            return;
        }
        _rules.Add(rule);
        _busy.Add(target.Pid);
        LimitStatus = "";
        Refresh();
        var progress = new Progress<string>(text =>
        {
            if (!cancel.IsCancellationRequested)
            {
                rule.Status = text;
            }
        });
        try
        {
            LimitStatus = $"{target.Name} ({target.Pid}) · " +
                await limit(target, () => rule.Limits, progress, cancel.Token);
        }
        catch (Exception)
        {
            LimitStatus = "제한 실행 실패 · 연결 상태를 확인하세요.";
        }
        finally
        {
            _rules.Remove(rule);
            Refresh();
        }
    }

    private static readonly AdapterOption Automatic = new(null, "자동 (인터넷 연결 우선)");
    private IReadOnlyList<AdapterRate> _rates = [];
    private string? _preferredId = AdapterPreference.Load();
    private bool _refreshing;
    private bool _saveFailed;

    [ObservableProperty]
    private AdapterOption[] _adapterOptions = [Automatic];

    [ObservableProperty]
    private AdapterOption? _selectedAdapter = Automatic;

    [ObservableProperty]
    private string _currentAdapter = "";

    [ObservableProperty]
    private bool _hasWarning;

    partial void OnSelectedAdapterChanged(AdapterOption? value)
    {
        if (_refreshing || value is null)
        {
            return;
        }

        _preferredId = value.Id;
        _saveFailed = !AdapterPreference.Save(_preferredId);
        UpdateAdapter();
    }

    private void UpdateAdapter()
    {
        var chosen = _rates.FirstOrDefault(a => a.Id == _preferredId);
        var adapter = chosen ?? _rates.FirstOrDefault();
        HistoryPoints = _history.Add(adapter?.Id, new RatePoint(_time, adapter?.DownloadMbps ?? 0, adapter?.UploadMbps ?? 0));
        Download = DisplayRate.Format(adapter?.DownloadMbps, Unit);
        Upload = DisplayRate.Format(adapter?.UploadMbps, Unit);
        PeakDown = "최대 " + DisplayRate.Format(HistoryPoints.Max(p => (decimal?)p.Down), Unit) + " " + Unit;
        PeakUp = "최대 " + DisplayRate.Format(HistoryPoints.Max(p => (decimal?)p.Up), Unit) + " " + Unit;
        CurrentAdapter = adapter is null ? "연결된 어댑터 없음"
            : _preferredId != null && chosen is null ? $"임시 자동 선택 · {adapter.Name}"
            : adapter.Name;
        if (_saveFailed)
        {
            CurrentAdapter += " · 설정 저장 실패";
        }
    }

    public void Update(TrafficSnapshot snapshot, ProcessDetails[] details, IReadOnlySet<int>? ended = null)
    {
        _time = snapshot.SampleTime;
        _rates = snapshot.Adapters;
        var options = _rates.OrderBy(a => a.Name, StringComparer.Ordinal)
            .Select(a => new AdapterOption(a.Id, a.Name)).Prepend(Automatic).ToList();
        if (_preferredId != null && !options.Any(a => a.Id == _preferredId))
        {
            options.Add(new AdapterOption(_preferredId, "저장한 어댑터 (연결 끊김)"));
        }

        if (!AdapterOptions.SequenceEqual(options))
        {
            // ItemsSource 교체 중 발생하는 선택 해제는 사용자 입력으로 저장하지 않는다.
            _refreshing = true;
            try
            {
                AdapterOptions = options.ToArray();
                SelectedAdapter = AdapterOptions.First(a => a.Id == _preferredId);
            }
            finally
            {
                _refreshing = false;
            }
        }
        UpdateAdapter();
        // 통신이 없는 동안에도 같은 프로세스의 위치와 주요 앱 분류를 유지한다.
        foreach (var (pid, item) in _recent.ToArray())
        {
            if (ended?.Contains(pid) == true)
            {
                _rules.Find(rule => rule.Target.Pid == pid)?.Stop.Cancel();
                _recent.Remove(pid);
                _busy.Remove(pid);
                continue;
            }
            _recent[pid] = (item.Rate with { DownloadMbps = 0, UploadMbps = 0 }, item.Details);
        }
        for (int i = 0; i < snapshot.Processes.Count; i++)
        {
            var rate = snapshot.Processes[i];
            if (rate.DownloadMbps + rate.UploadMbps >= 0.01m)
            {
                _busy.Add(rate.Pid);
            }
            _recent[rate.Pid] = (rate, details[i]);
        }
        Status = snapshot.Warning == null ? "모니터링 중" : "측정 확인 필요";
        HasWarning = snapshot.Warning != null;
        Message = snapshot.Warning ?? "";
        Refresh();
    }
}
