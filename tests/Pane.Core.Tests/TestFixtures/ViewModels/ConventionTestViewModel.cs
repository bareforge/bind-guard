using CommunityToolkit.Mvvm.ComponentModel;

namespace Pane.Tests.TestFixtures.ViewModels;

public partial class ConventionTestViewModel : ObservableObject
{
    [ObservableProperty] private string _title = "";
}
