using System.Collections.Immutable;
using DevTools.Core.Evidence;

namespace DevTools.Execution.Evidence;

internal sealed record ObservedRow(string Uid, string Method, ReportAttempt Terminal, int? RetryCount,
    bool ExplicitHistory, ImmutableArray<ReportAttempt> Attempts, string? PrimaryTrace, string? PrimarySpan,
    ImmutableArray<string?> AdditionalTraces, bool HasDiagnostic, CompanionDefect Defects)
{
    internal enum HistoryKind { Single, Conflicting, Retried }

    internal bool HasImplicitAttempt => !ExplicitHistory && !Attempts.IsEmpty;

    // A hole preserves an index, not an observation. A lone contradictory slot
    // cannot establish either a retry or the terminal result.
    internal HistoryKind ClassifyHistory()
    {
        if (RetryCount > 0)
        {
            return HistoryKind.Retried;
        }
        ReportAttempt? observed = null;
        foreach (var attempt in Attempts)
        {
            if (attempt.Outcome == AttemptOutcome.Incomplete)
            {
                continue;
            }
            if (observed.HasValue)
            {
                return HistoryKind.Retried;
            }
            observed = attempt;
        }
        return observed is { } only && only.ConflictsWith(Terminal) ? HistoryKind.Conflicting : HistoryKind.Single;
    }

    // Even slots with unreadable status constrain a single result's exception identity.
    internal ExceptionIdentity SingleException()
    {
        var identity = new ExceptionIdentity(Terminal.ExceptionType);
        foreach (var slot in Attempts)
        {
            identity = identity.Include(slot.ExceptionType);
        }
        return identity;
    }

    // A position needs corroboration: a linked case and a status, or either one at
    // the declared retry index. Padding and a damaged count alone are not attempts.
    internal int? FinalPosition(IEnumerable<int?> linkedPositions)
    {
        int? last = RetryCount is int count && HasStatus(count) ? count : null;
        foreach (var position in linkedPositions)
        {
            if (position is int index && (last is null || index > last) && (index == RetryCount || HasStatus(index)))
            {
                last = index;
            }
        }
        return last;

        bool HasStatus(int index) => index < Attempts.Length && Attempts[index].Outcome != AttemptOutcome.Incomplete;
    }
}
