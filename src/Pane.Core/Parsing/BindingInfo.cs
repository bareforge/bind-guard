namespace Pane.Parsing;

/// <summary>XAMLから抽出されたバインディング情報</summary>
public record BindingInfo
{
    /// <summary>バインディングパス（例: "IncludeSubfolders"）</summary>
    public required string Path { get; init; }

    /// <summary>コンバーターのStaticResourceキー（例: "BoolToVisibilityConverter"）</summary>
    public string? ConverterKey { get; init; }

    /// <summary>バインディングモード（TwoWay, OneWay等）</summary>
    public string? Mode { get; init; }

    /// <summary>ElementName参照</summary>
    public string? ElementName { get; init; }

    /// <summary>RelativeSource指定</summary>
    public string? RelativeSource { get; init; }

    /// <summary>XAML内での出現位置（デバッグ用）</summary>
    public required string SourceElement { get; init; }

    /// <summary>属性名（Text, ItemsSource, Command等）</summary>
    public required string TargetProperty { get; init; }

    /// <summary>行番号（概算）</summary>
    public int LineNumber { get; init; }

    /// <summary>DataContextバインディングか（RelativeSource/ElementNameなし）</summary>
    public bool IsDataContextBinding => ElementName is null && RelativeSource is null;
}
