using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SpeedGate.App.ViewModels;
using SpeedGate.App.Views;
using SpeedGate.Contracts;

internal static class DashboardCapture
{
    public static void Save()
    {
        // 공개 문서용 예시 데이터만 사용한다. 실제 PID, 어댑터, 드라이버에는 접근하지 않는다.
        var model = new MainViewModel(true, _ => new EditorResult(new(50, 0)), _ => true,
            (_, _, _, _) => new TaskCompletionSource<string>().Task);
        model.Filter = "main";
        var window = new MainWindow { DataContext = model, Width = 1150, Height = 700 };
        window.Show();
        var start = new DateTime(2026, 1, 1, 14, 29, 0);
        var random = new Random(10);
        for (int i = 0; i < 60; i++)
        {
            var time = start.AddSeconds(i);
            decimal down = 32 + (decimal)(10 * Math.Sin(i * .26)) + random.Next(-4, 5);
            decimal up = 3 + (decimal)(2 * Math.Cos(i * .4)) + random.Next(3);
            ProcessRate[] rows = [
                new(4216, "Download", down, 0.42m, time, true),
                new(8152, "Browser", 2.18m, 0.13m, time, true),
                new(9104, "Browser", 0.24m, 0, time, true),
                new(3516, "Drive", 0.18m, up, time, true),
                new(5824, "Music", 0.32m, 0, time, true),
                new(7048, "Video", 0.14m, 0.06m, time, true)];
            model.Update(new(time, [new("sample", "이더넷", down + 3.06m, up + 0.61m)], rows, null),
                rows.Select(r => new ProcessDetails(r.Name, null)).ToArray());
        }
        model.ConfigureCommand.Execute(model.Rows.Single(r => r.Pid == 4216));
        model.Rows.First(r => r.Active).Rule!.Status = "TCP 3 · 경유 ↓32 ↑0.42 Mbps";
        window.Dispatcher.Invoke(() => window.UpdateLayout(), DispatcherPriority.ApplicationIdle);
        var image = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        image.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file = File.Create("dashboard.png");
        encoder.Save(file);
        window.Close();
    }
}
