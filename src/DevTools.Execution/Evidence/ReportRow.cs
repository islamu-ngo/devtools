using System.Text.Json;
using DevTools.Core.Evidence;

namespace DevTools.Execution.Evidence;

internal sealed record ReportRow(string Id, string DisplayName, string MethodName, string ClassName, string Status,
    ReportTag[] CustomProperties, double DurationMs, DateTimeOffset StartTime, DateTimeOffset EndTime)
{
    public string? TraceId { get; init; }
    public string? SpanId { get; init; }
    public string? FilePath { get; init; }
    public int? LineNumber { get; init; }
    public int? EndLineNumber { get; init; }
    public string? SkipReason { get; init; }
    public JsonElement Exception { get; init; }
    public string[]? AdditionalTraceIds { get; init; }
    public ReportAttempt[]? Attempts { get; init; }
    public int RetryAttempt { get; init; }

    internal static AttemptOutcome Parse(string status) => status switch
    {
        "passed" => AttemptOutcome.Passed,
        "failed" => AttemptOutcome.Failed,
        "skipped" => AttemptOutcome.Skipped,
        "cancelled" => AttemptOutcome.Cancelled,
        "error" => AttemptOutcome.Error,
        _ => throw new InvalidDataException("Unknown native result."),
    };
}
