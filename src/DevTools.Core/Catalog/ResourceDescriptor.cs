using System.Collections.Immutable;

namespace DevTools.Core.Catalog;

/// <summary>Presentation, ownership and topology are not part of a resource's identity.</summary>
public sealed record ResourceDescriptor
{
    public required ResourceKey Key { get; init; }
    public required string DisplayName { get; init; }
    public required string Description { get; init; }
    public required OwnerRole OwnerRole { get; init; }
    public string? Locator { get; init; }
    public ProjectRole? Role { get; init; }
    public ImmutableArray<ResourceKey> Projects { get; init; } = [];
    public ImmutableArray<ResourceKey> RelatedProjects { get; init; } = [];
}
