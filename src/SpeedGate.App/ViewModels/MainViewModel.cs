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
    public string File => Process.Name == "식별 불가" ? "—" : Process.Name + ".exe";
    public string Down => DisplayRate.Format(Process.DownloadMbps, Unit, true);
    public string Up => DisplayRate.Format(Process.UploadMbps, Unit, true);
    public bool Active => Rule != null;
    public bool CanEdit => Active || (Admin && Process.CanLimit);
    public string Action => Active ? "편집" : CanEdit ? "제한 설정" : "제한 불가";
    public string Hint => Rule?.Status ?? (!Admin ? "관리자 권한이 필요합니다." :
        !Process.CanLimit ? "보호된 프로세스이거나 대상을 확인할 수 없습니다." : "TCP 속도 제한 설정");
    public string Limit
    {
        get
        {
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
    private string _sort = "down";
    private bool _descending = true;

    [ObservableProperty] private string _limitStatus = "";
    [ObservableProperty] private string _search = "";
    [ObservableProperty] private string _unit = "Mbps";
    [ObservableProperty] private string _filter = "all";
    [ObservableProperty] private string _allText = "전체";
    [ObservableProperty] private string _liveText = "통신 중";
    [ObservableProperty] private string _limitedText = "제한 중";
    [ObservableProperty] private string _summary = "측정 준비 중";
    [ObservableProperty] private string _downHeader = "다운로드 (Mbps) ↓";
    [ObservableProperty] private string _upHeader = "업로드 (Mbps)";
    [ObservableProperty] private string _download = "—";
    [ObservableProperty] private string _upload = "—";
    [ObservableProperty] private string _peakDown = "—";
    [ObservableProperty] private string _peakUp = "—";
    [ObservableProperty] private RatePoint[] _historyPoints = [];
    [ObservableProperty] private string _status = "측정 준비 중";
    [ObservableProperty] private string _message = "약 3초 후 첫 측정값이 표시됩니다.";
    [ObservableProperty] private ProcessRow[] _rows = [];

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
        _descending = column != _sort || !_descending;
        _sort = column;
        Refresh();
    }

    private void Refresh()
    {
        var rows = _recent.Values.Select(item => new ProcessRow(item.Rate, item.Details,
            _rules.Find(r => r.Target.Pid == item.Rate.Pid), Unit, admin)).ToArray();
        static bool Live(ProcessRow row) => row.Process.DownloadMbps > 0 || row.Process.UploadMbps > 0;
        AllText = $"전체  {rows.Length}";
        LiveText = $"통신 중  {rows.Count(Live)}";
        LimitedText = $"제한 중  {_rules.Count}";
        Summary = $"TCP 제한 {_rules.Count} / 4   ·   전체 어댑터   ·   {_time:HH:mm:ss} 기준";
        string arrow = _descending ? " ↓" : " ↑";
        DownHeader = $"다운로드 ({Unit})" + (_sort == "down" ? arrow : "");
        UpHeader = $"업로드 ({Unit})" + (_sort == "up" ? arrow : "");
        string query = Search.Trim();
        bool Match(string value) => value.Contains(query, StringComparison.OrdinalIgnoreCase);
        Rows = rows.Where(r => (Filter == "all" || (Filter == "live" ? Live(r) : r.Active)) &&
                (Match(r.File) || Match(r.Details.Title) || Match(r.Pid.ToString())))
            .OrderBy(r => (_descending ? -1 : 1) * (_sort == "down" ? r.Process.DownloadMbps : r.Process.UploadMbps))
            .ThenBy(r => r.Pid).ToArray();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ConfigureAsync(ProcessRow row)
    {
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
        _rules.Add(rule);
        _recent.TryAdd(target.Pid, (target with { DownloadMbps = 0, UploadMbps = 0 }, row.Details));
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

    public void Update(TrafficSnapshot snapshot, ProcessDetails[] details)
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
        // 최근 15초 내 통신한 PID와 적용 중인 규칙은 유휴 상태에서도 유지한다.
        foreach (var (pid, item) in _recent.ToArray())
        {
            if (_time - item.Rate.Observed > TimeSpan.FromSeconds(15) && !_rules.Any(r => r.Target.Pid == pid))
            {
                _recent.Remove(pid);
                continue;
            }
            _recent[pid] = (item.Rate with { DownloadMbps = 0, UploadMbps = 0 }, item.Details);
        }
        for (int i = 0; i < snapshot.Processes.Count; i++)
        {
            var rate = snapshot.Processes[i];
            _recent[rate.Pid] = (rate, details[i]);
        }
        Status = snapshot.Warning == null ? "모니터링 중" : "측정 확인 필요";
        HasWarning = snapshot.Warning != null;
        Message = snapshot.Warning ?? "";
        Refresh();
    }
}
