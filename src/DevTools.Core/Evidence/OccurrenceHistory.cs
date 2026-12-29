using System.Collections.Immutable;

namespace DevTools.Core.Evidence;

/// <summary>Terminal presentation cannot erase a failed attempt or an independently observed body failure.</summary>
public sealed record OccurrenceHistory(ImmutableArray<AttemptOutcome> Attempts, AttemptOutcome Terminal,
    int? RetryCount, bool BodyFailed, bool TraceComplete)
{
    public EvidenceDecision Decision
    {
        get
        {
            if (BodyFailed || Terminal == AttemptOutcome.Failed || (!Attempts.IsDefaultOrEmpty && Attempts.Contains(AttemptOutcome.Failed)))
            {
                return EvidenceDecision.OriginalFailure;
            }
            return TraceComplete && RetryCount == 0 && Terminal == AttemptOutcome.Passed &&
                !Attempts.IsDefaultOrEmpty && Attempts is [AttemptOutcome.Passed]
                ? EvidenceDecision.Clean : EvidenceDecision.Incomplete;
        }
    }
}
