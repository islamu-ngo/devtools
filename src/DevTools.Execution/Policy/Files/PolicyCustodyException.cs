namespace DevTools.Execution.Policy.Files;

/// <summary>Identifies the failed custody check without exposing paths, user IDs or record contents.</summary>
public sealed class PolicyCustodyException(CustodyIssue issue) : UnauthorizedAccessException("Policy custody is not established.")
{
    public CustodyIssue Issue { get; } = issue;
}
