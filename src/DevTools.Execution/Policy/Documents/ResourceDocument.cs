using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record ResourceDocument
{
    public required string Kind { get; init; }
    public required string Id { get; init; }
    public required string Display { get; init; }
    public required string Description { get; init; }
    public required string Owner { get; init; }
    public string? Role { get; init; }
    public string? Locator { get; init; }
    public ImmutableArray<string> Projects { get; init; }
    public ImmutableArray<string> RelatedProjects { get; init; }
}
