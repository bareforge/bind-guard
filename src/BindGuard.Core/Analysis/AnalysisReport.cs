using BindGuard.Parsing;
using BindGuard.Verification;

namespace BindGuard.Analysis;

public class AnalysisReport
{
    public string XamlFilePath { get; }
    public Type ViewModelType { get; }
    public IReadOnlyList<BindingInfo> Bindings { get; }
    public IReadOnlyList<VerificationResult> Results { get; }

    public bool AllBindingsValid => Results.All(r => r.IsValid || r.IsSkipped);
    public IEnumerable<VerificationResult> Errors => Results.Where(r => !r.IsValid && !r.IsSkipped);
    public IEnumerable<VerificationResult> Skipped => Results.Where(r => r.IsSkipped);

    public AnalysisReport(
        string xamlFilePath,
        Type viewModelType,
        IReadOnlyList<BindingInfo> bindings,
        IReadOnlyList<VerificationResult> results)
    {
        XamlFilePath = xamlFilePath;
        ViewModelType = viewModelType;
        Bindings = bindings;
        Results = results;
    }

    public override string ToString()
    {
        var errors = Errors.ToList();
        var skippedCount = Skipped.Count();
        if (errors.Count == 0)
        {
            var verified = Results.Count - skippedCount;
            return skippedCount > 0
                ? $"{verified} binding(s) verified, {skippedCount} skipped for {ViewModelType.Name}"
                : $"All {Results.Count} binding(s) verified for {ViewModelType.Name}";
        }

        var lines = new List<string>
        {
            $"XAML binding verification failed for {ViewModelType.Name}:",
        };
        foreach (var error in errors)
        {
            lines.Add($"  Line {error.LineNumber}: {error.SourceElement}.{error.TargetProperty} — {error.ErrorMessage}");
        }
        return string.Join(Environment.NewLine, lines);
    }
}
