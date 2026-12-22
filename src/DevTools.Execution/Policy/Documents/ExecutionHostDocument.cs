using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record ExecutionHostDocument(
    string Store, string BubblewrapSha256, bool DelegatedCgroup,
    ImmutableArray<AuditDocument> Checks, ImmutableArray<BuildDocument> Builds)
{
    public ComparisonDocument? Comparison { get; init; }
}
