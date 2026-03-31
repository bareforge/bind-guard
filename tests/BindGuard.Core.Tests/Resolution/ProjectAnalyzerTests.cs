using BindGuard.Analysis;
using BindGuard.Tests.TestFixtures;

namespace BindGuard.Tests.Resolution;

public class ProjectAnalyzerTests
{
    [Fact]
    public void AnalyzeAll_TestFixtures_FindsXamlFiles()
    {
        var report = ProjectAnalyzer.ForProject("TestFixtures")
            .WithAssemblies(typeof(SimpleViewModel).Assembly)
            .AnalyzeAll();
        // SimpleView, BrokenView, ConverterView have DesignInstance pointing to SimpleViewModel
        // or will be unresolved — either way, the analyzer processes them
        Assert.True(report.Reports.Count + report.UnresolvedXamlFiles.Count > 0);
    }
}
