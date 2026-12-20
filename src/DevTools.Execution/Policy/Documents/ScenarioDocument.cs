namespace DevTools.Execution.Policy.Documents;

internal sealed record ScenarioDocument
{
    public required string Id { get; init; }
    public required string Display { get; init; }
    public required string Description { get; init; }
    public required string Owner { get; init; }
    public required string Outcome { get; init; }
}
