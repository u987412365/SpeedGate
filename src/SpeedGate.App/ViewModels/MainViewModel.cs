using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SpeedGate.Contracts;

namespace SpeedGate.App.ViewModels;

public sealed record AdapterOption(string? Id, string Label);

public sealed partial class MainViewModel(
    Func<bool> confirm,
    Func<IProgress<string>, CancellationToken, Task<string>> limit) : ObservableObject
{
    public string VersionLabel => $"v{typeof(MainViewModel).Assembly.GetName().Version!.ToString(3)}  ·  Phase 3";

    private CancellationTokenSource? _cancelLimit;

    [ObservableProperty]
    private string _limitStatus = "꺼짐 · GamingServicesNet의 TCP 80/443 다운로드만 적용";

    [ObservableProperty]
    private string _limitButton = "50 Mbps 제한 시작";

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleLimitAsync()
    {
        if (_cancelLimit != null)
        {
            LimitStatus = "제한 해제 중…";
            _cancelLimit.Cancel();
            return;
        }
        if (!confirm())
        {
            return;
        }

        using var cancel = new CancellationTokenSource();
        _cancelLimit = cancel;
        LimitButton = "제한 해제";
        LimitStatus = "서비스 및 연결 확인 중…";
        var progress = new Progress<string>(text =>
        {
            if (_cancelLimit == cancel && !cancel.IsCancellationRequested)
            {
                LimitStatus = text;
            }
        });
        try
        {
            LimitStatus = await limit(progress, cancel.Token);
        }
        catch (Exception)
        {
            LimitStatus = "제한 실행 실패 · 앱을 종료하고 연결 상태를 확인하세요.";
        }
        finally
        {
            _cancelLimit = null;
            LimitButton = "50 Mbps 제한 시작";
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
