using System.Xml.Linq;

namespace BindGuard.Resolution;

/// <summary>XAMLファイルのメタ情報</summary>
public record XamlFileInfo
{
    private static readonly XNamespace XNs = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly XNamespace DNs = "http://schemas.microsoft.com/expression/blend/2008";

    public required string FilePath { get; init; }
    public string? XClass { get; init; }
    public string? DesignDataContext { get; init; }
    public required IReadOnlyDictionary<string, string> NamespaceMappings { get; init; }

    /// <summary>XAMLファイルパスから静的情報を抽出</summary>
    public static XamlFileInfo FromFile(string xamlFilePath)
    {
        var content = File.ReadAllText(xamlFilePath);
        return FromString(content, xamlFilePath);
    }

    /// <summary>XAML文字列から静的情報を抽出</summary>
    public static XamlFileInfo FromString(string xamlContent, string filePath = "")
    {
        var doc = XDocument.Parse(xamlContent);
        var root = doc.Root!;

        var xClass = root.Attribute(XNs + "Class")?.Value;
        var designDc = root.Attribute(DNs + "DataContext")?.Value;

        var nsMappings = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var attr in root.Attributes())
        {
            if (!attr.IsNamespaceDeclaration) continue;
            if (!attr.Value.StartsWith("clr-namespace:", StringComparison.Ordinal)) continue;

            var prefix = attr.Name.LocalName;
            if (attr.Name.Namespace == XNamespace.Xmlns)
                prefix = attr.Name.LocalName;
            else
                continue;

            var clrNs = attr.Value["clr-namespace:".Length..];
            var semiIdx = clrNs.IndexOf(';');
            if (semiIdx >= 0) clrNs = clrNs[..semiIdx];
            nsMappings[prefix] = clrNs;
        }

        return new XamlFileInfo
        {
            FilePath = filePath,
            XClass = xClass,
            DesignDataContext = designDc,
            NamespaceMappings = nsMappings,
        };
    }
}
