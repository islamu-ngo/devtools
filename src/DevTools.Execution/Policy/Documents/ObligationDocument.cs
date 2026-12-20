namespace DevTools.Execution.Policy.Documents;

internal sealed record ObligationDocument(string Scenario, string Module, string Occurrence)
{
    public string? Framework { get; init; }
    public string? Runtime { get; init; }
}
