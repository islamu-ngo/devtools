namespace DevTools.Execution.Journal;

internal sealed record RunIntent
{
    public required int SchemaVersion { get; init; }
    public required string Run { get; init; }
    public required DateTimeOffset Created { get; init; }
    public required string Root { get; init; }
    public required string Repository { get; init; }
    public required string Selection { get; init; }
    public string? AuthorizedSuite { get; init; }
    public required string Declarations { get; init; }
    public required string Policy { get; init; }
    public required string Producer { get; init; }
    public string? Audit { get; init; }
    public BuildIntent? Build { get; init; }
    public DiscoveryIntent? Discovery { get; init; }
    public AssertionIntent? Assertion { get; init; }
    public required string Configuration { get; init; }
    public required string Profile { get; init; }
    public string? Checker { get; init; }
    public required string Sandbox { get; init; }
}
