using System.Text.Json;
using DevTools.Core.Evidence;

namespace DevTools.Execution.Evidence;

internal readonly record struct ReportAttempt(AttemptOutcome Outcome, string? ExceptionType)
{
    internal bool SupportsBodyFailure(ExceptionIdentity identity) => !identity.Conflicting && Outcome switch
    {
        // A passing override hides ordinary body failures as well as assertion exceptions.
        AttemptOutcome.Passed => identity.Name is not ("System.OperationCanceledException" or
            "System.Threading.Tasks.TaskCanceledException" or "System.TimeoutException"),
        AttemptOutcome.Error => ExceptionType == ExceptionIdentity.Assertion,
        _ => false,
    };

    // Missing evidence can prevent settlement without contradicting a known observation.
    internal bool ConflictsWith(ReportAttempt terminal) => Outcome != terminal.Outcome ||
        (ExceptionType is not null && terminal.ExceptionType is not null && ExceptionType != terminal.ExceptionType);

    internal static ReportAttempt Create(AttemptOutcome outcome, string? exceptionType, ref CompanionDefect defects)
    {
        if (string.IsNullOrWhiteSpace(exceptionType) && (outcome == AttemptOutcome.Error || exceptionType is not null))
        {
            defects |= CompanionDefect.Record;
            exceptionType = null;
        }
        return new ReportAttempt(outcome, exceptionType);
    }

    // Keep the original position and status even when a diagnostic or duration is malformed.
    internal static ReportAttempt Decode(JsonElement item, ref CompanionDefect defects)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            defects |= CompanionDefect.Record;
            return default;
        }
        AttemptOutcome status = AttemptOutcome.Incomplete;
        bool timed = false;
        string? exceptionType = null;
        foreach (var field in item.EnumerateObject())
        {
            switch (field.Name)
            {
                case "status":
                    status = ReportRow.Parse(field.Value);
                    break;
                case "durationMs":
                    timed = ProducerReport.ValidDuration(field.Value);
                    break;
                case "exceptionType" when field.Value.ValueKind == JsonValueKind.String:
                    exceptionType = field.Value.GetString();
                    break;
                case "exceptionMessage" or "stackTrace" when field.Value.ValueKind == JsonValueKind.String:
                    break;
                default:
                    defects |= CompanionDefect.Record;
                    break;
            }
        }
        if (!timed || status == AttemptOutcome.Incomplete)
        {
            defects |= CompanionDefect.Attempt;
        }
        return Create(status, exceptionType, ref defects);
    }
}
