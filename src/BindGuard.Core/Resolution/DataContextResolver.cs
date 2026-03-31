using System.Reflection;

namespace BindGuard.Resolution;

/// <summary>ストラテジチェーンでDataContext型を解決</summary>
public class DataContextResolver
{
    private readonly List<IDataContextStrategy> _strategies;
    private readonly List<Assembly> _assemblies;

    public DataContextResolver(IEnumerable<Assembly> assemblies)
    {
        _assemblies = assemblies.ToList();
        _strategies = new List<IDataContextStrategy>
        {
            new DesignInstanceStrategy(),
            new ConventionStrategy(),
        };
    }

    public DataContextResolver WithExplicitMappings(Dictionary<string, Type> mappings)
    {
        _strategies.Insert(0, new ExplicitMappingStrategy(mappings));
        return this;
    }

    public Type? Resolve(XamlFileInfo xamlInfo)
    {
        foreach (var strategy in _strategies)
        {
            var result = strategy.Resolve(xamlInfo, _assemblies);
            if (result is not null) return result;
        }
        return null;
    }
}
