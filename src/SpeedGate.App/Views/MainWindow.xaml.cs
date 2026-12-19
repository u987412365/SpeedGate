using System.Windows;
using System.Windows.Controls;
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
            if (e.NewValue is MainViewModel current)
            {
                current.LimitApplied += ShowLimit;
                current.Refresh();
            }
        };
        StateChanged += (_, _) => Root.Margin = WindowState == WindowState.Maximized
            ? SystemParameters.WindowResizeBorderThickness : new Thickness(0);
    }

    private void OpenProcessMenu(object sender, ContextMenuEventArgs e)
    {
        if (sender is not DataGridRow { Item: ProcessRow row, ContextMenu: { } menu } ||
            DataContext is not MainViewModel model) return;

        // 매초 행이 교체되어도 메뉴를 연 시점의 실행 파일에 적용한다.
        var item = (MenuItem)menu.Items[0];
        string name = row.Process.Name;
        bool favorite = model.IsFavorite(name);
        item.Icon = favorite ? "★" : "☆";
        item.Header = favorite ? "즐겨찾기 해제" : "즐겨찾기 등록";
        item.IsEnabled = name != "식별 불가" && !string.IsNullOrWhiteSpace(name);
        item.CommandParameter = name;
        item.Command = model.ToggleFavoriteCommand;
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
