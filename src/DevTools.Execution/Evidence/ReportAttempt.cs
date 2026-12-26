namespace DevTools.Execution.Evidence;

internal sealed record ReportAttempt(string Status, double DurationMs)
{
    public string? ExceptionMessage { get; init; }
    public string? ExceptionType { get; init; }
    public string? StackTrace { get; init; }
}
