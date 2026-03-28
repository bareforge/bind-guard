using System.Reflection;

namespace Pane.Resolution;

/// <summary>ユーザー指定のディクショナリでView→VMマッピング</summary>
public class ExplicitMappingStrategy : IDataContextStrategy
{
    private readonly Dictionary<string, Type> _mappings;

    public ExplicitMappingStrategy(Dictionary<string, Type> mappings)
        => _mappings = mappings;

    public Type? Resolve(XamlFileInfo xamlInfo, IEnumerable<Assembly> searchAssemblies)
    {
        if (_mappings.TryGetValue(Path.GetFileName(xamlInfo.FilePath), out var type))
            return type;
        if (xamlInfo.XClass is not null && _mappings.TryGetValue(xamlInfo.XClass, out type))
            return type;
        return null;
    }
}
