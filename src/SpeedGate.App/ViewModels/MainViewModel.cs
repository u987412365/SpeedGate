using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SpeedGate.Contracts;
using SpeedGate.Core;

namespace SpeedGate.App.ViewModels;

public sealed record AdapterOption(string? Id, string Label);

public sealed partial class ActiveRule(ProcessRate[] targets, RateLimits limits) : ObservableObject
{
    private volatile RateLimits _limits = limits;
    public RateLimits Limits => _limits;
    public ProcessRate[] Targets { get; private set; } = targets;
    internal void RemoveTarget(int pid) => Targets = Targets.Where(t => t.Pid != pid).ToArray();
    internal CancellationTokenSource Stop { get; } = new();
    public string Label => $"{Targets[0].Name} (PID {string.Join(", ", Targets.Select(t => t.Pid))}) 합산  ·  ↓{Display(Limits.Download)} ↑{Display(Limits.Upload)}";
    private static string Display(decimal value) => value == 0 ? "무제한" : value.ToString(CultureInfo.InvariantCulture);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    private string _status = "연결 확인 중…";

    public string Summary => Status.StartsWith("TCP ", StringComparison.Ordinal) ? Status switch
    {
        var text when text.Contains(" · 경유 ↓", StringComparison.Ordinal) => "경유 중 ⓘ",
        var text when text.EndsWith(" · 측정 중", StringComparison.Ordinal) => "측정 중 ⓘ",
        _ => Status
    } : Status;

    internal void Change(RateLimits value)
    {
        _limits = value;
        Status = "변경 중…";
        OnPropertyChanged(nameof(Label));
    }
}

public sealed record ProcessRow(ProcessRate Process, ProcessDetails Details, ActiveRule? Rule, string Unit, bool Admin)
{
    public bool IsFavorite { get; init; }
    public string? FavoriteStatus { get; init; }
    public int Pid => Process.Pid;
    public ProcessRate[]? Members { get; init; }
    public int GroupSize => Members?.Length ?? 0;
    public string TargetLabel => string.Join(", ", (Rule?.Targets ?? Members ?? [Process]).Select(t => t.Pid));
    public bool Expanded { get; init; }
    public string PidLabel => FavoriteStatus != null ? "—" : GroupSize > 1 ? $"{GroupSize}개" : Pid.ToString();
    public string File => Process.Name == "식별 불가" ? "—" : Process.Name + ".exe";
    public string Down => DisplayRate.Format(Process.DownloadMbps, Unit, true);
    public string Up => DisplayRate.Format(Process.UploadMbps, Unit, true);
    public bool Active => Rule != null;
    public bool CanEdit => Active || (Admin && Process.CanLimit && (Members?.All(t => t.CanLimit) ?? true));
    public bool IsGroup => GroupSize > 1;
    public string ToggleLabel => Expanded ? "접기" : "펼치기";
    public string Action => !CanEdit ? "제한 불가" : Active
        ? (Rule!.Targets.Length > 1 ? "그룹 편집" : "편집")
        : (IsGroup ? "그룹 제한" : "제한 설정");
    public string Hint => GroupSize > 1 ? "현재 그룹의 PID가 한도를 공유합니다. 보호된 대상이 포함되면 개별 설정을 사용하세요." : Rule?.Status ?? (!Admin ? "관리자 권한이 필요합니다." :
        !Process.CanLimit ? "보호된 프로세스이거나 대상을 확인할 수 없습니다." : "전송 속도 제한 설정");
    public string Limit
    {
        get
        {
            if (FavoriteStatus != null) return FavoriteStatus;
            if (IsGroup && !Active) return "합계";
            if (Rule == null)
            {
                return CanEdit ? "무제한" : "제한 불가";
            }
            string Part(decimal rate, string arrow) => rate == 0 ? "" :
                arrow + " " + DisplayRate.Convert(rate, Unit).ToString("0.###", CultureInfo.InvariantCulture) + " ";
            return (Rule.Targets.Length > 1 ? "합산 " : "") + Part(Rule.Limits.Download, "↓") + Part(Rule.Limits.Upload, "↑") + Unit;
        }
    }
}

public sealed record EditorResult(RateLimits? Limits);

