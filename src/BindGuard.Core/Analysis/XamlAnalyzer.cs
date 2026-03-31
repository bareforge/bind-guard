using System.Reflection;
using BindGuard.Parsing;
using BindGuard.Resolution;
using BindGuard.Verification;

namespace BindGuard.Analysis;

public static class XamlAnalyzer
{
    public static XamlAnalyzerBuilder ForXaml(string xamlFilePath)
        => new(xamlFilePath);
}

public class XamlAnalyzerBuilder
{
    private readonly string _xamlPath;
    private Type? _viewModelType;
    private readonly List<Assembly> _converterAssemblies = new();
    private readonly List<string> _resourceXamlPaths = new();
    private readonly Dictionary<string, Type> _ancestorContexts = new();

    public XamlAnalyzerBuilder(string xamlPath) => _xamlPath = xamlPath;
    public XamlAnalyzerBuilder WithViewModel<T>() { _viewModelType = typeof(T); return this; }
    public XamlAnalyzerBuilder WithViewModel(Type type) { _viewModelType = type; return this; }

    public XamlAnalyzerBuilder WithConverterAssemblies(params Assembly[] assemblies)
    {
        _converterAssemblies.AddRange(assemblies);
        return this;
    }

    public XamlAnalyzerBuilder WithResources(string xamlFilePath)
    {
        _resourceXamlPaths.Add(xamlFilePath);
        return this;
    }

    /// <summary>祖先要素のDataContext型を登録（RelativeSource AncestorType バインディングの検証用）</summary>
    public XamlAnalyzerBuilder WithAncestorContext<TAncestor, TViewModel>()
    {
        _ancestorContexts[typeof(TAncestor).Name] = typeof(TViewModel);
        return this;
    }

    /// <summary>祖先要素のDataContext型を登録（型名文字列版）</summary>
    public XamlAnalyzerBuilder WithAncestorContext(string ancestorTypeName, Type viewModelType)
    {
        _ancestorContexts[ancestorTypeName] = viewModelType;
        return this;
    }

    /// <summary>XAMLファイルからVM型を自動解決（DesignInstance → Convention の順）</summary>
    public XamlAnalyzerBuilder ResolveViewModel(params Assembly[] searchAssemblies)
    {
        var xamlContent = File.ReadAllText(_xamlPath);
        var xamlInfo = XamlFileInfo.FromString(xamlContent, _xamlPath);
        var resolver = new DataContextResolver(searchAssemblies);
        _viewModelType = resolver.Resolve(xamlInfo);
        return this;
    }

    public AnalysisReport Analyze()
    {
        if (_viewModelType is null)
            throw new InvalidOperationException(
                "ViewModel type must be specified. Call WithViewModel<T>() or ResolveViewModel() before Analyze().");

        var xamlContent = File.ReadAllText(_xamlPath);
        var extractor = new XamlBindingExtractor();
        var bindings = extractor.ExtractFromString(xamlContent);
        var verifier = new PropertyPathVerifier();

        ConverterVerifier? converterVerifier = null;
        XamlResourceMap? resourceMap = null;

        if (_converterAssemblies.Count > 0)
        {
            converterVerifier = new ConverterVerifier(_converterAssemblies);
            resourceMap = XamlResourceMap.FromXaml(xamlContent);

            foreach (var resPath in _resourceXamlPaths)
            {
                var additional = XamlResourceMap.FromXaml(File.ReadAllText(resPath));
                resourceMap = resourceMap.Merge(additional);
            }
        }

        var results = verifier.VerifyAll(_viewModelType, bindings, converterVerifier, resourceMap, _ancestorContexts);
        return new AnalysisReport(_xamlPath, _viewModelType, bindings, results);
    }
}
