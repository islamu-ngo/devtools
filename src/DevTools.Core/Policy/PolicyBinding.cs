using DevTools.Core.Catalog;
using DevTools.Core.Identity;

namespace DevTools.Core.Policy;

/// <summary>Facts the trusted host and the independently supplied record must agree on.</summary>
public sealed record PolicyBinding
{
    public required AuthorityTier Authority { get; init; }
    public required ResourceKey Repository { get; init; }
    public required Sha256Digest RootIdentity { get; init; }
    public required TrustedBase Base { get; init; }
    public required OwnerRole Reviewer { get; init; }
    public required ProducerKey Producer { get; init; }

    public bool IsValid => Enum.IsDefined(Authority) && Repository.Kind == ResourceKind.Repository &&
        RootIdentity.IsValid && Base.IsValid && Reviewer.IsValid && Producer.IsValid;
}
