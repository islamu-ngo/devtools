using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record ApprovalDocument
{
    public required int SchemaVersion { get; init; }
    public required string Authority { get; init; }
    public required string Repository { get; init; }
    public required string RootIdentity { get; init; }
    public required string BaseReference { get; init; }
    public required string BaseRevision { get; init; }
    public required string Reviewer { get; init; }
    public required string Producer { get; init; }
    public required string RepositoryDigest { get; init; }
    public required string RequirementsDigest { get; init; }
    public required string MembershipDigest { get; init; }
    public required ImmutableArray<string> Configurations { get; init; }
    public required string ValidFrom { get; init; }
    public required string ValidUntil { get; init; }
    public required string RevocationChecked { get; init; }
}
