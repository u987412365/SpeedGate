using System.Windows;
using SpeedGate.App.ViewModels;

namespace SpeedGate.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is MainViewModel previous) previous.LimitApplied -= ShowLimit;
            if (e.NewValue is MainViewModel current) current.LimitApplied += ShowLimit;
        };
        StateChanged += (_, _) => Root.Margin = WindowState == WindowState.Maximized
            ? SystemParameters.WindowResizeBorderThickness : new Thickness(0);
    }

    private void ShowLimit()
    {
        if (Table.Items.Count > 0) Table.ScrollIntoView(Table.Items[0]);
    }

    private void Minimize(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void Maximize(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(this);
        }
        else
        {
            SystemCommands.MaximizeWindow(this);
        }
    }

    private void ExitWindow(object sender, RoutedEventArgs e) => Close();
}
