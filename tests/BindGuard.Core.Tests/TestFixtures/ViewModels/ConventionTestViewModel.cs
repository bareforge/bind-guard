using CommunityToolkit.Mvvm.ComponentModel;

namespace BindGuard.Tests.TestFixtures.ViewModels;

public partial class ConventionTestViewModel : ObservableObject
{
    [ObservableProperty] private string _title = "";
}
