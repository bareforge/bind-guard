using System.ComponentModel;

namespace BindGuard.Wpf.Tests.TestFixtures;

public class SimpleWpfViewModel : INotifyPropertyChanged
{
    private string _name = "";
    private bool _isActive;

    public string Name
    {
        get => _name;
        set { _name = value; OnPropertyChanged(nameof(Name)); }
    }

    public bool IsActive
    {
        get => _isActive;
        set { _isActive = value; OnPropertyChanged(nameof(IsActive)); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
