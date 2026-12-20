using System.Collections.Immutable;

namespace DevTools.Tests.Catalog;

internal sealed record DecisionExample(string Input, string Reason, ImmutableArray<string> Rows)
{
    public string? Project { get; init; }
    public string? Profile { get; init; }
    public string? Provider { get; init; }
    public string? Runtime { get; init; }
}
