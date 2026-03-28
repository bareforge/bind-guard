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

            foreach (var attr in element.Attributes())
            {
                var value = attr.Value;
                if (!value.StartsWith("{Binding", StringComparison.Ordinal))
                    continue;

                var parsed = BindingMarkupParser.Parse(value);
                bindings.Add(parsed with
                {
                    SourceElement = elementName,
                    TargetProperty = attr.Name.LocalName,
                    LineNumber = lineInfo.HasLineInfo() ? lineInfo.LineNumber : 0,
                });
            }
        }

        return bindings;
    }
}
