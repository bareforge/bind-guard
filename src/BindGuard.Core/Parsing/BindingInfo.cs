namespace BindGuard.Parsing;

/// <summary>RelativeSource の詳細情報</summary>
public record RelativeSourceInfo
{
    public string? AncestorType { get; init; }
    public int AncestorLevel { get; init; } = 1;
    public string? Mode { get; init; }
}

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

    /// <summary>RelativeSource指定（生文字列）</summary>
    public string? RelativeSource { get; init; }

    /// <summary>RelativeSource のパース済み情報</summary>
    public RelativeSourceInfo? RelativeSourceDetail { get; init; }

    /// <summary>TemplateBinding か</summary>
    public bool IsTemplateBinding { get; init; }

    /// <summary>XAML内での出現位置（デバッグ用）</summary>
    public required string SourceElement { get; init; }

    /// <summary>属性名（Text, ItemsSource, Command等）</summary>
    public required string TargetProperty { get; init; }

    /// <summary>行番号（概算）</summary>
    public int LineNumber { get; init; }

    /// <summary>DataTemplate/Setter/GridViewColumn等、DataContextがルートVMではない文脈内のバインディングか</summary>
    public bool IsInsideNonVmContext { get; init; }

    /// <summary>DataContextバインディングか（RelativeSource/ElementName/TemplateBindingなし）</summary>
    public bool IsDataContextBinding =>
        ElementName is null && RelativeSource is null && !IsTemplateBinding;

    /// <summary>ルートVMに対する検証対象か（DataContextバインディングかつ非VM文脈の外）</summary>
    public bool IsRootVmValidationTarget =>
        IsDataContextBinding && !IsInsideNonVmContext;

    /// <summary>祖先のDataContextへのバインディングか（RelativeSource AncestorType + DataContext.* パス）</summary>
    public bool IsAncestorDataContextBinding =>
        RelativeSourceDetail?.AncestorType is not null
        && Path.StartsWith("DataContext.", StringComparison.Ordinal);
}
