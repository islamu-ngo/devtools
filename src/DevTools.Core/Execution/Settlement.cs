namespace DevTools.Core.Execution;

/// <summary>Exit, EOF on each pipe and containment are separate observations.</summary>
public sealed record Settlement
{
    public int? ExitCode { get; init; }
    public bool Signaled { get; init; }
    public bool StandardOutputClosed { get; init; }
    public bool StandardErrorClosed { get; init; }
    public bool Contained { get; init; }
    public bool AcceptedReply { get; init; }
    public bool FailedReply { get; init; }

    public bool Settled => ExitCode.HasValue && StandardOutputClosed && StandardErrorClosed && Contained;

    public AuditOutcome Decide(AuditCompletion completion)
    {
        if (!Settled || (AcceptedReply && FailedReply) || (Signaled && ExitCode == 0))
        {
            return AuditOutcome.Unresolved;
        }

        return completion switch
        {
            AuditCompletion.CallerCancelled => AuditOutcome.Cancelled,
            AuditCompletion.DeadlineExpired => AuditOutcome.TimedOut,
            AuditCompletion.ReviewLost => AuditOutcome.Drift,
            AuditCompletion.ReviewConfirmed when Signaled => AuditOutcome.Infrastructure,
            AuditCompletion.ReviewConfirmed when ExitCode != 0 =>
                FailedReply ? AuditOutcome.CheckerFailed : AuditOutcome.Infrastructure,
            AuditCompletion.ReviewConfirmed => AcceptedReply ? AuditOutcome.Passed : AuditOutcome.InvalidResponse,
            _ => AuditOutcome.Unresolved,
        };
    }
}
