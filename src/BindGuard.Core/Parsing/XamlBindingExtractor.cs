using System.Xml;
using System.Xml.Linq;

namespace BindGuard.Parsing;

/// <summary>XAMLファイルからバインディング式を抽出する</summary>
public class XamlBindingExtractor
{
    /// <summary>XAMLファイルパスからバインディング情報を抽出</summary>
    public IReadOnlyList<BindingInfo> Extract(string xamlFilePath)
    {
        var content = File.ReadAllText(xamlFilePath);
        return ExtractFromString(content);
    }

    /// <summary>DataTemplate系要素の名前一覧（DataContextがVMではなくアイテム型になる要素）</summary>
    private static readonly HashSet<string> DataTemplateElements = new(StringComparer.Ordinal)
    {
        "DataTemplate", "ItemTemplate", "HierarchicalDataTemplate",
        "CellTemplate", "CellEditingTemplate", "HeaderTemplate",
        "ContentTemplate", "ItemContainerStyle",
        // Setter.Value内もDataContext不明（TreeViewItem.IsExpanded等）
        "Setter",
        // GridViewColumn/DataGridColumn内のバインディングはItemsSourceの要素型
        "GridViewColumn",
        "DataGridTextColumn", "DataGridCheckBoxColumn", "DataGridComboBoxColumn",
        "DataGridHyperlinkColumn", "DataGridTemplateColumn",
    };

    /// <summary>要素がDataTemplate/Setter/GridViewColumn等、ルートVMではない文脈内にあるか判定</summary>
    private static bool IsInsideNonVmContext(XElement element)
    {
        // 要素自身もチェック（GridViewColumn の DisplayMemberBinding 等）
        var current = element;
        while (current is not null)
        {
            var localName = current.Name.LocalName;
            if (DataTemplateElements.Contains(localName))
                return true;
            // 添付プロパティ構文: "ListView.ItemTemplate" 等
            if (localName.Contains('.') && DataTemplateElements.Contains(localName.Split('.').Last()))
                return true;
            current = current.Parent;
        }
        return false;
    }

