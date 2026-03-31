namespace BindGuard.Wpf.Runtime;

public class BindingEvaluationResult
{
    public required IReadOnlyList<BindingError> BindingErrors { get; init; }
    public required bool Success { get; init; }
}
