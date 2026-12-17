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

public sealed partial class MainViewModel(
    Func<string, bool> confirm,
    Func<ProcessRate, Func<RateLimits>, IProgress<string>, CancellationToken, Task<string>> limit) : ObservableObject
{
    public string VersionLabel => $"v{typeof(MainViewModel).Assembly.GetName().Version!.ToString(3)}  ·  Phase 4";
    public ObservableCollection<ActiveRule> Rules { get; } = [];
    private ProcessRate? _target;

    [ObservableProperty]
    private string _targetLabel = "아래 표에서 선택";

    [ObservableProperty]
    private string _downLimit = "50";

    [ObservableProperty]
    private string _upLimit = "0";

    [ObservableProperty]
    private string _limitStatus = "TCP만 적용 · 1~1000 Mbps · 0은 해당 방향 무제한 · 최대 4개 PID";

    [RelayCommand]
    private void SelectTarget(ProcessRate row)
    {
        var rule = Rules.FirstOrDefault(r => r.Target.Pid == row.Pid);
        _target = rule?.Target ?? row;
        TargetLabel = $"{_target.Name} ({_target.Pid})";
        DownLimit = (rule?.Limits.Download ?? 50).ToString(CultureInfo.InvariantCulture);
        UpLimit = (rule?.Limits.Upload ?? 0).ToString(CultureInfo.InvariantCulture);
        LimitStatus = "TCP 합산 · 1~1000 Mbps · 0은 해당 방향 무제한 · 적용 시 기존 값 변경";
    }

    [RelayCommand]
    private void Edit(ActiveRule rule) => SelectTarget(rule.Target);

    [RelayCommand]
    private void Remove(ActiveRule rule)
    {
        rule.Status = "해제 중…";
        rule.Stop.Cancel();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ApplyAsync()
    {
        var target = _target;
        if (target == null || target.Name == "식별 불가")
        {
            LimitStatus = "표에서 이름을 확인할 수 있는 프로세스를 선택하세요.";
            return;
        }
        var rates = RateLimits.Parse(DownLimit, UpLimit);
        if (rates == null)
        {
            LimitStatus = "각 방향에 1~1000 Mbps 또는 0(무제한)을 입력하세요. 두 방향 모두 0이면 해제를 사용하세요.";
            return;
        }
        var current = Rules.FirstOrDefault(r => r.Target.Pid == target.Pid);
        if (current != null)
        {
            if (!current.Stop.IsCancellationRequested && current.Limits != rates)
            {
                current.Change(rates);
                LimitStatus = "변경을 요청했습니다. 아래 규칙의 상태를 확인하세요.";
            }
            return;
        }
        if (Rules.Count >= 4)
        {
            LimitStatus = "동시에 최대 4개 PID까지 적용할 수 있습니다.";
            return;
        }
        var rule = new ActiveRule(target, rates);
        using var cancel = rule.Stop;
        if (!confirm(rule.Label))
        {
            return;
        }
        Rules.Add(rule);
        LimitStatus = "TCP 경유 평균 · — 표시는 무제한 · 변경하려면 해당 규칙의 편집을 누르세요.";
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
            Rules.Remove(rule);
        }
    }

    [ObservableProperty]
    private string _download = "—";

    [ObservableProperty]
    private string _upload = "—";

    [ObservableProperty]
    private string _status = "측정 준비 중";

    [ObservableProperty]
    private string _message = "측정 구간을 맞추고 있습니다. 약 3초 후 첫 결과가 표시됩니다.";

    [ObservableProperty]
    private IReadOnlyList<ProcessRate> _rows = [];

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
        Download = FormatRate(adapter?.DownloadMbps);
        Upload = FormatRate(adapter?.UploadMbps);
        CurrentAdapter = adapter is null ? "연결된 어댑터 없음"
            : _preferredId != null && chosen is null ? $"임시 자동 선택 · {adapter.Name}"
            : adapter.Name;
        if (_saveFailed)
        {
            CurrentAdapter += " · 설정 저장 실패";
        }
    }

    public void Update(TrafficSnapshot snapshot)
    {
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
        Rows = snapshot.Processes;
        Status = $"{snapshot.SampleTime:HH:mm:ss} 기준  ·  활성 PID {Rows.Count}개";
        HasWarning = snapshot.Warning != null;
        Message = snapshot.Warning ?? (Rows.Count == 0
            ? "측정 중 · 이 구간에 송수신한 프로세스가 없습니다."
            : "측정 중 · TCP 및 UDP 송수신량이 큰 순서로 표시합니다.");
    }

    private static string FormatRate(decimal? rate) => rate switch
    {
        null => "—",
        > 0 and < 0.01m => "< 0.01",
        _ => rate.Value.ToString("N2")
    };
}
