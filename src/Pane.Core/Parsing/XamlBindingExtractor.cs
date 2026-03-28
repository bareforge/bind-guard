using System.Xml;
using System.Xml.Linq;

namespace Pane.Parsing;

/// <summary>XAMLファイルからバインディング式を抽出する</summary>
public class XamlBindingExtractor
{
    /// <summary>XAMLファイルパスからバインディング情報を抽出</summary>
    public IReadOnlyList<BindingInfo> Extract(string xamlFilePath)
    {
        var content = File.ReadAllText(xamlFilePath);
        return ExtractFromString(content);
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

                    bindings.Add(new BindingInfo
                    {
                        Path = pathAttr?.Value ?? "",
                        ConverterKey = converterAttr?.Value is { } cv ? ExtractStaticResourceFromValue(cv) : null,
                        Mode = modeAttr?.Value,
                        ElementName = elementNameAttr?.Value,
                        RelativeSource = relativeSourceAttr?.Value,
                        SourceElement = parentProp,
                        TargetProperty = "MultiBinding",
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
