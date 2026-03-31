using System.Reflection;

namespace BindGuard.Resolution;

/// <summary>ユーザー指定のディクショナリでView→VMマッピング</summary>
public class ExplicitMappingStrategy : IDataContextStrategy
{
    private readonly Dictionary<string, Type> _mappings;

    public ExplicitMappingStrategy(Dictionary<string, Type> mappings)
        => _mappings = mappings;

    public Type? Resolve(XamlFileInfo xamlInfo, IEnumerable<Assembly> searchAssemblies)
    {
        // Try normalized relative path first (more specific, avoids collisions)
        var normalizedPath = xamlInfo.FilePath.Replace('\\', '/');
        foreach (var key in _mappings.Keys)
        {
            var normalizedKey = key.Replace('\\', '/');
            if (normalizedPath.EndsWith(normalizedKey, StringComparison.OrdinalIgnoreCase))
                return _mappings[key];
        }

        // Fall back to filename-only match
        if (_mappings.TryGetValue(Path.GetFileName(xamlInfo.FilePath), out var type))
            return type;
        if (xamlInfo.XClass is not null && _mappings.TryGetValue(xamlInfo.XClass, out type))
            return type;
        return null;
    }
}
