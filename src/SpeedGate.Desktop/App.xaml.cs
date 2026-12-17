using System.Windows;
using SpeedGate.App.ViewModels;
using SpeedGate.App.Views;
using SpeedGate.Service;

namespace SpeedGate.Desktop;

public partial class App : Application
{
    private TrafficWorker? _worker;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var window = new MainWindow();
        bool ConfirmLimit() => MessageBox.Show(window,
            "관리자 권한이 필요합니다. 확인하면 WinDivert 2.2.2 드라이버를 설치·로드할 수 있습니다.\n\n" +
            "GamingServicesNet의 TCP 80/443 수신 연결을 합산해 50 Mbps로 제한합니다. " +
            "같은 서비스의 다른 다운로드도 영향을 받으며 UDP는 제외됩니다.\n\n" +
            "해제하거나 앱을 종료하면 제한이 끝납니다. 드라이버는 재부팅까지 남을 수 있습니다. 계속할까요?",
            "Xbox 다운로드 제한 실험", MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) == MessageBoxResult.Yes;
        var model = new MainViewModel(ConfirmLimit, (progress, cancel) => _worker!.LimitXboxAsync(progress, cancel));
        window.DataContext = model;
        _worker = new TrafficWorker(snapshot => Dispatcher.InvokeAsync(() => model.Update(snapshot)));
        _worker.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
        _ = WatchWorkerAsync(_worker, model);
        window.Show();
    }

    private static async Task WatchWorkerAsync(TrafficWorker worker, MainViewModel model)
    {
        try
        {
            await worker.ExecuteTask!;
        }
        catch (OperationCanceledException) when (Current?.Dispatcher.HasShutdownStarted != false)
        {
        }
        catch (Exception)
        {
            model.Update(new(DateTime.Now, [], [], "측정이 중단됐습니다. 앱을 다시 실행하세요."));
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        _worker?.StopAsync(timeout.Token).GetAwaiter().GetResult();
        _worker?.Dispose();
        base.OnExit(e);
    }
}
