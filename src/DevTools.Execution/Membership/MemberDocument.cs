namespace DevTools.Execution.Membership;

internal sealed record MemberDocument(
    string Project, string Framework, string Profile, string Claim, string Scenario, string Occurrence,
    string Namespace, string Type, string Method, bool Secondary);
