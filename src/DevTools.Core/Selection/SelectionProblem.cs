using System.Collections.Immutable;
using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

public sealed record SelectionProblem : SelectionDecision
{
    internal SelectionProblem(SelectionProblemKind reason, SelectionOptions options,
        ImmutableArray<ResourceKey> suggestions = default) : base(options)
    {
        Reason = reason;
        Suggestions = suggestions.IsDefault ? [] : suggestions;
    }

    public SelectionProblemKind Reason { get; }
    public ImmutableArray<ResourceKey> Suggestions { get; }
}
