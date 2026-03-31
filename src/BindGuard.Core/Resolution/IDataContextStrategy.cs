using System.Reflection;

namespace BindGuard.Resolution;

public interface IDataContextStrategy
{
    /// <summary>XAML情報からViewModel型の解決を試みる</summary>
    Type? Resolve(XamlFileInfo xamlInfo, IEnumerable<Assembly> searchAssemblies);
}