    /// <summary>XAML文字列からバインディング情報を抽出</summary>
    public IReadOnlyList<BindingInfo> ExtractFromString(string xamlContent)
    {
        var doc = XDocument.Parse(xamlContent, LoadOptions.SetLineInfo);
        var bindings = new List<BindingInfo>();

        foreach (var element in doc.Descendants())
        {
            var lineInfo = (IXmlLineInfo)element;
            var elementName = element.Name.LocalName;

            // オブジェクト要素構文: <Binding Path="Name" /> （MultiBindingの子以外）
            if (elementName == "Binding" && element.Parent?.Name.LocalName is not ("MultiBinding" and not null)
                && !(element.Parent?.Name.LocalName.EndsWith(".MultiBinding") ?? false))
            {
                var pathAttr = element.Attribute("Path");
                var converterAttr = element.Attribute("Converter");
                var modeAttr = element.Attribute("Mode");
                var elementNameAttr = element.Attribute("ElementName");
                var relativeSourceAttr = element.Attribute("RelativeSource");

                // 親の添付プロパティ名からTargetPropertyを推定
                var parentName = element.Parent?.Name.LocalName ?? "";
                var targetProp = parentName.Contains('.')
                    ? parentName.Split('.').Last()
                    : parentName;
                var sourceElem = element.Parent?.Parent?.Name.LocalName ?? parentName;

                // RelativeSourceDetail をパース
                RelativeSourceInfo? relativeSourceDetail = null;
                if (relativeSourceAttr?.Value is not null)
                {
                    var tempParsed = BindingMarkupParser.Parse($"{{Binding RelativeSource={relativeSourceAttr.Value}}}");
                    relativeSourceDetail = tempParsed.RelativeSourceDetail;
                }

                bindings.Add(new BindingInfo
                {
                    Path = pathAttr?.Value ?? "",
                    ConverterKey = converterAttr?.Value is { } cv2 ? ExtractStaticResourceFromValue(cv2) : null,
                    Mode = modeAttr?.Value,
                    ElementName = elementNameAttr?.Value,
                    RelativeSource = relativeSourceAttr?.Value,
                    RelativeSourceDetail = relativeSourceDetail,
                    IsInsideNonVmContext = IsInsideNonVmContext(element),
                    SourceElement = sourceElem,
                    TargetProperty = targetProp,
                    LineNumber = lineInfo.HasLineInfo() ? lineInfo.LineNumber : 0,
                });
                continue;
            }

            // MultiBinding: extract child Binding elements
            if (elementName == "MultiBinding" || elementName.EndsWith(".MultiBinding"))
            {
                foreach (var child in element.Elements())
                {
                    if (child.Name.LocalName != "Binding") continue;

                    var childLineInfo = (IXmlLineInfo)child;
                    var pathAttr = child.Attribute("Path");
                    var converterAttr = child.Attribute("Converter");
                    var modeAttr = child.Attribute("Mode");
                    var elementNameAttr = child.Attribute("ElementName");
                    var relativeSourceAttr = child.Attribute("RelativeSource");

                    // Determine parent property from the MultiBinding's attached property name
                    var parentProp = elementName.Contains('.')
                        ? elementName.Split('.').Last()
                        : element.Parent?.Name.LocalName ?? "";

                    // RelativeSourceDetail をパース
                    RelativeSourceInfo? relativeSourceDetail = null;
                    if (relativeSourceAttr?.Value is not null)
                    {
                        var tempParsed = BindingMarkupParser.Parse($"{{Binding RelativeSource={relativeSourceAttr.Value}}}");
                        relativeSourceDetail = tempParsed.RelativeSourceDetail;
                    }

                    // TargetProperty: MultiBindingの親の添付プロパティ構文から推定
                    string targetProp;
                    if (elementName.Contains('.'))
                    {
                        // e.g. "Button.Command" or "TextBlock.Text"
                        targetProp = elementName.Split('.').Last();
                    }
                    else if (element.Parent?.Name.LocalName is { } grandParentName && grandParentName.Contains('.'))
                    {
                        // MultiBinding が添付プロパティ要素の子の場合
                        targetProp = grandParentName.Split('.').Last();
                    }
                    else
                    {
                        targetProp = "MultiBinding";
                    }

                    bindings.Add(new BindingInfo
                    {
                        Path = pathAttr?.Value ?? "",
                        ConverterKey = converterAttr?.Value is { } cv ? ExtractStaticResourceFromValue(cv) : null,
                        Mode = modeAttr?.Value,
                        ElementName = elementNameAttr?.Value,
                        RelativeSource = relativeSourceAttr?.Value,
                        RelativeSourceDetail = relativeSourceDetail,
                        IsInsideNonVmContext = IsInsideNonVmContext(element),
                        SourceElement = parentProp,
                        TargetProperty = targetProp,
                        LineNumber = childLineInfo.HasLineInfo() ? childLineInfo.LineNumber : 0,
                    });
                }
                continue;
            }

            foreach (var attr in element.Attributes())
            {
                var value = attr.Value;

                // TemplateBinding
                if (value.StartsWith("{TemplateBinding", StringComparison.Ordinal))
                {
                    var parsed = BindingMarkupParser.ParseTemplateBinding(value);
                    bindings.Add(parsed with
                    {
                        IsInsideNonVmContext = IsInsideNonVmContext(element),
                        SourceElement = elementName,
                        TargetProperty = attr.Name.LocalName,
                        LineNumber = lineInfo.HasLineInfo() ? lineInfo.LineNumber : 0,
                    });
                    continue;
                }

                if (!value.StartsWith("{Binding", StringComparison.Ordinal))
                    continue;

                var parsedBinding = BindingMarkupParser.Parse(value);
                bindings.Add(parsedBinding with
                {
                    IsInsideNonVmContext = IsInsideNonVmContext(element),
                    SourceElement = elementName,
                    TargetProperty = attr.Name.LocalName,
                    LineNumber = lineInfo.HasLineInfo() ? lineInfo.LineNumber : 0,
                });
            }
        }

        return bindings;
    }

    private static string? ExtractStaticResourceFromValue(string value)
    {
        const string prefix = "{StaticResource ";
        if (value.StartsWith(prefix, StringComparison.Ordinal) && value.EndsWith('}'))
            return value[prefix.Length..^1].Trim();
        return value;
    }
}
