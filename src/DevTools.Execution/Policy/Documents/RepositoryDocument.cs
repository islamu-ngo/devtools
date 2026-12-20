using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record RepositoryDocument
{
    public required int SchemaVersion { get; init; }
    public required string Repository { get; init; }
    public required string Owner { get; init; }
    public TraitDocument Traits { get; init; } = new(Claim: "islamu.claim", Scenario: "islamu.scenario", Occurrence: "islamu.occurrence")
    {
        Secondary = "islamu.secondary",
    };
    public required ImmutableArray<ResourceDocument> Resources { get; init; }
    public required ImmutableArray<string> Inputs { get; init; }
    public required LimitDocument Limits { get; init; }
    public required ImmutableArray<ConfigurationDocument> Configurations { get; init; }
}
