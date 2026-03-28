using Pane.Analysis;

namespace Pane;

public static class PaneAssert
{
    public static PaneAssertBuilder ForXaml(string xamlFilePath) => new(xamlFilePath);
}

public class PaneAssertBuilder
{
    private readonly string _xamlPath;
    private Type? _viewModelType;
    private readonly List<string> _expectedBindings = new();

    public PaneAssertBuilder(string xamlPath) => _xamlPath = xamlPath;
    public PaneAssertBuilder WithViewModel<T>() { _viewModelType = typeof(T); return this; }

    public PaneAssertBuilder HasBinding(string propertyPath)
    {
        _expectedBindings.Add(propertyPath);
        return this;
    }

    public AnalysisReport Verify()
    {
        var report = XamlAnalyzer.ForXaml(_xamlPath).WithViewModel(_viewModelType!).Analyze();
        if (!report.AllBindingsValid)
            throw new PaneVerificationException(report);
        return report;
    }
}
