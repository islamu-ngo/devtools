using System.Collections.Frozen;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;

namespace DevTools.Core.Policy;

public sealed record ExternalApproval
{
    public required PolicyBinding Binding { get; init; }
    public required Sha256Digest RecordDigest { get; init; }
    public required DeclarationDigests Declarations { get; init; }
    public required Sha256Digest MembershipDigest { get; init; }
    public required FrozenSet<ConfigurationKey> Configurations { get; init; }
    public required DateTimeOffset ValidFrom { get; init; }
    public required DateTimeOffset ValidUntil { get; init; }
    public required DateTimeOffset RevocationChecked { get; init; }
}
