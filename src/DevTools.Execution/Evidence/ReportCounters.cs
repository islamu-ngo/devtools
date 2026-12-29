using DevTools.Core.Evidence;

namespace DevTools.Execution.Evidence;

internal sealed record ReportCounters(int Total, int Passed, int Failed, int Skipped, int Cancelled, int TimedOut, int Flaky)
{
    // Counters can disqualify a publication, but they never identify a test or its original attempt.
    internal bool Matches(IEnumerable<ObservedRow> rows)
    {
        int passed = 0, failed = 0, skipped = 0, cancelled = 0, flaky = 0;
        foreach (ObservedRow row in rows)
        {
            switch (row.Terminal.Outcome)
            {
                case AttemptOutcome.Passed:
                    passed++;
                    if (row.RetryCount > 0)
                    {
                        flaky++;
                    }
                    break;
                case AttemptOutcome.Failed or AttemptOutcome.Error: failed++; break;
                case AttemptOutcome.Skipped: skipped++; break;
                case AttemptOutcome.Cancelled: cancelled++; break;
                default: return false;
            }
        }
        return Total > 0 && Total == passed + failed + skipped + cancelled && TimedOut == 0 &&
            Passed == passed && Failed == failed && Skipped == skipped && Cancelled == cancelled && Flaky == flaky;
    }
}
