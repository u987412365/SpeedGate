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
        var model = new MainViewModel();
        var window = new MainWindow { DataContext = model };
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
            model.Update(new(DateTime.Now, null, null, [], "측정이 중단됐습니다. 앱을 다시 실행하세요."));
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
