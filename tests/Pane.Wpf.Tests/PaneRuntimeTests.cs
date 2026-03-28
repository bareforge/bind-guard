using Pane.Wpf;
using Pane.Wpf.Tests.TestFixtures;
using Xunit;

namespace Pane.Wpf.Tests;

public class PaneRuntimeTests
{
    [StaFact]
    public void Evaluate_ValidBindings_NoErrors()
    {
        var vm = new SimpleWpfViewModel { Name = "test", IsActive = true };
        var result = PaneRuntime.Evaluate<WpfSimpleView>(vm, scope =>
        {
            scope.AssertNoBindingErrors();
        });
        Assert.True(result.Success);
        Assert.Empty(result.BindingErrors);
    }

    [StaFact]
    public void Evaluate_BrokenBindings_CollectsErrors()
    {
        var vm = new SimpleWpfViewModel { Name = "test" };
        var result = PaneRuntime.Evaluate<WpfBrokenView>(vm);
        Assert.False(result.Success);
        Assert.NotEmpty(result.BindingErrors);
    }

    [Fact]
    public void EvaluateOnSta_WorksFromMtaThread()
    {
        var vm = new SimpleWpfViewModel { Name = "test" };
        var result = PaneRuntime.EvaluateOnSta<WpfSimpleView>(vm);
        Assert.True(result.Success);
    }
}
