using System.Reflection;
using BindGuard.Analysis;

namespace BindGuard;

public static class BindGuardAssert
{
    public static BindGuardAssertBuilder ForXaml(string xamlFilePath) => new(xamlFilePath);
}

public class BindGuardAssertBuilder
{
    private readonly string _xamlPath;
    private Type? _viewModelType;
    private readonly List<string> _expectedBindings = new();
    private readonly List<string> _expectedCommands = new();
    private readonly List<string> _expectedConverters = new();
    private readonly List<Assembly> _converterAssemblies = new();
    private readonly List<string> _resourcePaths = new();
    private readonly Dictionary<string, Type> _ancestorContexts = new();
    private readonly Dictionary<string, Type> _expectedConverterTypes = new();

    public BindGuardAssertBuilder(string xamlPath) => _xamlPath = xamlPath;
    public BindGuardAssertBuilder WithViewModel<T>() { _viewModelType = typeof(T); return this; }

    public BindGuardAssertBuilder HasBinding(string propertyPath)
    {
        _expectedBindings.Add(propertyPath);
        return this;
    }

    public BindGuardAssertBuilder HasCommand(string commandName)
    {
        _expectedCommands.Add(commandName);
        return this;
    }

    public BindGuardAssertBuilder HasConverter(string converterKey)
    {
        _expectedConverters.Add(converterKey);
        return this;
    }

    public BindGuardAssertBuilder HasConverter(string converterKey, Type expectedType)
    {
        _expectedConverters.Add(converterKey);
        _expectedConverterTypes[converterKey] = expectedType;
        return this;
    }

    public BindGuardAssertBuilder WithConverterAssemblies(params Assembly[] assemblies)
    {
        _converterAssemblies.AddRange(assemblies);
        return this;
    }

    public BindGuardAssertBuilder WithResources(string xamlFilePath)
    {
        _resourcePaths.Add(xamlFilePath);
        return this;
    }

    public BindGuardAssertBuilder WithAncestorContext<TAncestor, TViewModel>()
    {
        _ancestorContexts[typeof(TAncestor).Name] = typeof(TViewModel);
        return this;
    }

    public BindGuardAssertBuilder WithAncestorContext(string ancestorTypeName, Type viewModelType)
    {
        _ancestorContexts[ancestorTypeName] = viewModelType;
        return this;
    }

    public AnalysisReport Verify()
    {
        if (_viewModelType is null)
            throw new InvalidOperationException("WithViewModel<T>() must be called before Verify().");

        var builder = XamlAnalyzer.ForXaml(_xamlPath).WithViewModel(_viewModelType);

        if (_converterAssemblies.Count > 0)
            builder.WithConverterAssemblies(_converterAssemblies.ToArray());

        foreach (var resPath in _resourcePaths)
            builder.WithResources(resPath);

        foreach (var (ancestorType, vmType) in _ancestorContexts)
            builder.WithAncestorContext(ancestorType, vmType);

        var report = builder.Analyze();
        if (!report.AllBindingsValid)
            throw new BindGuardVerificationException(report);

        // HasBinding() で指定されたパスが実際に抽出されたバインディングに存在するか検証
        var extractedPaths = report.Bindings.Select(b => b.Path).ToHashSet(StringComparer.Ordinal);
        foreach (var expected in _expectedBindings)
        {
            if (!extractedPaths.Contains(expected))
                throw new BindGuardVerificationException(
                    $"Expected binding '{expected}' was not found in XAML '{_xamlPath}'.", report);
        }

        // HasCommand() で指定されたコマンドが存在するか検証
        foreach (var expected in _expectedCommands)
        {
            if (!extractedPaths.Contains(expected))
                throw new BindGuardVerificationException(
                    $"Expected command binding '{expected}' was not found in XAML '{_xamlPath}'.", report);
        }

        // HasConverter() で指定されたコンバーターが実際に使われているか検証
        var extractedConverters = report.Bindings
            .Where(b => b.ConverterKey is not null)
            .Select(b => b.ConverterKey!)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var expected in _expectedConverters)
        {
            if (!extractedConverters.Contains(expected))
                throw new BindGuardVerificationException(
                    $"Expected converter '{expected}' was not found in XAML '{_xamlPath}'.", report);
        }

        return report;
    }
}
