namespace DevTools.Core.Execution;

public enum ExecutionOutcome
{
    Unavailable = 1,
    Busy,
    Unresolved,
    Cancelled,
    TimedOut,
    CheckerFailed,
    InvalidResponse,
    Drift,
    Infrastructure,
    BuildFailed,
    InvalidOutput,
    InvalidSelection,
    AssertionFailed,
    Passed,
}
