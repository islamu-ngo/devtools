using System.Collections.Immutable;

namespace DevTools.Core.Catalog;

/// <summary>One reviewed alternative. Axes belong together, never to independent choice lists.</summary>
public sealed record ConfigurationRow
{
    public required ConfigurationKey Key { get; init; }
    public required ResourceKey Subject { get; init; }
    public required OperationKey Operation { get; init; }
    public required ResourceKey Profile { get; init; }
    public ResourceKey? Solution { get; init; }
    public ResourceKey? Project { get; init; }
    public ResourceKey? Framework { get; init; }
    public ResourceKey? Provider { get; init; }
    public ResourceKey? Runtime { get; init; }
    public bool IsDefault { get; init; }
    public ImmutableArray<ConfigurationKey> Prerequisites { get; init; } = [];
    public ImmutableArray<ConfigurationKey> Members { get; init; } = [];
    public ImmutableArray<RequiredOccurrence> Obligations { get; init; } = [];

    // Occurrences may override framework and runtime, but inherit profile and provider from their source.
    public ConfiguredModule Owner(ResourceKey project, ResourceKey framework, ResourceKey? runtime) =>
        new(Project: project, Framework: framework, Profile: Profile, Provider: Provider, Runtime: runtime ?? Runtime);

    // Admission and expansion must traverse the same edges, regardless of their declaration role.
    internal IEnumerable<ConfigurationKey> Dependencies => Members.Concat(Prerequisites);
}
