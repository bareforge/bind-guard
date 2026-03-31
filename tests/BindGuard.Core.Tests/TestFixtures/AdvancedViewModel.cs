using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BindGuard.Tests.TestFixtures;

public partial class AdvancedViewModel : ObservableObject
{
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private NavigationInfo _navigation = new();
    [ObservableProperty] private ObservableCollection<ItemViewModel> _items = new();

    [RelayCommand]
    private void Delete() { }
}

public partial class NavigationInfo : ObservableObject
{
    [ObservableProperty] private string _currentPage = "";
    [ObservableProperty] private bool _canGoBack;
}

public partial class ItemViewModel : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private bool _isSelected;
}

/// <summary>祖先要素のViewModel（テスト用）</summary>
public partial class ParentViewModel : ObservableObject
{
    [ObservableProperty] private string _parentTitle = "";
    [ObservableProperty] private bool _isEditing;

    [RelayCommand]
    private void Save() { }
}
