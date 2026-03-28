namespace Pane.Parsing;

/// <summary>{Binding ...} マークアップ拡張構文をパースする</summary>
public static class BindingMarkupParser
{
    /// <summary>バインディングマークアップ文字列をパースしてBindingInfoの部分情報を返す</summary>
    /// <remarks>SourceElement, TargetProperty, LineNumberは呼び出し側で設定する</remarks>
    public static BindingInfo Parse(string markup)
    {
        // "{Binding" プレフィックスと末尾 "}" を除去
        var inner = markup.Trim();
        if (inner.StartsWith("{Binding", StringComparison.Ordinal))
            inner = inner["{Binding".Length..];
        if (inner.EndsWith('}'))
            inner = inner[..^1];
        inner = inner.Trim();

        // トップレベルのカンマで分割（ネストした {} 内のカンマは無視）
        var parts = SplitTopLevel(inner);

        string? path = null;
        string? converterKey = null;
        string? mode = null;
        string? elementName = null;
        string? relativeSource = null;

        for (var i = 0; i < parts.Count; i++)
        {
            var part = parts[i].Trim();
            if (string.IsNullOrEmpty(part)) continue;

            var eqIndex = part.IndexOf('=');
            if (eqIndex < 0)
            {
                // キーなし → 最初のパートならPath
                if (i == 0)
                    path = part;
                continue;
            }

            var key = part[..eqIndex].Trim();
            var value = part[(eqIndex + 1)..].Trim();

            switch (key)
            {
                case "Path":
                    path = value;
                    break;
                case "Converter":
                    converterKey = ExtractStaticResource(value);
                    break;
                case "Mode":
                    mode = value;
                    break;
                case "ElementName":
                    elementName = value;
                    break;
                case "RelativeSource":
                    relativeSource = value;
                    break;
            }
        }

        return new BindingInfo
        {
            Path = path ?? "",
            ConverterKey = converterKey,
            Mode = mode,
            ElementName = elementName,
            RelativeSource = relativeSource,
            SourceElement = "",
            TargetProperty = "",
        };
    }

    /// <summary>トップレベルのカンマで分割（ネストした {} 内のカンマは無視）</summary>
    private static List<string> SplitTopLevel(string input)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;

        for (var i = 0; i < input.Length; i++)
        {
            switch (input[i])
            {
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    break;
                case ',' when depth == 0:
                    parts.Add(input[start..i]);
                    start = i + 1;
                    break;
            }
        }

        if (start < input.Length)
            parts.Add(input[start..]);

        return parts;
    }

    /// <summary>{StaticResource Foo} からリソースキーを抽出</summary>
    private static string? ExtractStaticResource(string value)
    {
        const string prefix = "{StaticResource ";
        if (value.StartsWith(prefix, StringComparison.Ordinal) && value.EndsWith('}'))
        {
            return value[prefix.Length..^1].Trim();
        }
        return value;
    }
}
