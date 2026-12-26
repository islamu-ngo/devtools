namespace DevTools.Core.Execution;

/// <summary>Owner observation at settlement, independent of the checker's reply.</summary>
public enum ExecutionCompletion
{
    ReviewConfirmed = 1,
    ReviewLost,
    CallerCancelled,
    DeadlineExpired,
    BuildInspected,
    DiscoveryInspected,
    AssertionsInspected,
}