public sealed partial class MainViewModel(
    bool admin, Func<ProcessRow, EditorResult?> edit, Func<string, bool> confirm,
    Func<ProcessRate[], Func<RateLimits>, IProgress<string>, CancellationToken, Task<string>> limit) : ObservableObject
{
    public string VersionLabel => $"v{typeof(MainViewModel).Assembly.GetName().Version!.ToString(3)}";
    public string Privilege => admin ? "관리자 권한" : "일반 권한";
    public event Action? LimitApplied;
    private readonly List<ActiveRule> _rules = [];
    private readonly Dictionary<int, (ProcessRate Rate, ProcessDetails Details)> _recent = [];
    private readonly TrafficHistory _history = new();
    private DateTime _time;
    private readonly HashSet<int> _busy = [];
    private readonly HashSet<string> _expanded = new(StringComparer.OrdinalIgnoreCase);
    // Worker는 교체된 집합의 개수만 읽는다.
    private volatile Dictionary<string, string> _favorites = FavoritePreferences.Load();
    public bool HasFavorites => _favorites.Count != 0;
    private IReadOnlySet<string>? _runningNames;
    private readonly Dictionary<string, ProcessDetails> _favoriteDetails = new(StringComparer.OrdinalIgnoreCase);
    private string _sort = "";
    private bool _descending = true;

    [ObservableProperty] private string _limitStatus = "";
    [ObservableProperty] private string _search = "";
    [ObservableProperty] private string _unit = "Mbps";
    [ObservableProperty] private string _filter = "favorites";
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
    private void ToggleFavorite(ProcessRow row)
    {
        string name = row.Process.Name;
        if (string.IsNullOrWhiteSpace(name) || name == "식별 불가") return;
        var updated = new Dictionary<string, string>(_favorites, StringComparer.OrdinalIgnoreCase);
        bool added = updated.TryAdd(name, row.Details.Title);
        if (!added)
        {
            updated.Remove(name);
            _favoriteDetails.Remove(name);
        }
        _favorites = updated;
        LimitStatus = FavoritePreferences.Save(_favorites)
            ? $"{name}.exe 즐겨찾기 {(added ? "등록" : "해제")}"
            : "즐겨찾기 저장 실패 · 이번 실행에만 적용됩니다.";
        Refresh();
    }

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

    internal void Refresh()
    {
        var rows = _recent.Values.Select(item => new ProcessRow(item.Rate, item.Details,
            _rules.Find(r => r.Targets.Any(t => t.Pid == item.Rate.Pid && t.Name == item.Rate.Name &&
                (item.Details.Started == null || item.Details.Started <= t.Observed))), Unit, admin)
            { IsFavorite = _favorites.ContainsKey(item.Rate.Name) }).ToArray();
        static bool Live(ProcessRow row) => row.Process.DownloadMbps > 0 || row.Process.UploadMbps > 0;
        AllText = $"전체  {rows.Length}";
        LiveText = $"통신 중  {rows.Count(Live)}";
        LimitedText = $"제한 중  {_rules.Count}";
        if (_time != default) Summary = $"속도 제한 {_rules.Count} / 4   ·   전체 어댑터   ·   {_time:HH:mm:ss} 기준";
        string arrow = _descending ? " ↓" : " ↑";
        DownHeader = $"다운로드 ({Unit})" + (_sort == "down" ? arrow : "");
        UpHeader = $"업로드 ({Unit})" + (_sort == "up" ? arrow : "");
        string query = Search.Trim();
        bool Match(string value) => value.Contains(query, StringComparison.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (row.IsFavorite) _favoriteDetails[row.Process.Name] = row.Details;
        }
        var names = rows.Select(r => r.Process.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _expanded.RemoveWhere(name => !names.Contains(name));
        bool Include(ProcessRow r) => Filter switch
        {
            "favorites" => r.IsFavorite,
            "main" => query.Length > 0 || r.Active || _busy.Contains(r.Pid),
            "live" => Live(r),
            "limited" => r.Active,
            _ => true
        };
        IEnumerable<ProcessRow> candidates = rows.Where(Include);
        if (Filter == "favorites")
        {
            // 표시 전용 행은 관측 PID, 통계, 제한 대상에 넣지 않는다.
            candidates = candidates.Concat(_favorites.Keys.Where(name => !names.Contains(name)).Select(name =>
                new ProcessRow(new(0, name, 0, 0, default, false),
                    new(_favorites[name], _favoriteDetails.GetValueOrDefault(name)?.Icon), null, Unit, false)
                {
                    IsFavorite = true,
                    FavoriteStatus = _runningNames?.Contains(name) switch
                    {
                        true => "실행 중 · 통신 대기",
                        false => "미실행",
                        null => "실행 여부 확인 중"
                    }
                }));
        }
        var filtered = candidates.Where(r => Match(r.File) || Match(r.Details.Title) ||
                (r.FavoriteStatus == null && Match(r.Pid.ToString())))
            .OrderBy(r => r.Pid).ToArray();
        var groups = filtered.GroupBy(r => (Name: r.Process.Name.ToUpperInvariant(), r.Rule))
            .Select(group =>
            {
                var first = group.First();
                if (group.Count() == 1) return new[] { first };
                var total = first.Process with
                {
                    DownloadMbps = group.Sum(r => r.Process.DownloadMbps),
                    UploadMbps = group.Sum(r => r.Process.UploadMbps)
                };
                var header = first with { Process = total, Members = group.Select(r => r.Process).ToArray(), Expanded = _expanded.Contains(group.Key.Name) };
                return header.Expanded ? group.Prepend(header).ToArray() : [header];
            });
        decimal Key(ProcessRow r) => _sort switch
        {
            "down" => r.Process.DownloadMbps * (_descending ? -1 : 1),
            "up" => r.Process.UploadMbps * (_descending ? -1 : 1),
            _ => 0
        };
        // 목록을 매초 다시 바인딩하면 스크롤과 포커스가 초기화된다.
        int index = 0;
        foreach (var next in groups.OrderByDescending(g => g[0].Rule is { } rule ? _rules.IndexOf(rule) : -1)
            .ThenBy(g => Key(g[0]))
            .ThenBy(g => g[0].Details.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g[0].Pid).SelectMany(g => g))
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

    [RelayCommand]
    private void ToggleGroup(ProcessRow row)
    {
        if (!_expanded.Add(row.Process.Name)) _expanded.Remove(row.Process.Name);
        Refresh();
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
        ProcessRate[] targets = row.Members ?? [target];
        if (result.Limits == null || _rules.Count >= 4 || _rules.Any(r => r.Targets.Any(t => targets.Any(x => x.Pid == t.Pid))))
        {
            LimitStatus = "중복 없이 최대 4개 규칙을 적용할 수 있습니다.";
            return;
        }
        var rule = new ActiveRule(targets, result.Limits);
        using var cancel = rule.Stop;
        if (!confirm(rule.Label))
        {
            return;
        }
        if (targets.Any(t => !_recent.TryGetValue(t.Pid, out var latest) || latest.Rate.Name != t.Name ||
            latest.Details.Started > t.Observed))
        {
            LimitStatus = "제한 취소 · 대상이 종료되거나 변경됐습니다.";
            return;
        }
        _rules.Add(rule);
        foreach (var t in targets) _busy.Add(t.Pid);
        LimitStatus = "";
        Refresh();
        if (Rows.FirstOrDefault()?.Rule == rule) LimitApplied?.Invoke();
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
                await limit(targets, () => rule.Limits, progress, cancel.Token);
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

    public void Update(TrafficSnapshot snapshot, ProcessDetails[] details, IReadOnlySet<int>? ended = null,
        IReadOnlySet<string>? runningNames = null)
    {
        _runningNames = runningNames;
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
                foreach (var rule in _rules.Where(r => r.Targets.Any(t => t.Pid == pid)))
                {
                    if (rule.Targets.Length == 1) rule.Stop.Cancel();
                    else rule.RemoveTarget(pid);
                }
                _recent.Remove(pid);
                _busy.Remove(pid);
                continue;
            }
            _recent[pid] = (item.Rate with { DownloadMbps = 0, UploadMbps = 0 }, item.Details);
        }
        Dictionary<string, string>? enriched = null;
        for (int i = 0; i < snapshot.Processes.Count; i++)
        {
            var rate = snapshot.Processes[i];
            if (rate.DownloadMbps + rate.UploadMbps >= 0.01m)
            {
                _busy.Add(rate.Pid);
            }
            var detail = details[i];
            if (_favorites.TryGetValue(rate.Name, out string? title))
            {
                // 이전 버전에서 등록했거나 당시 표시 이름을 읽지 못한 항목만 보완한다.
                if (StringComparer.OrdinalIgnoreCase.Equals(title, rate.Name) &&
                    !StringComparer.OrdinalIgnoreCase.Equals(detail.Title, rate.Name))
                {
                    enriched ??= new(_favorites, StringComparer.OrdinalIgnoreCase);
                    enriched[rate.Name] = detail.Title;
                }
                else if (detail.Title == rate.Name)
                {
                    detail = detail with { Title = title };
                }
            }
            _recent[rate.Pid] = (rate, detail);
        }
        if (enriched != null)
        {
            _favorites = enriched;
            if (!FavoritePreferences.Save(enriched)) LimitStatus = "즐겨찾기 표시 이름 저장 실패";
        }
        Status = snapshot.Warning == null ? "모니터링 중" : "측정 확인 필요";
        HasWarning = snapshot.Warning != null;
        Message = snapshot.Warning ?? "";
        Refresh();
    }
}
