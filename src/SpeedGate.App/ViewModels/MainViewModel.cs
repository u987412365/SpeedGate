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
    private string _message = "첫 번째 측정값을 기다리고 있습니다.";

    [ObservableProperty]
    private IReadOnlyList<ProcessRate> _rows = [];

    public void Update(TrafficSnapshot snapshot)
    {
        Download = FormatRate(snapshot.AdapterDownloadMbps);
        Upload = FormatRate(snapshot.AdapterUploadMbps);
        Rows = snapshot.Processes;
        Status = $"{snapshot.SampleTime:HH:mm:ss} 갱신  ·  활성 PID {Rows.Count}개";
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
