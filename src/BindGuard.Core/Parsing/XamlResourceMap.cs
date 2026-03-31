using System.Xml.Linq;

namespace BindGuard.Parsing;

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

            // *.Resources の直接の子、またはネストされた ResourceDictionary の子を探す
            CollectKeyedResources(element, resources);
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

    /// <summary>
    /// XAMLファイルからMergedDictionariesを再帰的に解決してリソースマップを構築する。
    /// App.xaml等のルートファイルを起点に、参照されているResourceDictionaryも辿る。
    /// </summary>
    public static XamlResourceMap FromXamlWithMergedDictionaries(string xamlFilePath)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return FromXamlRecursive(xamlFilePath, visited);
    }

    /// <summary>
    /// プロジェクトディレクトリ内のApp.xaml + 全ResourceDictionary XAMLからリソースマップを構築。
    /// </summary>
    public static XamlResourceMap FromProject(string projectDirectory)
    {
        var map = new XamlResourceMap(new Dictionary<string, string>(StringComparer.Ordinal));

        // App.xaml を探す
        var appXaml = Directory.GetFiles(projectDirectory, "App.xaml", SearchOption.TopDirectoryOnly)
            .FirstOrDefault();
        if (appXaml is not null)
        {
            var appMap = FromXamlWithMergedDictionaries(appXaml);
            map = map.Merge(appMap);
        }

        // Themes/ ディレクトリ内の全XAMLファイルを探す
        var themesDir = Path.Combine(projectDirectory, "Themes");
        if (Directory.Exists(themesDir))
        {
            foreach (var themeXaml in Directory.GetFiles(themesDir, "*.xaml", SearchOption.AllDirectories))
            {
                try
                {
                    var themeMap = FromXamlWithMergedDictionaries(themeXaml);
                    map = map.Merge(themeMap);
                }
                catch { /* パース失敗は無視 */ }
            }
        }

        return map;
    }

    private static XamlResourceMap FromXamlRecursive(string xamlFilePath, HashSet<string> visited,
        string? projectDirectory = null)
    {
        var fullPath = Path.GetFullPath(xamlFilePath);
        if (!visited.Add(fullPath) || !File.Exists(fullPath))
            return new XamlResourceMap(new Dictionary<string, string>(StringComparer.Ordinal));

        // プロジェクトディレクトリが未指定の場合、XAMLファイルのディレクトリを使用
        projectDirectory ??= Path.GetDirectoryName(fullPath) ?? ".";

        var content = File.ReadAllText(fullPath);
        var map = FromXaml(content);

        // MergedDictionaries の Source 属性を辿る
        try
        {
            var doc = XDocument.Parse(content);
            var wpfNs = (XNamespace)"http://schemas.microsoft.com/winfx/2006/xaml/presentation";

            foreach (var element in doc.Descendants())
            {
                if (element.Name.LocalName != "ResourceDictionary")
                    continue;

                var source = element.Attribute("Source")?.Value;
                if (source is null)
                    continue;

                // pack://application URIの処理
                if (source.StartsWith("pack://", StringComparison.OrdinalIgnoreCase))
                {
                    // 他のアセンブリのリソース（;component/を含む）はスキップ
                    if (source.Contains(";component/", StringComparison.OrdinalIgnoreCase))
                        continue;

                    // 同一アセンブリのリソース: pack://application:,,,/ 以降を相対パスとして解決
                    const string packPrefix = "pack://application:,,,/";
                    if (source.StartsWith(packPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        var relativePath = source[packPrefix.Length..];
                        var resolvedPath = Path.GetFullPath(Path.Combine(projectDirectory, relativePath));
                        var childMap = FromXamlRecursive(resolvedPath, visited, projectDirectory);
                        map = map.Merge(childMap);
                    }
                    continue;
                }

                // 相対パスをXAMLファイルの位置から解決
                var baseDir = Path.GetDirectoryName(fullPath) ?? ".";
                var resolvedRelPath = Path.GetFullPath(Path.Combine(baseDir, source));

                var childRelMap = FromXamlRecursive(resolvedRelPath, visited, projectDirectory);
                map = map.Merge(childRelMap);
            }
        }
        catch { /* パース失敗は無視 */ }

        return map;
    }

    /// <summary>要素の子（ResourceDictionaryネストを辿る）からx:Key付きリソースを収集</summary>
    private static void CollectKeyedResources(XElement container, Dictionary<string, string> resources)
    {
        foreach (var child in container.Elements())
        {
            var keyAttr = child.Attribute(XNs + "Key");
            if (keyAttr is not null)
            {
                var typeName = ResolveClrTypeName(child);
                if (typeName is not null)
                    resources[keyAttr.Value] = typeName;
                continue;
            }

            // ResourceDictionary 要素（x:Key なし）はネストを辿る
            if (child.Name.LocalName == "ResourceDictionary"
                || child.Name.LocalName.EndsWith(".MergedDictionaries", StringComparison.Ordinal))
            {
                CollectKeyedResources(child, resources);
            }
        }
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
