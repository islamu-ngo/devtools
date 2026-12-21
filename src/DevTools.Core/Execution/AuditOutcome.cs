namespace DevTools.Core.Execution;

public enum AuditOutcome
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
    Passed,
}
