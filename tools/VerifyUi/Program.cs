using System.IO;
using System.Reflection.PortableExecutable;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using SpeedGate.App.ViewModels;
using SpeedGate.App.Views;
using SpeedGate.Contracts;

internal static class Program
{
    private static void VerifyIcon(string exe)
    {
        using var stream = File.OpenRead(exe);
        using var pe = new PEReader(stream);
        var directory = pe.PEHeaders.PEHeader!.ResourceTableDirectory;
        var resources = pe.GetSectionData(directory.RelativeVirtualAddress).GetContent(0, directory.Size).AsSpan();
        var ico = File.ReadAllBytes("assets/SpeedGate.ico");
        int count = BitConverter.ToUInt16(ico, 4);
        if (count == 0) throw new InvalidDataException("Empty ICO");
        for (int i = 0; i < count; i++)
        {
            int entry = 6 + i * 16;
            int size = BitConverter.ToInt32(ico, entry + 8);
            int offset = BitConverter.ToInt32(ico, entry + 12);
            if (resources.IndexOf(ico.AsSpan(offset, size)) < 0)
            {
                throw new InvalidDataException($"Missing ICO frame {i}");
            }
        }
        if (!System.Text.Encoding.UTF8.GetString(resources).Contains("requireAdministrator"))
            throw new InvalidDataException("Missing UAC manifest");
        Console.WriteLine("Verified requireAdministrator in PE resources.");
        Console.WriteLine($"Verified all {count} original ICO frames in EXE resources.");
    }

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] != "--screenshot")
        {
            VerifyIcon(args[0]);
            return;
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources = new ResourceDictionary
        {
            Source = new Uri("/SpeedGate.App;component/Resources/Dark.xaml", UriKind.Relative)
        };
        if (args is ["--screenshot"])
        {
            DashboardCapture.Save();
            return;
        }
        bool installed = false;
        UpdateWindow Prompt() => new(new Version(1, 2, 3), string.Join("\n", Enumerable.Repeat("변경 내용", 80)),
            (_, _) => { installed = true; return Task.CompletedTask; });
        var skipped = Prompt();
        skipped.ContentRendered += (_, _) => skipped.Close();
        if (skipped.ShowDialog() == true || installed) throw new Exception("Update dismiss failed");
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var prompt = new UpdateWindow(new Version(1, 2, 3), string.Join("\n", Enumerable.Repeat("변경 내용", 80)),
            (progress, _) => { installed = true; progress.Report(42); return pending.Task; })
            { Width = 420, Height = 340 };
        prompt.ContentRendered += (_, _) =>
        {
            if (((ScrollViewer)prompt.FindName("Scroller")).ScrollableHeight <= 0)
                throw new Exception("Notes not scrollable");
            var title = (TextBlock)prompt.FindName("Heading");
            var notice = (TextBlock)prompt.FindName("Notice");
            if (title.TranslatePoint(new Point(0, title.ActualHeight), notice).Y > 0)
                throw new Exception("Update heading overlaps notice");
            var install = (Button)prompt.FindName("Install");
            install.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            prompt.Close();
            if (!prompt.IsVisible || install.IsEnabled) throw new Exception("Update interrupted");
            prompt.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                var bar = (ProgressBar)prompt.FindName("DownloadProgress");
                if (!bar.IsVisible || bar.Value != 42 || !((TextBlock)prompt.FindName("Status")).Text.Contains("42%"))
                    throw new Exception("Download progress missing");
                Console.WriteLine("Verified heading separation and download progress at 42%.");
                pending.SetResult();
            }));
        };
        if (prompt.ShowDialog() != true || !installed) throw new Exception("Update confirmation failed");
        var failed = new UpdateWindow(new Version(1, 2, 3), "test", (_, _) => Task.FromException(new IOException()));
        failed.ContentRendered += (_, _) =>
        {
            var retry = (Button)failed.FindName("Install");
            retry.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!retry.IsEnabled) throw new Exception("Retry unavailable");
            failed.Close();
        };
        if (failed.ShowDialog() == true) throw new Exception("Failed update accepted");
        Console.WriteLine("Verified update close guard, success and failure recovery.");
        var window = new MainWindow { Width = 900, Height = 550 };
        var model = new MainViewModel(true, _ => null, _ => false,
            (_, _, _, _) => throw new InvalidOperationException("Unexpected driver invocation"));
        model.Filter = "main";
        window.DataContext = model;
        window.Show();
        foreach (var (name, tip) in new[] { ("MinButton", "최소화"), ("MaxButton", "최대화"), ("ExitButton", "닫기") })
        {
            var button = (Button)window.FindName(name);
            if (!Equals(button.ToolTip, tip) || button.Cursor != System.Windows.Input.Cursors.Hand)
                throw new Exception($"Caption button mismatch: {name}");
        }
        window.WindowState = WindowState.Maximized;
        window.UpdateLayout();
        if (!Equals(((Button)window.FindName("MaxButton")).ToolTip, "이전 크기로 복원"))
            throw new Exception("Restore tooltip missing");
        window.WindowState = WindowState.Normal;
        window.UpdateLayout();
        Console.WriteLine("Verified caption tooltips, restore and hand cursor.");
        var time = DateTime.Now;
        ProcessRate[] rates = [new(100, "alpha", 10, 1, time, true), new(200, "beta", 1, 10, time, false)];
        model.Update(new(time, [new("test", "Test", 11, 11)], rates, null),
            [new("First", null), new("Second", null)]);
        window.UpdateLayout();
        if (((Image)window.FindName("Brand")).Source == null) throw new Exception("Missing brand image");
        foreach (var name in new[] { "DownloadGraph", "UploadGraph" })
        {
            double heightAtMinimum = ((TrafficGraph)window.FindName(name)).ActualHeight;
            if (heightAtMinimum < 60) throw new Exception($"Graph too small: {heightAtMinimum}");
            Console.WriteLine($"Verified {name} at minimum size: {heightAtMinimum} DIP");
        }
        var table = (DataGrid)window.FindName("Table");
        if (table.Items.Count != 2 || model.Rows[1].CanEdit || !model.Rows[0].CanEdit)
        {
            throw new Exception("Eligibility or table binding failed");
        }
        double height = table.ActualHeight;
        ProcessRate[] changed = [rates[0] with { DownloadMbps = 1 }, rates[1] with { DownloadMbps = 30 },
            new(300, "alpha", 2, 0, time, true), new(400, "noise", .001m, 0, time, true)];
        model.Update(new(time.AddSeconds(1), [], changed, "warning"),
            [new("First", null), new("Second", null), new("First", null), new("Noise", null)]);
        window.UpdateLayout();
        if (table.ActualHeight != height || model.Rows.Count != 2 || model.Rows[0].GroupSize != 2 ||
            model.Rows[0].Process.DownloadMbps != 3) throw new Exception("Layout or grouping failed");
        static Button? FindToggle(DependencyObject root)
        {
            if (root is Button { Name: "GroupToggle", IsVisible: true } button) return button;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                if (FindToggle(VisualTreeHelper.GetChild(root, i)) is { } found) return found;
            }
            return null;
        }
        void Toggle()
        {
            window.UpdateLayout();
            var button = FindToggle(table);
            if (button?.Command == null || !button.IsEnabled) throw new Exception("Missing group arrow");
            button.Command.Execute(button.CommandParameter);
        }
        Toggle();
        if (model.Rows.Count != 4) throw new Exception("Group expansion failed");
        Toggle();
        if (model.Rows.Count != 2) throw new Exception("Group collapse failed");
        ProcessRate[]? applied = null;
        var selection = new MainViewModel(true, _ => new EditorResult(new(50, 0)), _ => true,
            (targets, _, _, _) => { applied = targets; return Task.FromResult("done"); });
        selection.Filter = "main";
        selection.Update(new(time, [], changed, null),
            [new("Zeta", null), new("alpha", null), new("Zeta", null), new("Noise", null)]);
        if (selection.Rows[0].Pid != 200 || !selection.Rows[1].IsGroup) throw new Exception("ABC sort failed");
        selection.ConfigureCommand.Execute(selection.Rows[1]);
        if (applied == null || !applied.Select(t => t.Pid).SequenceEqual(new[] { 100, 300 }))
            throw new Exception("Group target set failed");
        Console.WriteLine("Verified alphabetical order and one group request containing both PIDs.");
        model.Update(new(time.AddSeconds(62), [], [], null), []);
        if (model.Rows.Count != 2 || model.Rows[0].GroupSize != 2 || model.Rows.Any(r => r.Process.DownloadMbps != 0))
            throw new Exception("Idle process retention failed");
        model.Update(new(time.AddSeconds(63), [], rates, null), [new("First", null), new("Second", null)],
            new HashSet<int> { 300, 400 });
        var lifetime = new ProcessLifetime();
        lifetime.Update(new(time, [], rates, null), [new("First", null), new("Second", null)]);
        var reused = lifetime.Update(new(time.AddSeconds(1), [], [rates[0]], null),
            [new("First", null) { Started = time.AddMilliseconds(1) }]);
        if (!reused.Contains(100)) throw new Exception("PID reuse missed");
        var local = ProcessDetails.Read(new(Environment.ProcessId, "VerifyUi", 0, 0, DateTime.Now, false));
        if (local.Icon == null || !local.Icon.IsFrozen) throw new Exception("Process icon missing");
        Console.WriteLine("Verified idle retention, PID replacement and frozen process icon.");
        window.UpdateLayout();
        if (table.ActualHeight != height) throw new Exception("Footer shifted");
        Console.WriteLine("Verified stable footer, default ordering, low traffic filter and grouped PIDs.");
        model.SortCommand.Execute("up");
        if (model.Rows[0].Pid != 200) throw new Exception("Sort failed");
        model.Search = "alpha";
        model.Unit = "MB/s";
        if (model.Rows.Single().Down != "1.25") throw new Exception("Search or units failed");
        var dialog = new LimitWindow(model.Rows.Single()) { Owner = window };
        dialog.Loaded += (_, _) => dialog.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            var free = (CheckBox)dialog.FindName("UpFree");
            if (free.IsChecked != true) throw new Exception("Expected unlimited upload");
            free.IsChecked = false;
            ((TextBox)dialog.FindName("Up")).Text = "12.5";
            ((Button)dialog.FindName("Apply")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }));
        dialog.ShowDialog();
        if (dialog.Result?.Limits is not { Download: 50, Upload: 12.5m }) throw new Exception("Editor failed");
        model.ShowCommand.Execute("limited");
        if (model.Rows.Count != 0) throw new Exception("Rule filter failed");
        window.Close();
        app.Shutdown();
        Console.WriteLine("Verified WPF table, eligibility, search, sort, units, filters and limit editor.");
    }
}
