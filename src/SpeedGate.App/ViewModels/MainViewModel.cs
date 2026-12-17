using CommunityToolkit.Mvvm.ComponentModel;

namespace SpeedGate.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    public string ProductName => "SpeedGate";
    public string VersionLabel => $"버전 v{typeof(MainViewModel).Assembly.GetName().Version!.ToString(3)}";
    public string Phase => "Phase 1 · 프로젝트 초기 구성";
}
