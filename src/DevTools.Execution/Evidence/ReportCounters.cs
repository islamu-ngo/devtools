namespace DevTools.Execution.Evidence;

internal sealed record ReportCounters(int Total, int Passed, int Failed, int Skipped, int Cancelled, int TimedOut, int Flaky)
{
    internal bool Matches(IEnumerable<ReportRow> rows)
    {
        int passed = 0, failed = 0, skipped = 0, cancelled = 0, flaky = 0;
        foreach (ReportRow row in rows)
        {
            switch (row.Status)
            {
                case "passed": passed++; break;
                case "failed" or "error": failed++; break;
                case "skipped": skipped++; break;
                case "cancelled": cancelled++; break;
                default: return false;
            }
            if (row.RetryAttempt > 0 && row.Status == "passed")
            {
                flaky++;
            }
        }
        return Total > 0 && Total == passed + failed + skipped + cancelled && TimedOut == 0 &&
            Passed == passed && Failed == failed && Skipped == skipped && Cancelled == cancelled && Flaky == flaky;
    }
}
