using System.Text.Json.Serialization;
using DevTools.Core.Execution;
using DevTools.Core.Catalog;
using DevTools.Execution.Operations;

namespace DevTools.Cli.Output;

internal sealed record ExecutionView
{
    [JsonIgnore]
    internal ExitCode Exit { get; init; } = ExitCode.Infrastructure;
    public int SchemaVersion => 1;
    public required string Purpose { get; init; }
    public string Strength => Purpose == "audit" ? "repository-check" : "build-only";
    public string Authority => Complete ? "local" : "none";
    public required string Outcome { get; init; }
    public required string[] Reasons { get; init; }
    public required string[] NextActions { get; init; }
    public required int OperationsStarted { get; init; }
    public required bool Complete { get; init; }
    public string Settlement => Complete ? "settled" : Run is null ? "not-started" : "unknown";
    public string? Run { get; init; }
    public string? Audit { get; init; }
    public string? Project { get; init; }
    public string? Solution { get; init; }
    public string? Framework { get; init; }
    public string? Runtime { get; init; }
    public string? Sdk { get; init; }
    public string? OutputDigest { get; init; }
    public string? Profile { get; init; }
    public string? SelectionRef { get; init; }
    public string? Declarations { get; init; }
    public string? Policy { get; init; }
    public required long ElapsedMilliseconds { get; init; }

    internal static ExecutionView From(ExecutionResult result, OperationKey operation)
    {
        ExitCode exit = result.Outcome switch
        {
            ExecutionOutcome.Passed when result.Sealed && result.Started => ExitCode.Success,
            ExecutionOutcome.Busy => ExitCode.Busy,
            ExecutionOutcome.Unavailable => ExitCode.Unavailable,
            ExecutionOutcome.Cancelled => ExitCode.Cancelled,
            ExecutionOutcome.Unresolved or ExecutionOutcome.TimedOut or ExecutionOutcome.InvalidResponse or
                ExecutionOutcome.InvalidOutput => ExitCode.Incomplete,
            ExecutionOutcome.Drift => ExitCode.Drift,
            ExecutionOutcome.CheckerFailed => ExitCode.CheckFailed,
            ExecutionOutcome.BuildFailed => ExitCode.BuildFailed,
            _ => ExitCode.Infrastructure,
        };
        var row = result.Request?.Plan.Rows[0];
        return new ExecutionView
        {
            Purpose = SafeProjection.Code(operation), Exit = exit,
            Outcome = exit == ExitCode.Success ? operation == OperationKey.Build ? "built" : "success"
                : result.Sealed ? "failed" : "refused",
            Complete = result.Sealed, OperationsStarted = result.Started ? 1 : 0, Run = result.Run?.Value,
            Audit = operation == OperationKey.Audit ? row?.Subject.Id : null,
            Project = row?.Project?.Id, Solution = row?.Solution?.Id, Framework = row?.Framework?.Id,
            Runtime = row?.Runtime?.Id, Sdk = result.Sdk?.ToString(),
            OutputDigest = result.Output.IsValid ? result.Output.Hex : null,
            Profile = row?.Profile.Id, SelectionRef = result.Request?.Reference.ToString(),
            Declarations = result.Request?.Generation.Declarations.Hex, Policy = result.Request?.Generation.Policy.Hex,
            ElapsedMilliseconds = result.ElapsedMilliseconds,
            Reasons = exit == ExitCode.Success ? [] : [SafeProjection.Code(result.Outcome)],
            NextActions = exit == ExitCode.Success ? [] : [result.Run is null ? "review-prerequisites" : "inspect-run"],
        };
    }
}
