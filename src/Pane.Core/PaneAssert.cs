using System.Reflection;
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
    private readonly List<string> _expectedCommands = new();
    private readonly List<string> _expectedConverters = new();
    private readonly List<Assembly> _converterAssemblies = new();
    private readonly List<string> _resourcePaths = new();
    private readonly Dictionary<string, Type> _ancestorContexts = new();

    public PaneAssertBuilder(string xamlPath) => _xamlPath = xamlPath;
    public PaneAssertBuilder WithViewModel<T>() { _viewModelType = typeof(T); return this; }

    public PaneAssertBuilder HasBinding(string propertyPath)
    {
        _expectedBindings.Add(propertyPath);
        return this;
    }

    public PaneAssertBuilder HasCommand(string commandName)
    {
        _expectedCommands.Add(commandName);
        return this;
    }

    public PaneAssertBuilder HasConverter(string converterKey)
    {
        _expectedConverters.Add(converterKey);
        return this;
    }

    public PaneAssertBuilder HasConverter(string converterKey, Type expectedType)
    {
        _expectedConverters.Add(converterKey);
        return this;
    }

    public PaneAssertBuilder WithConverterAssemblies(params Assembly[] assemblies)
    {
        _converterAssemblies.AddRange(assemblies);
        return this;
    }

    public PaneAssertBuilder WithResources(string xamlFilePath)
    {
        _resourcePaths.Add(xamlFilePath);
        return this;
    }

    public PaneAssertBuilder WithAncestorContext<TAncestor, TViewModel>()
    {
        _ancestorContexts[typeof(TAncestor).Name] = typeof(TViewModel);
        return this;
    }

    public AnalysisReport Verify()
    {
        var builder = XamlAnalyzer.ForXaml(_xamlPath).WithViewModel(_viewModelType!);

        if (_converterAssemblies.Count > 0)
            builder.WithConverterAssemblies(_converterAssemblies.ToArray());

        foreach (var resPath in _resourcePaths)
            builder.WithResources(resPath);

        foreach (var (ancestorType, vmType) in _ancestorContexts)
            builder.WithAncestorContext(ancestorType, vmType);

        var report = builder.Analyze();
        if (!report.AllBindingsValid)
            throw new PaneVerificationException(report);
        return report;
    }
}
