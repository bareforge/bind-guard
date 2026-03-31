using System.Windows;
using BindGuard.Wpf;
using BindGuard.Wpf.Tests.TestFixtures;
using BindGuard.Xunit;
using Xunit;

namespace BindGuard.Wpf.Tests;

public class BindGuardFactTests
{
    [BindGuardFact]
    public void BindGuardFact_RunsOnStaThread()
    {
        Assert.Equal(ApartmentState.STA, Thread.CurrentThread.GetApartmentState());
    }

    [BindGuardFact]
    public void BindGuardFact_WpfApplicationExists()
    {
        Assert.NotNull(Application.Current);
    }

    [BindGuardFact]
    public void BindGuardFact_CanEvaluateBindings()
    {
        var vm = new SimpleWpfViewModel { Name = "test" };
        var result = BindGuardRuntime.Evaluate<WpfSimpleView>(vm, scope =>
        {
            scope.AssertNoBindingErrors();
        });
        Assert.True(result.Success);
    }
}
