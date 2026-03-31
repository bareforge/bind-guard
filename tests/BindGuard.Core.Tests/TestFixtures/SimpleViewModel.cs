using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BindGuard.Tests.TestFixtures;

public partial class SimpleViewModel : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private bool _isActive;
    [ObservableProperty] private int _count;

    [RelayCommand]
    private void Save() { }

    [RelayCommand]
    private async Task LoadAsync() { await Task.CompletedTask; }
}
