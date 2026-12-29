using System.Text.Json.Serialization;
using DevTools.Core.Execution;
using DevTools.Core.Catalog;
using DevTools.Execution.Operations;
using DevTools.Execution.Membership;

namespace DevTools.Cli.Output;

internal sealed record ExecutionView
{
    [JsonIgnore]
    internal ExitCode Exit { get; init; } = ExitCode.Infrastructure;
    public int SchemaVersion => 1;
    public required string Purpose { get; init; }
    public string Strength => Purpose switch
    {
        "audit" => "repository-check",
        "build" => "build-only",
        "compare-membership" => "comparison-only",
        "test" => "suite-only",
        "verify" => "verified",
        _ => throw new InvalidOperationException(),
    };
    public string Authority => Complete ? "local" : "none";
    internal int DiscoveriesCompleted { get; init; }
    public required string Outcome { get; init; }
    public required string[] Reasons { get; init; }
    public required string[] NextActions { get; init; }
    public required int OperationsStarted { get; init; }
    public required bool Complete { get; init; }
    public string Settlement => Settled ? "settled" : Run is null && OperationsStarted == 0 ? "not-started" : "unknown";
    internal bool Settled { get; init; }
    public string? Run { get; init; }
    public string? Audit { get; init; }
    public string? Suite { get; init; }
    public string? Scope { get; init; }
    public string? BlockedConfiguration { get; init; }
    public string[]? Exclusions { get; init; }
    public string[]? RequiredRows { get; init; }
    public int? AssertionBatches { get; init; }
    public int? RequiredObservations { get; init; }
    public int? PassedObservations { get; init; }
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
    public string? ProposalDigest { get; init; }
    public int? Added { get; init; }
    public int? Removed { get; init; }
    public bool? ObligationsMatch { get; init; }
    public bool? LocalMatches { get; init; }
    public required long ElapsedMilliseconds { get; init; }

    internal static ExecutionView Comparison(ExecutionResult result)
    {
        ComparisonSummary? summary = result.Sealed ? result.Comparison : null;
        ComparisonState state = summary?.State ?? ComparisonState.Unavailable;
        return new ExecutionView
        {
            Purpose = "compare-membership", Exit = ProcessExit(result), Outcome = SafeProjection.Code(state),
            Complete = state is ComparisonState.Unchanged or ComparisonState.Changed,
            Settled = result.Sealed, OperationsStarted = result.OperationsStarted, Run = result.Run?.Value,
            ProposalDigest = summary?.Proposal.Hex, Added = summary?.Added, Removed = summary?.Removed,
            ObligationsMatch = summary?.ObligationsMatch, LocalMatches = summary?.LocalMatches,
            Declarations = result.Request?.Generation.Declarations.Hex, Policy = result.Request?.Generation.Policy.Hex,
            ElapsedMilliseconds = result.ElapsedMilliseconds,
            Reasons = state switch
            {
                ComparisonState.Unchanged => [],
                ComparisonState.Initial => ["no-trusted-base"],
                _ => [SafeProjection.Code(result.Outcome)],
            },
            NextActions = summary is null ? ["review-prerequisites"] : ["review-proposal"],
        };
    }

    private static ExitCode ProcessExit(ExecutionResult result) => result.Outcome switch
        {
            ExecutionOutcome.Passed when result.Sealed && result.Started => ExitCode.Success,
            ExecutionOutcome.Busy => ExitCode.Busy,
            ExecutionOutcome.Unavailable => ExitCode.Unavailable,
            ExecutionOutcome.Cancelled => ExitCode.Cancelled,
            ExecutionOutcome.Unresolved or ExecutionOutcome.TimedOut or ExecutionOutcome.InvalidResponse or
                ExecutionOutcome.InvalidOutput => ExitCode.Incomplete,
            ExecutionOutcome.Drift => ExitCode.Drift,
            ExecutionOutcome.CheckerFailed or ExecutionOutcome.AssertionFailed => ExitCode.CheckFailed,
            ExecutionOutcome.BuildFailed => ExitCode.BuildFailed,
            _ => ExitCode.Infrastructure,
        };

    internal static ExecutionView From(ExecutionResult result, OperationKey operation)
    {
        ExitCode exit = ProcessExit(result);
        if (operation is OperationKey.Test or OperationKey.Verify)
        {
            return AssertionResult(result, operation, exit);
        }
        var row = result.Request?.Plan.Rows[0];
        return new ExecutionView
        {
            Purpose = SafeProjection.Code(operation), Exit = exit,
            Outcome = exit == ExitCode.Success ? operation == OperationKey.Build ? "built" : "success"
                : result.Sealed ? "failed" : "refused",
            Complete = result.Sealed, Settled = result.Sealed, OperationsStarted = result.OperationsStarted, Run = result.Run?.Value,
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

    private static ExecutionView AssertionResult(ExecutionResult result, OperationKey operation, ExitCode exit)
    {
        var request = result.Request?.Plan.Selected.Operation == operation ? result.Request : null;
        var plan = request?.Plan;
        bool verification = operation == OperationKey.Verify;
        bool passed = result.Sealed && result.Started && result.Outcome == ExecutionOutcome.Passed && result.AssertionBatches > 0 &&
            result.AssertionBatches == plan?.Owners.Length && result.PassedObservations == plan.Observations.Length &&
            result.OperationsStarted == plan.Owners.Length * 3 && result.Requirements is not null;
        bool failed = result.Outcome == ExecutionOutcome.AssertionFailed;
        return new ExecutionView
        {
            Purpose = SafeProjection.Code(operation), Profile = plan?.Selected.Profile.Id,
            DiscoveriesCompleted = result.DiscoveriesCompleted,
            Suite = verification ? null : plan?.Selected.Subject.Id,
            Scope = verification ? plan?.Selected.Subject.Id : null,
            RequiredRows = verification && plan is not null ? [.. plan.Rows.Select(row => row.Key.Value)] : null,
            Exclusions = verification && plan is not null && result.Requirements is { } requirements
                ? SafeProjection.Exclusions(plan, requirements) : null,
            Exit = !passed && exit == ExitCode.Success ? ExitCode.Incomplete : exit,
            Outcome = passed ? "passed" : failed ? "failed" : "incomplete",
            Complete = passed, Settled = result.Sealed, OperationsStarted = result.OperationsStarted,
            Run = result.Run?.Value, SelectionRef = request?.Reference.ToString(),
            Declarations = request?.Generation.Declarations.Hex, Policy = request?.Generation.Policy.Hex,
            AssertionBatches = result.AssertionBatches, RequiredObservations = plan?.Observations.Length,
            PassedObservations = result.PassedObservations, ElapsedMilliseconds = result.ElapsedMilliseconds,
            BlockedConfiguration = result.Blocked?.Configuration?.Value,
            Reasons = passed ? [] : [result.Blocked is { } blocked ? SafeProjection.Code(blocked.Reason) : SafeProjection.Code(result.Outcome)],
            NextActions = passed ? [] : [result.Blocked is not null ? "review-policy" : result.Run is null ? "review-prerequisites" : "inspect-run"],
        };
    }
}
