using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record RequirementsDocument
{
    public required int SchemaVersion { get; init; }
    public required string Repository { get; init; }
    public required ImmutableArray<ScenarioDocument> Scenarios { get; init; }
    public required ImmutableArray<ClaimDocument> Claims { get; init; }
}
