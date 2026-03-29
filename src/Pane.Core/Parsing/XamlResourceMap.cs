using System.Xml.Linq;

namespace Pane.Parsing;

/// <summary>XAMLリソースのキー→CLR型名マッピング</summary>
public class XamlResourceMap
{
    private static readonly XNamespace XNs = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>StaticResourceキー → CLR完全修飾型名</summary>
    public IReadOnlyDictionary<string, string> Resources { get; }

    private XamlResourceMap(Dictionary<string, string> resources)
    {
        Resources = resources;
    }

    /// <summary>XAML文字列から &lt;*.Resources&gt; セクションを解析して構築</summary>
    public static XamlResourceMap FromXaml(string xamlContent)
    {
        var doc = XDocument.Parse(xamlContent);
        var resources = new Dictionary<string, string>(StringComparer.Ordinal);

        // ルート要素が ResourceDictionary の場合、直接 x:Key 付き要素を検索
        if (doc.Root?.Name.LocalName == "ResourceDictionary")
        {
            foreach (var child in doc.Root.Elements())
            {
                var keyAttr = child.Attribute(XNs + "Key");
                if (keyAttr is null) continue;

                var typeName = ResolveClrTypeName(child);
                if (typeName is not null)
                    resources[keyAttr.Value] = typeName;
            }
        }

        // *.Resources 要素内の x:Key 付き要素を検索
        foreach (var element in doc.Descendants())
        {
            if (!element.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
                continue;

            foreach (var child in element.Elements())
            {
                var keyAttr = child.Attribute(XNs + "Key");
                if (keyAttr is null) continue;

                var typeName = ResolveClrTypeName(child);
                if (typeName is not null)
                    resources[keyAttr.Value] = typeName;
            }
        }

        return new XamlResourceMap(resources);
    }

    /// <summary>追加のリソースマップをマージ</summary>
    public XamlResourceMap Merge(XamlResourceMap other)
    {
        var merged = new Dictionary<string, string>(Resources, StringComparer.Ordinal);
        foreach (var kvp in other.Resources)
            merged[kvp.Key] = kvp.Value;
        return new XamlResourceMap(merged);
    }

    /// <summary>XML要素からCLR完全修飾型名を解決</summary>
    private static string? ResolveClrTypeName(XElement element)
    {
        var ns = element.Name.Namespace.NamespaceName;
        var localName = element.Name.LocalName;

        // clr-namespace:Foo.Bar;assembly=Baz 形式
        if (ns.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            var clrNs = ns["clr-namespace:".Length..];
            var semiIdx = clrNs.IndexOf(';');
            if (semiIdx >= 0)
                clrNs = clrNs[..semiIdx];
            return $"{clrNs}.{localName}";
        }

        // デフォルトWPF名前空間の場合はLocalNameのみ返す（型は複数名前空間に分散するため）
        if (ns == "http://schemas.microsoft.com/winfx/2006/xaml/presentation")
        {
            return localName;
        }

        return localName;
    }
}
