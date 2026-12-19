using System.Windows;

namespace SpeedGate.App.Views;

public partial class UpdateWindow : Window
{
    private bool _installing;
    private readonly Func<IProgress<int>, CancellationToken, Task> _install;
    private readonly CancellationTokenSource _closing = new();

    public UpdateWindow(Version version, string notes, Func<IProgress<int>, CancellationToken, Task> install)
    {
        InitializeComponent();
        _install = install;
        Heading.Text = $"SpeedGate v{version} 업데이트";
        Notes.Text = notes;
        Closing += (_, args) => { if (_installing) args.Cancel = true; };
        Closed += (_, _) => _closing.Cancel();
    }

    private async void InstallClick(object sender, RoutedEventArgs e)
    {
        if (_installing) return;
        _installing = true;
        Install.IsEnabled = false;
        DownloadProgress.Visibility = Visibility.Visible;
        DownloadProgress.Value = 0;
        Status.Text = "다운로드 중 · 0%";
        var progress = new Progress<int>(percent =>
        {
            if (!_installing) return;
            DownloadProgress.Value = percent;
            Status.Text = percent < 100 ? $"다운로드 중 · {percent}%" : "다운로드 완료 · 100% · 파일 검증 중…";
        });
        try
        {
            await _install(progress, _closing.Token);
        }
        catch (Exception)
        {
            DownloadProgress.Visibility = Visibility.Collapsed;
            Status.Text = "업데이트에 실패했습니다. 연결을 확인하고 다시 시도하세요.";
            Install.IsEnabled = true;
            return;
        }
        finally
        {
            _installing = false;
        }
        if (!_closing.IsCancellationRequested) DialogResult = true;
    }
}
