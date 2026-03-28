namespace Pane.Generator;

public class Options
{
    /// <summary>プロジェクトディレクトリまたは.csprojパス</summary>
    public required string ProjectPath { get; init; }

    /// <summary>テストファイル出力先ディレクトリ</summary>
    public required string OutputDirectory { get; init; }

    /// <summary>VM型を含むアセンブリパス（複数可）</summary>
    public List<string> AssemblyPaths { get; init; } = new();

    /// <summary>テスト名前空間（省略時はプロジェクト名.Tests.Generated）</summary>
    public string? TestNamespace { get; init; }

    /// <summary>既存ファイルを上書きするか</summary>
    public bool Overwrite { get; init; } = false;
}
