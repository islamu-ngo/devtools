using DevTools.Core.Identity;

namespace DevTools.Execution.Membership;

public sealed record ComparisonSummary(
    ComparisonState State, Sha256Digest Proposal, int Added, int Removed, bool ObligationsMatch, bool LocalMatches)
{
    internal Sha256Digest Changes { get; init; }
}
