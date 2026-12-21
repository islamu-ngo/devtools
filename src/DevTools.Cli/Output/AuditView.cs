using System.Text.Json.Serialization;
using DevTools.Core.Execution;
using DevTools.Execution.Audits;

namespace DevTools.Cli.Output;

internal sealed record AuditView
{
    [JsonIgnore]
    internal ExitCode Exit { get; init; } = ExitCode.Infrastructure;
    public int SchemaVersion => 1;
    public string Purpose => "audit";
    public string Strength => "repository-check";
    public string Authority => Complete ? "local" : "none";
    public required string Outcome { get; init; }
    public required string[] Reasons { get; init; }
    public required string[] NextActions { get; init; }
    public required int OperationsStarted { get; init; }
    public required bool Complete { get; init; }
    public string Settlement => Complete ? "settled" : Run is null ? "not-started" : "unknown";
    public string? Run { get; init; }
    public string? Audit { get; init; }
    public string? Profile { get; init; }
    public string? SelectionRef { get; init; }
    public string? Declarations { get; init; }
    public string? Policy { get; init; }
    public required long ElapsedMilliseconds { get; init; }

    internal static AuditView Project(AuditResult result)
    {
        ExitCode exit = result.Outcome switch
        {
            AuditOutcome.Passed when result.Sealed && result.Started => ExitCode.Success,
            AuditOutcome.Busy => ExitCode.Busy,
            AuditOutcome.Unavailable => ExitCode.Unavailable,
            AuditOutcome.Cancelled => ExitCode.Cancelled,
            AuditOutcome.Unresolved or AuditOutcome.TimedOut or AuditOutcome.InvalidResponse => ExitCode.Incomplete,
            AuditOutcome.Drift => ExitCode.Drift,
            AuditOutcome.CheckerFailed => ExitCode.CheckFailed,
            _ => ExitCode.Infrastructure,
        };
        var row = result.Request?.Plan.Rows[0];
        return new AuditView
        {
            Exit = exit, Outcome = exit == ExitCode.Success ? "success" : result.Sealed ? "failed" : "refused",
            Complete = result.Sealed, OperationsStarted = result.Started ? 1 : 0, Run = result.Run?.Value,
            Audit = row?.Subject.Id, Profile = row?.Profile.Id, SelectionRef = result.Request?.Reference.ToString(),
            Declarations = result.Request?.Generation.Declarations.Hex, Policy = result.Request?.Generation.Policy.Hex,
            ElapsedMilliseconds = result.ElapsedMilliseconds,
            Reasons = exit == ExitCode.Success ? [] : [SafeProjection.Code(result.Outcome)],
            NextActions = exit == ExitCode.Success ? [] : [result.Run is null ? "review-prerequisites" : "inspect-run"],
        };
    }
}
