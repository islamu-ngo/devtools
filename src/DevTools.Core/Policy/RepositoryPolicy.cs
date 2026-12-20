using System.Collections.Frozen;
using System.Collections.Immutable;
using DevTools.Core.Catalog;
using DevTools.Core.Selection;

namespace DevTools.Core.Policy;

/// <summary>Candidate facts only. No declaration carries approval or observed readiness.</summary>
public sealed record RepositoryPolicy
{
    public required ResourceCatalog Catalog { get; init; }
    public required RequirementSet Requirements { get; init; }
    public required TraitMapping Traits { get; init; }
    public required ImmutableArray<RepositoryInput> Inputs { get; init; }
    public required ResourceLimits Limits { get; init; }
    public required FrozenDictionary<ConfigurationKey, FrozenSet<PlannedEffect>> Effects { get; init; }
    public required DeclarationDigests Digests { get; init; }
}
