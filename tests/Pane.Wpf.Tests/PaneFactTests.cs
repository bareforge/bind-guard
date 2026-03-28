using System.Windows;
using Pane.Wpf;
using Pane.Wpf.Tests.TestFixtures;
using Pane.Xunit;
using Xunit;

namespace Pane.Wpf.Tests;

public class PaneFactTests
{
    [PaneFact]
    public void PaneFact_RunsOnStaThread()
    {
        Assert.Equal(ApartmentState.STA, Thread.CurrentThread.GetApartmentState());
    }

    [PaneFact]
    public void PaneFact_WpfApplicationExists()
    {
        Assert.NotNull(Application.Current);
    }

    [PaneFact]
    public void PaneFact_CanEvaluateBindings()
    {
        var vm = new SimpleWpfViewModel { Name = "test" };
        var result = PaneRuntime.Evaluate<WpfSimpleView>(vm, scope =>
        {
            scope.AssertNoBindingErrors();
        });
        Assert.True(result.Success);
    }
}
