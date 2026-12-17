using CommunityToolkit.Mvvm.ComponentModel;
using SpeedGate.Contracts;

namespace SpeedGate.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    public string VersionLabel => $"v{typeof(MainViewModel).Assembly.GetName().Version!.ToString(3)}  ·  Phase 2";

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

    private const string Automatic = "자동 (송수신량 최대)";
    private IReadOnlyList<AdapterRate> _rates = [];

    [ObservableProperty]
    private string[] _adapterNames = [Automatic];

    [ObservableProperty]
    private string? _selectedAdapter = Automatic;

    [ObservableProperty]
    private string _currentAdapter = "";

    partial void OnSelectedAdapterChanged(string? value) => UpdateAdapter();

    private void UpdateAdapter()
    {
        var adapter = SelectedAdapter == Automatic
            ? _rates.FirstOrDefault()
            : _rates.FirstOrDefault(a => a.Name == SelectedAdapter);
        Download = FormatRate(adapter?.DownloadMbps);
        Upload = FormatRate(adapter?.UploadMbps);
        CurrentAdapter = adapter?.Name ?? "측정 대기";
    }

    public void Update(TrafficSnapshot snapshot)
    {
        _rates = snapshot.Adapters;
        string[] names = [Automatic, .. _rates.Select(a => a.Name).Order(StringComparer.Ordinal)];
        if (!AdapterNames.SequenceEqual(names))
        {
            var previous = SelectedAdapter;
            AdapterNames = names;
            SelectedAdapter = previous != null && names.Contains(previous) ? previous : Automatic;
        }
        UpdateAdapter();
        Rows = snapshot.Processes;
        Status = $"{snapshot.SampleTime:HH:mm:ss} 기준  ·  활성 PID {Rows.Count}개";
        Message = snapshot.Warning ?? (Rows.Count == 0
            ? "수신된 이벤트가 없습니다. 다운로드를 시작해 보세요."
            : "TCP · UDP 송수신 합계 순    /    공유 프로세스의 실제 사용 앱은 구분할 수 없습니다.");
    }

    private static string FormatRate(decimal? rate) => rate switch
    {
        null => "—",
        > 0 and < 0.01m => "< 0.01",
        _ => rate.Value.ToString("N2")
    };
}
