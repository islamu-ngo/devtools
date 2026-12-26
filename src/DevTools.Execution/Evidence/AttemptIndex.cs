using System.Globalization;
using System.Text.Json;
using DevTools.Core.Evidence;

namespace DevTools.Execution.Evidence;

/// <summary>Pair bodies to case spans, not display names or serialization order.</summary>
internal sealed class AttemptIndex
{
    private readonly Dictionary<string, ReportSpan> _cases = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ReportSpan> _bodies = new(StringComparer.Ordinal);
    private readonly string _session;
    private readonly string _assembly;
    private readonly bool _otherFailure;

    internal AttemptIndex(ProducerReport report, IEnumerable<string> requested)
    {
        _assembly = report.AssemblyName;
        ReportSpan session = report.Spans.Single(span => span.SpanType == "test session");
        _session = session.Tag("tunit.session.id");
        if (!Guid.TryParseExact(_session, "D", out Guid sessionId) || sessionId == Guid.Empty ||
            session.Tag("tunit.filter") != string.Join(',', requested))
        {
            throw new InvalidDataException("Unexpected test session or filter.");
        }
        var addresses = new HashSet<(string Trace, string Span)>();
        foreach (ReportSpan span in report.Spans)
        {
            if (!addresses.Add((span.TraceId, span.SpanId)) || span.TraceId.Length != 32 || span.SpanId.Length != 16 ||
                !span.TraceId.All(char.IsAsciiHexDigitLower) || !span.SpanId.All(char.IsAsciiHexDigitLower))
            {
                throw new InvalidDataException("Duplicate or invalid trace identity.");
            }
            switch (span.SpanType)
            {
                case "test case": _cases.Add(span.TraceId, span); break;
                case "test body": _bodies.Add(span.TraceId, span); break;
                default: _otherFailure |= span.Status != "Unset" || span.Events is not null; break;
            }
        }
    }

    internal bool Complete => !_otherFailure && _cases.Count == 0 && _bodies.Count == 0;

    internal OccurrenceHistory Consume(ReportRow row)
    {
        AttemptOutcome terminal = ReportRow.Parse(row.Status);
        AttemptOutcome[] attempts = row.Attempts is null
            ? [terminal] : [.. row.Attempts.Select(item => ReportRow.Parse(item.Status))];
        bool complete = row.RetryAttempt == attempts.Length - 1 && attempts.Length > 0 && attempts[^1] == terminal &&
            row.Exception.ValueKind == JsonValueKind.Undefined && row.SkipReason is null && row.DurationMs >= 0 &&
            (row.Attempts is null || row.Attempts.Length > 1);
        if (row.TraceId is null || row.SpanId is null)
        {
            return new OccurrenceHistory([.. attempts], terminal, row.RetryAttempt, BodyFailed: false, TraceComplete: false);
        }
        string[] traces = [row.TraceId, .. row.AdditionalTraceIds ?? []];
        complete &= traces.Length == attempts.Length && (row.AdditionalTraceIds is null || row.AdditionalTraceIds.Length != 0);
        bool failed = false;
        var indices = new HashSet<int>();
        foreach (string trace in traces)
        {
            if (!_cases.Remove(trace, out var test) || !_bodies.Remove(trace, out var body) ||
                body.ParentSpanId != test.SpanId || (trace == row.TraceId && test.SpanId != row.SpanId) ||
                test.Tag("tunit.test.node_uid") != row.Id || test.Tag("tunit.test.method") != row.MethodName ||
                test.Tag("tunit.assembly.name") != _assembly || test.Tag("tunit.session.id") != _session ||
                !TryIndex(test, attempts.Length, out int index) ||
                index >= attempts.Length || !indices.Add(index))
            {
                complete = false;
                continue;
            }
            if (body.Status == "Error" && body.Events?.Any(item => item.Name == "exception") == true &&
                terminal is not (AttemptOutcome.Cancelled or AttemptOutcome.Skipped))
            {
                failed |= terminal != AttemptOutcome.Error || (row.Exception.ValueKind == JsonValueKind.Object &&
                    row.Exception.TryGetProperty("type", out JsonElement type) &&
                    type.GetString() == "TUnit.Assertions.Exceptions.AssertionException");
            }
            complete &= body.Status == "Unset" && body.Events is null && test.Status == "Unset" &&
                test.Events is null && test.Tag("test.case.result.status") == "pass" && attempts[index] == AttemptOutcome.Passed;
        }
        return new OccurrenceHistory(Attempts: [.. attempts], Terminal: terminal, RetryCount: row.RetryAttempt,
            BodyFailed: failed, TraceComplete: complete);
    }

    private static bool TryIndex(ReportSpan test, int attempts, out int index)
    {
        // This producer omits retry metadata on methods without a retry policy.
        index = 0;
        string? value = test.OptionalTag("tunit.test.retry_attempt");
        return value is null ? attempts == 1
            : int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out index);
    }
}
