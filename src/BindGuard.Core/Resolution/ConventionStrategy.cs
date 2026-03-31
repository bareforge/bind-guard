using System.Reflection;

namespace BindGuard.Resolution;

/// <summary>x:Class から命名規則でVM型を推定</summary>
public class ConventionStrategy : IDataContextStrategy
{
    public Type? Resolve(XamlFileInfo xamlInfo, IEnumerable<Assembly> searchAssemblies)
    {
        if (xamlInfo.XClass is null) return null;

        var candidates = GenerateCandidateNames(xamlInfo.XClass).ToList();
        foreach (var candidate in candidates)
        {
            foreach (var asm in searchAssemblies)
            {
                var type = asm.GetType(candidate);
                if (type is not null) return type;
            }
        }

        return null;
    }

    private static IEnumerable<string> GenerateCandidateNames(string xClass)
    {
        // "Foo.Bar.Views.BazView" → "Foo.Bar.ViewModels.BazViewModel"
        var lastDot = xClass.LastIndexOf('.');
        if (lastDot < 0) yield break;

        var ns = xClass[..lastDot];
        var className = xClass[(lastDot + 1)..];

        // Views → ViewModels 置換
        string vmNamespace;
        if (ns.EndsWith(".Views", StringComparison.Ordinal))
            vmNamespace = ns[..^".Views".Length] + ".ViewModels";
        else if (ns.Contains(".Views.", StringComparison.Ordinal))
            vmNamespace = ns.Replace(".Views.", ".ViewModels.");
        else
            vmNamespace = ns;

        // パターン1: FooView → FooViewModel
        if (className.EndsWith("View", StringComparison.Ordinal) && !className.EndsWith("ViewModel", StringComparison.Ordinal))
        {
            yield return $"{vmNamespace}.{className}Model";
        }

        // パターン2: FooPane → FooPaneViewModel
        yield return $"{vmNamespace}.{className}ViewModel";

        // パターン3: 元のクラス名をそのままVMとして試す
        yield return $"{vmNamespace}.{className}";
    }
}
