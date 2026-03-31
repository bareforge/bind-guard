using System.Windows.Controls;
using BindGuard.Tests.TestFixtures;

namespace BindGuard.Tests;

public class BindGuardAssertTests
{
    [Fact]
    public void SimpleView_AllBindingsValid()
    {
        var report = BindGuardAssert
            .ForXaml("TestFixtures/SimpleView.xaml")
            .WithViewModel<SimpleViewModel>()
            .Verify();
        Assert.True(report.AllBindingsValid);
    }

    [Fact]
    public void BrokenView_DetectsMissingProperty()
    {
        var ex = Assert.Throws<BindGuardVerificationException>(() =>
        {
            BindGuardAssert
                .ForXaml("TestFixtures/BrokenView.xaml")
                .WithViewModel<SimpleViewModel>()
                .Verify();
        });
        Assert.Contains(ex.Report.Errors, e => e.PropertyPath == "NonExistentProperty");
    }

    [Fact]
    public void AdvancedView_WithAncestorContext_AllBindingsValid()
    {
        var report = BindGuardAssert
            .ForXaml("TestFixtures/AdvancedView.xaml")
            .WithViewModel<AdvancedViewModel>()
            .WithAncestorContext<UserControl, ParentViewModel>()
            .Verify();
        Assert.True(report.AllBindingsValid);
    }

    [Fact]
    public void AdvancedView_WithoutAncestorContext_SkipsAncestorBindings()
    {
        // Without ancestor context, ancestor bindings are skipped (not errors)
        var report = BindGuardAssert
            .ForXaml("TestFixtures/AdvancedView.xaml")
            .WithViewModel<AdvancedViewModel>()
            .Verify();
        Assert.True(report.AllBindingsValid);
    }
}
