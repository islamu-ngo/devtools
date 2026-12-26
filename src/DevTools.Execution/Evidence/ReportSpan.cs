namespace DevTools.Execution.Evidence;

internal sealed record ReportSpan(string TraceId, string SpanId, string SpanType, string Name, string Kind,
    string Source, string Status, double StartTimeMs, double DurationMs)
{
    public string? ParentSpanId { get; init; }
    public ReportTag[]? Tags { get; init; }
    public ReportEvent[]? Events { get; init; }
    public string? StatusMessage { get; init; }

    internal string? OptionalTag(string name) => Tags?.SingleOrDefault(tag => tag.Key == name)?.Value;

    internal string Tag(string name) => OptionalTag(name) is { Length: > 0 } value
        ? value : throw new InvalidDataException("Missing native trace binding.");
}
