namespace DevTools.Cli.Output;

internal sealed record ChoiceView
{
    public required string Configuration { get; init; }
    public required string Readiness { get; init; }
    public string? Reason { get; init; }
    public required RowView[] RequiredRows { get; init; }
    public required EdgeView[] Edges { get; init; }
    public required string[] Effects { get; init; }
    public required string[] Exclusions { get; init; }
    public required ParameterView[] Parameters { get; init; }
}
