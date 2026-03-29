using Pane.Analysis;

namespace Pane;

public class PaneVerificationException : Exception
{
    public AnalysisReport Report { get; }

    public PaneVerificationException(AnalysisReport report)
        : base($"XAML binding verification failed: {report.Errors.Count()} error(s)\n{report}")
    {
        Report = report;
    }

    public PaneVerificationException(string message, AnalysisReport report)
        : base(message)
    {
        Report = report;
    }
}
