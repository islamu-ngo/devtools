namespace DevTools.Core.Execution;

/// <summary>Owner observation at settlement, independent of the checker's reply.</summary>
public enum AuditCompletion
{
    ReviewConfirmed = 1,
    ReviewLost,
    CallerCancelled,
    DeadlineExpired,
}
