using System.Diagnostics;
using System.Text.RegularExpressions;

namespace BindGuard.Wpf.Runtime;

public partial record BindingError
{
    public required string RawMessage { get; init; }
    public string? PropertyPath { get; init; }
    public string? SourceType { get; init; }
    public TraceEventType Severity { get; init; }

    [GeneratedRegex(@"'(\w+)' property not found on.*?'(\w+)'")]
    private static partial Regex PropertyNotFoundRegex();

    public static BindingError Parse(string message)
    {
        var match = PropertyNotFoundRegex().Match(message);
        if (match.Success)
        {
            return new BindingError
            {
                RawMessage = message,
                PropertyPath = match.Groups[1].Value,
                SourceType = match.Groups[2].Value,
                Severity = TraceEventType.Error,
            };
        }

        return new BindingError
        {
            RawMessage = message,
            Severity = TraceEventType.Error,
        };
    }
}
