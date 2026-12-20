using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record ConfigurationDocument
{
    public required string Id { get; init; }
    public required string Operation { get; init; }
    public required string Profile { get; init; }
    public string? Solution { get; init; }
    public string? Project { get; init; }
    public string? Framework { get; init; }
    public string? Provider { get; init; }
    public string? Runtime { get; init; }
    public string? Audit { get; init; }
    public required ImmutableArray<string> Effects { get; init; }
}
