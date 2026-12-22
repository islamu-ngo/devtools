namespace DevTools.Execution.Membership;

internal sealed record MembershipDelta(
    int SchemaVersion, string State, string Proposal, string? Reference, string? Local,
    bool ObligationsMatch, bool LocalMatches, MemberDocument[] Added, MemberDocument[] Removed,
    ProjectedClaim[] PreviousClaims, ProjectedClaim[] CurrentClaims);
