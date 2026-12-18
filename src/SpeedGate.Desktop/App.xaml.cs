using System.Security.Principal;
using System.Windows;
using SpeedGate.App.ViewModels;
using SpeedGate.App.Views;
using SpeedGate.Service;

namespace SpeedGate.Desktop;

public partial class App : Application
{
    private readonly CancellationTokenSource _closing = new();
    private TrafficWorker? _worker;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (Updates.StartPrepared())
        {
            Shutdown();
            return;
        }
        var window = new MainWindow();
        bool ConfirmLimit(string label) => MessageBox.Show(window,
            "관리자 권한이 필요합니다. 확인하면 WinDivert 2.2.2 드라이버를 설치·로드할 수 있습니다.\n\n" +
            $"{label} Mbps\n선택한 PID의 TCP와 전용 포트의 UDP/443을 방향별로 합산합니다. " +
            "같은 PID의 다른 전송에도 영향을 줍니다. Xbox 서비스는 TCP만 지원합니다.\n\n" +
            "해제하거나 앱을 종료하면 제한이 끝납니다. 드라이버는 재부팅까지 남을 수 있습니다. 계속할까요?",
            "프로세스별 속도 제한", MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) == MessageBoxResult.Yes;
        using var identity = WindowsIdentity.GetCurrent();
        bool admin = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        EditorResult? Edit(ProcessRow row)
        {
            var dialog = new LimitWindow(row) { Owner = window };
            return dialog.ShowDialog() == true ? dialog.Result : null;
        }
        var model = new MainViewModel(admin, Edit, ConfirmLimit, (target, rates, progress, cancel) =>
            _worker!.LimitAsync(target, rates, progress, cancel));
        window.DataContext = model;
        var lifetime = new ProcessLifetime();
        _worker = new TrafficWorker(snapshot =>
        {
            var details = snapshot.Processes.Select(ProcessDetails.Read).ToArray();
            var ended = lifetime.Update(snapshot, details);
            Dispatcher.InvokeAsync(() => model.Update(snapshot, details, ended));
        });
        _worker.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
        _ = WatchWorkerAsync(_worker, model);
        window.Show();
        _ = CheckUpdatesAsync(model, _closing.Token);
    }

    private static async Task CheckUpdatesAsync(MainViewModel model, CancellationToken stop)
    {
        try
        {
            model.UpdateStatus = await Task.Run(() => Updates.PrepareAsync(stop), stop);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        catch (Exception)
        {
            model.UpdateStatus = "업데이트 확인 실패 · 현재 버전 유지";
        }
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
            model.Update(new(DateTime.Now, [], [], "측정이 중단됐습니다. 앱을 다시 실행하세요."), []);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _closing.Cancel();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        _worker?.StopAsync(timeout.Token).GetAwaiter().GetResult();
        _worker?.Dispose();
        base.OnExit(e);
    }
}
