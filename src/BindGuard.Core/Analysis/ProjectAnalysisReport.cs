namespace BindGuard.Analysis;

public class ProjectAnalysisReport
{
    public IReadOnlyList<AnalysisReport> Reports { get; }
    public IReadOnlyList<string> UnresolvedXamlFiles { get; }
    public IReadOnlyList<string> Warnings { get; }

    public bool HasUnresolved => UnresolvedXamlFiles.Count > 0;
    public bool AllValid => !HasUnresolved && Reports.All(r => r.AllBindingsValid);
    public IEnumerable<AnalysisReport> WithErrors => Reports.Where(r => !r.AllBindingsValid);

    public ProjectAnalysisReport(
        IReadOnlyList<AnalysisReport> reports,
        IReadOnlyList<string> unresolvedXamlFiles,
        IReadOnlyList<string>? warnings = null)
    {
        Reports = reports;
        UnresolvedXamlFiles = unresolvedXamlFiles;
        Warnings = warnings ?? Array.Empty<string>();
    }

    public override string ToString()
    {
        var lines = new List<string>
        {
            $"Project analysis: {Reports.Count} files analyzed, {UnresolvedXamlFiles.Count} unresolved",
        };

        foreach (var report in WithErrors)
            lines.Add($"  {report}");

        if (UnresolvedXamlFiles.Count > 0)
        {
            lines.Add("  Unresolved XAML files:");
            foreach (var f in UnresolvedXamlFiles)
                lines.Add($"    - {f}");
        }

        if (Warnings.Count > 0)
        {
            lines.Add("  Warnings:");
            foreach (var w in Warnings)
                lines.Add($"    - {w}");
        }

        return string.Join(Environment.NewLine, lines);
    }
}
