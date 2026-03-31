using System.Reflection;
using System.Text.RegularExpressions;

namespace BindGuard.Resolution;

/// <summary>d:DataContext="{d:DesignInstance Type=vm:Foo}" からVM型を解決</summary>
public partial class DesignInstanceStrategy : IDataContextStrategy
{
    [GeneratedRegex(@"Type\s*=\s*(?:(\w+):)?(\w+)")]
    private static partial Regex DesignInstanceTypeRegex();

    public Type? Resolve(XamlFileInfo xamlInfo, IEnumerable<Assembly> searchAssemblies)
    {
        if (xamlInfo.DesignDataContext is null) return null;

        var match = DesignInstanceTypeRegex().Match(xamlInfo.DesignDataContext);
        if (!match.Success) return null;

        var prefix = match.Groups[1].Success ? match.Groups[1].Value : null;
        var typeName = match.Groups[2].Value;

        string? clrNamespace = null;
        if (prefix is not null)
        {
            xamlInfo.NamespaceMappings.TryGetValue(prefix, out clrNamespace);
        }

        var fullName = clrNamespace is not null ? $"{clrNamespace}.{typeName}" : typeName;

        foreach (var asm in searchAssemblies)
        {
            var type = asm.GetType(fullName);
            if (type is not null) return type;
        }

        return null;
    }
}
