namespace DevTools.Execution.Policy.Documents;

internal sealed record TraitDocument(string Claim, string Scenario, string Occurrence)
{
    public string? Secondary { get; init; }
}
