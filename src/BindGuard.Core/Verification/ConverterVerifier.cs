using System.Reflection;
using BindGuard.Parsing;

namespace BindGuard.Verification;

/// <summary>XAML内で参照されるコンバーターの存在を検証する</summary>
public class ConverterVerifier
{
    private readonly List<Assembly> _assemblies;

    /// <summary>検索対象のアセンブリを指定</summary>
    public ConverterVerifier(IEnumerable<Assembly> assemblies)
    {
        _assemblies = assemblies.ToList();
    }

    /// <summary>コンバーターキーに対応する型がIValueConverterを実装しているか検証</summary>
    public VerificationResult VerifyConverter(string converterKey, XamlResourceMap resourceMap)
    {
        if (!resourceMap.Resources.TryGetValue(converterKey, out var typeName))
        {
            return new VerificationResult
            {
                PropertyPath = converterKey,
                IsValid = false,
                ErrorMessage = $"Converter resource '{converterKey}' not found in XAML resources",
            };
        }

        var type = FindType(typeName);
        if (type is null)
        {
            return new VerificationResult
            {
                PropertyPath = converterKey,
                IsValid = false,
                ErrorMessage = $"Converter type '{typeName}' (key: '{converterKey}') not found in provided assemblies",
            };
        }

        if (!ImplementsIValueConverter(type))
        {
            return new VerificationResult
            {
                PropertyPath = converterKey,
                IsValid = false,
                ErrorMessage = $"Type '{typeName}' (key: '{converterKey}') does not implement IValueConverter",
            };
        }

        return new VerificationResult
        {
            PropertyPath = converterKey,
            IsValid = true,
        };
    }

    /// <summary>バインディング一覧からコンバーター参照を一括検証</summary>
    public IReadOnlyList<VerificationResult> VerifyAll(
        IEnumerable<BindingInfo> bindings,
        XamlResourceMap resourceMap)
    {
        var results = new List<VerificationResult>();
        var verified = new HashSet<string>(StringComparer.Ordinal);

        foreach (var binding in bindings)
        {
            if (binding.ConverterKey is null) continue;
            if (!verified.Add(binding.ConverterKey)) continue;
            results.Add(VerifyConverter(binding.ConverterKey, resourceMap));
        }

        return results;
    }

    private Type? FindType(string fullTypeName)
    {
        foreach (var assembly in _assemblies)
        {
            var type = assembly.GetType(fullTypeName);
            if (type is not null) return type;
        }

        // 名前空間なしの場合、型名でアセンブリをスキャン
        if (!fullTypeName.Contains('.'))
        {
            foreach (var assembly in _assemblies)
            {
                var type = assembly.GetExportedTypes()
                    .FirstOrDefault(t => t.Name == fullTypeName);
                if (type is not null) return type;
            }
        }

        return null;
    }

    /// <summary>IValueConverterの実装チェック（名前ベースでWPFハード依存を回避）</summary>
    private static bool ImplementsIValueConverter(Type type)
    {
        return type.GetInterfaces().Any(i =>
            i.Name == "IValueConverter" &&
            (i.Namespace == "System.Windows.Data" || i.FullName == "System.Windows.Data.IValueConverter"));
    }
}
