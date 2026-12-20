using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record ClaimDocument
{
    public required string Kind { get; init; }
    public required string Id { get; init; }
    public required string Display { get; init; }
    public required string Description { get; init; }
    public required string Owner { get; init; }
    public string? Default { get; init; }
    public required ImmutableArray<string> Omissions { get; init; }
    public required ImmutableArray<AlternativeDocument> Alternatives { get; init; }
}
