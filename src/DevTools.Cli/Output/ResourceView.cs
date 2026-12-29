namespace DevTools.Cli.Output;

internal sealed record ResourceView
{
    public required string Kind { get; init; }
    public required string Id { get; init; }
    public required string ShortName { get; init; }
    public required string Display { get; init; }
    public required string Description { get; init; }
    public required string Owner { get; init; }
    public string? Role { get; init; }
    public string? Locator { get; init; }
    public required string[] Projects { get; init; }
    public required string[] RelatedProjects { get; init; }
    public required RowView[] Combinations { get; init; }
    public required string[] Exclusions { get; init; }
    public int? ExclusionOffset { get; init; }
    public int? ExclusionTotal { get; init; }
    public ChoiceView[]? Choices { get; init; }
}
