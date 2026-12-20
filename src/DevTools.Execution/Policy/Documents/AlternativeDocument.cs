using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record AlternativeDocument
{
    public required string Configuration { get; init; }
    public required ImmutableArray<string> Prerequisites { get; init; }
    public required ImmutableArray<string> Members { get; init; }
    public required ImmutableArray<ObligationDocument> Obligations { get; init; }
}
