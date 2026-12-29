using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Core.Evidence;

namespace DevTools.Execution.Evidence;

// Only identity and freshness are prerequisites for reading independent observations.
internal sealed record ReportRow(string Id, string DisplayName, string MethodName, string ClassName,
    ReportTag[] CustomProperties, DateTimeOffset StartTime, DateTimeOffset EndTime)
{
    public JsonElement Status { get; init; }
    public JsonElement DurationMs { get; init; }
    public JsonElement RetryAttempt { get; init; }
    public JsonElement TraceId { get; init; }
    public JsonElement SpanId { get; init; }
    public JsonElement FilePath { get; init; }
    public JsonElement LineNumber { get; init; }
    public JsonElement EndLineNumber { get; init; }
    public JsonElement SkipReason { get; init; }
    public JsonElement Exception { get; init; }
    public JsonElement AdditionalTraceIds { get; init; }
    public JsonElement Attempts { get; init; }

    internal ObservedRow Decode()
    {
        CompanionDefect defects = CompanionDefect.None;
        AttemptOutcome terminal = Parse(Status);
        int? retries = RetryAttempt.ValueKind switch
        {
            JsonValueKind.Undefined => 0,
            JsonValueKind.Number when RetryAttempt.TryGetInt32(out int count) && count >= 0 => count,
            _ => null,
        };
        if (!ProducerReport.ValidDuration(DurationMs))
        {
            defects |= CompanionDefect.Timing;
        }
        if (!OptionalText(FilePath) || !OptionalText(SkipReason) || !OptionalLine(LineNumber) || !OptionalLine(EndLineNumber) ||
            TraceId.ValueKind != JsonValueKind.String || SpanId.ValueKind != JsonValueKind.String)
        {
            defects |= CompanionDefect.Record;
        }
        bool explicitHistory = Attempts.ValueKind != JsonValueKind.Undefined;
        var history = ImmutableArray.CreateBuilder<ReportAttempt>();
        string? exceptionType = DecodeException(ref defects);
        var result = ReportAttempt.Create(terminal, exceptionType, ref defects);
        // A terminal result supplies an implicit attempt only when there was no retry.
        // Otherwise preserve the terminal status separately, without inventing a position.
        if (!explicitHistory && retries == 0)
        {
            history.Add(result);
        }
        else if (Attempts.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in Attempts.EnumerateArray())
            {
                history.Add(ReportAttempt.Decode(item, ref defects));
            }
        }
        if (terminal == AttemptOutcome.Incomplete || history.Count == 0 || retries != history.Count - 1 ||
            history[^1].ConflictsWith(result) || (explicitHistory && history.Count < 2))
        {
            defects |= CompanionDefect.Attempt;
        }
        ImmutableArray<string?> additional = AdditionalTraceIds.ValueKind == JsonValueKind.Array
            ? [.. AdditionalTraceIds.EnumerateArray().Select(Text)] : [];
        if (AdditionalTraceIds.ValueKind != JsonValueKind.Undefined &&
            (additional.IsEmpty || additional.Any(id => id is null)))
        {
            defects |= CompanionDefect.Record;
        }
        return new ObservedRow(Uid: Id, Method: MethodName, Terminal: result, RetryCount: retries,
            ExplicitHistory: explicitHistory, Attempts: history.ToImmutable(), PrimaryTrace: Text(TraceId),
            PrimarySpan: Text(SpanId), AdditionalTraces: additional,
            HasDiagnostic: Exception.ValueKind != JsonValueKind.Undefined || SkipReason.ValueKind != JsonValueKind.Undefined,
            Defects: defects);
    }

    private static bool OptionalText(JsonElement value) => value.ValueKind is JsonValueKind.Undefined or JsonValueKind.String;
    private static bool OptionalLine(JsonElement value) => value.ValueKind == JsonValueKind.Undefined ||
        (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _));

    private string? DecodeException(ref CompanionDefect defects)
    {
        if (Exception.ValueKind == JsonValueKind.Undefined)
        {
            return null;
        }
        if (Exception.ValueKind != JsonValueKind.Object)
        {
            defects |= CompanionDefect.Record;
            return null;
        }
        string? type = null;
        foreach (var field in Exception.EnumerateObject())
        {
            if (field.Name is not ("type" or "message" or "stackTrace") || field.Value.ValueKind != JsonValueKind.String)
            {
                defects |= CompanionDefect.Record;
            }
            else if (field.Name == "type")
            {
                type = field.Value.GetString();
            }
        }
        if (type is null)
        {
            defects |= CompanionDefect.Record;
        }
        return type;
    }

    private static string? Text(JsonElement value) => value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    internal static AttemptOutcome Parse(JsonElement status) => Text(status) switch
    {
        "passed" => AttemptOutcome.Passed,
        "failed" => AttemptOutcome.Failed,
        "skipped" => AttemptOutcome.Skipped,
        "cancelled" => AttemptOutcome.Cancelled,
        "error" => AttemptOutcome.Error,
        _ => AttemptOutcome.Incomplete,
    };
}
