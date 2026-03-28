using Pane.Parsing;
using Pane.Verification;

namespace Pane.Analysis;

public static class XamlAnalyzer
{
    public static XamlAnalyzerBuilder ForXaml(string xamlFilePath)
        => new(xamlFilePath);
}

public class XamlAnalyzerBuilder
{
    private readonly string _xamlPath;
    private Type? _viewModelType;

    public XamlAnalyzerBuilder(string xamlPath) => _xamlPath = xamlPath;
    public XamlAnalyzerBuilder WithViewModel<T>() { _viewModelType = typeof(T); return this; }
    public XamlAnalyzerBuilder WithViewModel(Type type) { _viewModelType = type; return this; }

    public AnalysisReport Analyze()
    {
        var extractor = new XamlBindingExtractor();
        var bindings = extractor.Extract(_xamlPath);
        var verifier = new PropertyPathVerifier();
        var results = verifier.VerifyAll(_viewModelType!, bindings);
        return new AnalysisReport(_xamlPath, _viewModelType!, bindings, results);
    }
}
