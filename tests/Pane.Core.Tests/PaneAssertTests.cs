using Pane.Tests.TestFixtures;

namespace Pane.Tests;

public class PaneAssertTests
{
    [Fact]
    public void SimpleView_AllBindingsValid()
    {
        var report = PaneAssert
            .ForXaml("TestFixtures/SimpleView.xaml")
            .WithViewModel<SimpleViewModel>()
            .Verify();
        Assert.True(report.AllBindingsValid);
    }

    [Fact]
    public void BrokenView_DetectsMissingProperty()
    {
        var ex = Assert.Throws<PaneVerificationException>(() =>
        {
            PaneAssert
                .ForXaml("TestFixtures/BrokenView.xaml")
                .WithViewModel<SimpleViewModel>()
                .Verify();
        });
        Assert.Contains(ex.Report.Errors, e => e.PropertyPath == "NonExistentProperty");
    }
}
