using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SpeedGate.App.ViewModels;
using SpeedGate.Core;

namespace SpeedGate.App.Views;

public partial class LimitWindow : Window
{
    public EditorResult? Result { get; private set; }

    public LimitWindow(ProcessRow row)
    {
        InitializeComponent();
        DataContext = row;
        Remove.Visibility = row.Active ? Visibility.Visible : Visibility.Collapsed;
        Apply.Content = row.Active ? "변경 사항 적용" : "제한 적용";
        InitializeField(Down, DownFree, row.Rule?.Limits.Download ?? 50, "50");
        InitializeField(Up, UpFree, row.Rule?.Limits.Upload ?? 0, "10");
    }

    private static void InitializeField(TextBox input, CheckBox free, decimal rate, string fallback)
    {
        string saved = rate == 0 ? fallback : rate.ToString(CultureInfo.InvariantCulture);
        free.Checked += (_, _) =>
        {
            if (input.IsEnabled && input.Text.Length > 0)
            {
                saved = input.Text;
            }
            input.IsEnabled = false;
            input.Text = "무제한";
        };
        free.Unchecked += (_, _) =>
        {
            input.IsEnabled = true;
            input.Text = saved;
        };
        input.Text = saved;
        free.IsChecked = rate == 0;
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        var limits = RateLimits.Parse(Down.IsEnabled ? Down.Text : "0", Up.IsEnabled ? Up.Text : "0");
        if (limits == null || (Down.IsEnabled && limits.Download == 0) || (Up.IsEnabled && limits.Upload == 0))
        {
            Help.Text = "한 방향 이상에 1~1000 Mbps를 입력하세요. 제한하지 않을 방향은 무제한을 선택하세요.";
            return;
        }
        Result = new(limits);
        DialogResult = true;
    }

    private void ReleaseLimit(object sender, RoutedEventArgs e)
    {
        Result = new(null);
        DialogResult = true;
    }
}
