using DevTools.Core.Evidence;

namespace DevTools.Core.Execution;

/// <summary>Exit, EOF on each pipe and containment are separate observations.</summary>
public sealed record Settlement
{
    public int? ExitCode { get; init; }
    public bool Signaled { get; init; }
    public bool StandardOutputClosed { get; init; }
    public bool StandardErrorClosed { get; init; }
    public bool Contained { get; init; }
    public CheckerReply Reply { get; init; }
    public EvidenceDecision Assertions { get; init; }

    public bool Drained => ExitCode.HasValue && StandardOutputClosed && StandardErrorClosed;
    public bool Settled => Drained && Contained;

    /// <summary>A journal decision requires settled custody, even when the original test already failed.</summary>
    public ExecutionOutcome Decide(ExecutionCompletion completion) =>
        Settled ? ObservedOutcome(completion) : ExecutionOutcome.Unresolved;

    /// <summary>Report an established failure without treating incomplete containment as a settled operation.</summary>
    public ExecutionOutcome ObservedOutcome(ExecutionCompletion completion)
    {
        if (!Drained || !Enum.IsDefined(Reply) || !Enum.IsDefined(completion) || !Enum.IsDefined(Assertions) ||
            (Signaled && ExitCode == 0))
        {
            return ExecutionOutcome.Unresolved;
        }

        if (Assertions == EvidenceDecision.OriginalFailure && OutputBinding.IsValid)
        {
            return ExecutionOutcome.AssertionFailed;
        }
        if (!Contained)
        {
            return ExecutionOutcome.Unresolved;
        }
        return completion switch
        {
            ExecutionCompletion.CallerCancelled => ExecutionOutcome.Cancelled,
            ExecutionCompletion.DeadlineExpired => ExecutionOutcome.TimedOut,
            ExecutionCompletion.ReviewLost => ExecutionOutcome.Drift,
            ExecutionCompletion.ReviewConfirmed when Signaled => ExecutionOutcome.Infrastructure,
            ExecutionCompletion.ReviewConfirmed when ExitCode != 0 =>
                Reply == CheckerReply.Failed ? ExecutionOutcome.CheckerFailed : ExecutionOutcome.Infrastructure,
            ExecutionCompletion.ReviewConfirmed => Reply == CheckerReply.Accepted ? ExecutionOutcome.Passed : ExecutionOutcome.InvalidResponse,
            ExecutionCompletion.BuildInspected when Signaled => ExecutionOutcome.Infrastructure,
            ExecutionCompletion.BuildInspected when ExitCode != 0 => ExecutionOutcome.BuildFailed,
            ExecutionCompletion.BuildInspected => OutputBinding.IsValid ? ExecutionOutcome.Passed : ExecutionOutcome.InvalidOutput,
            ExecutionCompletion.DiscoveryInspected when Signaled => ExecutionOutcome.Infrastructure,
            ExecutionCompletion.DiscoveryInspected => ExitCode == 0 && OutputBinding.IsValid
                ? ExecutionOutcome.Passed : ExecutionOutcome.InvalidResponse,
            ExecutionCompletion.AssertionsInspected => !Signaled && ExitCode == 0 && OutputBinding.IsValid &&
                Assertions == EvidenceDecision.Clean ? ExecutionOutcome.Passed : ExecutionOutcome.InvalidResponse,
            _ => ExecutionOutcome.Unresolved,
        };
    }

    public Identity.Sha256Digest OutputBinding { get; init; }
}
