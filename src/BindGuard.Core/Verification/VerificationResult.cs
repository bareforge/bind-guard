namespace BindGuard.Verification;

public record VerificationResult
{
    public required string PropertyPath { get; init; }
    public required bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
    public string? SourceElement { get; init; }
    public string? TargetProperty { get; init; }
    public int LineNumber { get; init; }

    /// <summary>スキップされた（RelativeSource等で検証不可）</summary>
    public bool IsSkipped { get; init; }
}
