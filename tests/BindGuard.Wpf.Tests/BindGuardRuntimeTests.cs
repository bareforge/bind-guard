using BindGuard.Wpf;
using BindGuard.Wpf.Tests.TestFixtures;
using Xunit;

namespace BindGuard.Wpf.Tests;

public class BindGuardRuntimeTests
{
    [StaFact]
    public void Evaluate_ValidBindings_NoErrors()
    {
        var vm = new SimpleWpfViewModel { Name = "test", IsActive = true };
        var result = BindGuardRuntime.Evaluate<WpfSimpleView>(vm, scope =>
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
        var result = BindGuardRuntime.Evaluate<WpfBrokenView>(vm);
        Assert.False(result.Success);
        Assert.NotEmpty(result.BindingErrors);
    }

    [Fact]
    public void EvaluateOnSta_WorksFromMtaThread()
    {
        var vm = new SimpleWpfViewModel { Name = "test" };
        var result = BindGuardRuntime.EvaluateOnSta<WpfSimpleView>(vm);
        Assert.True(result.Success);
    }
}
