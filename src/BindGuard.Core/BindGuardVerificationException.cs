using BindGuard.Analysis;

namespace BindGuard;

public class BindGuardVerificationException : Exception
{
    public AnalysisReport Report { get; }

    public BindGuardVerificationException(AnalysisReport report)
        : base($"XAML binding verification failed: {report.Errors.Count()} error(s)\n{report}")
    {
        Report = report;
    }

    public BindGuardVerificationException(string message, AnalysisReport report)
        : base(message)
    {
        Report = report;
    }
}
