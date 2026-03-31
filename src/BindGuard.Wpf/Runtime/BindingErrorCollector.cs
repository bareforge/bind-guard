using System.Diagnostics;

namespace BindGuard.Wpf.Runtime;

public class BindingErrorCollector : TraceListener
{
    private readonly List<BindingError> _errors = new();
    private SourceLevels _originalLevel;

    public void Start()
    {
        _originalLevel = PresentationTraceSources.DataBindingSource.Switch.Level;
        PresentationTraceSources.DataBindingSource.Listeners.Add(this);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.All;
    }

    public void Stop()
    {
        PresentationTraceSources.DataBindingSource.Listeners.Remove(this);
        PresentationTraceSources.DataBindingSource.Switch.Level = _originalLevel;
    }

    public override void Write(string? message) { }

    public override void WriteLine(string? message)
    {
        if (message is not null)
            _errors.Add(BindingError.Parse(message));
    }

    public override void TraceEvent(TraceEventCache? eventCache, string source,
        TraceEventType eventType, int id, string? message)
    {
        if (message is not null && eventType is TraceEventType.Error or TraceEventType.Warning or TraceEventType.Critical)
            _errors.Add(BindingError.Parse(message));
    }

    public override void TraceEvent(TraceEventCache? eventCache, string source,
        TraceEventType eventType, int id, string? format, params object?[]? args)
    {
        if (format is not null && eventType is TraceEventType.Error or TraceEventType.Warning or TraceEventType.Critical)
        {
            var message = args is not null ? string.Format(format, args) : format;
            _errors.Add(BindingError.Parse(message));
        }
    }

    public override void TraceData(TraceEventCache? eventCache, string source,
        TraceEventType eventType, int id, object? data)
    {
        if (data is not null && eventType is TraceEventType.Error or TraceEventType.Warning or TraceEventType.Critical)
            _errors.Add(BindingError.Parse(data.ToString()!));
    }

    public void AddError(BindingError error) => _errors.Add(error);
    public IReadOnlyList<BindingError> Errors => _errors.AsReadOnly();
    public void Clear() => _errors.Clear();
}
