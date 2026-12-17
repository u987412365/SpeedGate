using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SpeedGate.App.ViewModels;
using SpeedGate.App.Views;
using SpeedGate.Contracts;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources = new ResourceDictionary
        {
            Source = new Uri("/SpeedGate.App;component/Resources/Dark.xaml", UriKind.Relative)
        };
        var window = new MainWindow { Width = 900, Height = 550 };
        var model = new MainViewModel(true, _ => null, _ => false,
            (_, _, _, _) => throw new InvalidOperationException("Unexpected driver invocation"));
        window.DataContext = model;
        window.Show();
        var time = DateTime.Now;
        ProcessRate[] rates = [new(100, "alpha", 10, 1, time, true), new(200, "beta", 1, 10, time, false)];
        model.Update(new(time, [new("test", "Test", 11, 11)], rates, null),
            [new("First", null), new("Second", null)]);
        window.UpdateLayout();
        var table = (DataGrid)window.FindName("Table");
        if (table.Items.Count != 2 || model.Rows[1].CanEdit || !model.Rows[0].CanEdit)
        {
            throw new Exception("Eligibility or table binding failed");
        }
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
        if (model.Rows.Length != 0) throw new Exception("Rule filter failed");
        window.Close();
        app.Shutdown();
        Console.WriteLine("Verified WPF table, eligibility, search, sort, units, filters and limit editor.");
    }
}
