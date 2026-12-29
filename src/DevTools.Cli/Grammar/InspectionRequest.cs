using System.Collections.Immutable;
using DevTools.Core.Catalog;
using DevTools.Core.Selection;

namespace DevTools.Cli.Grammar;

internal sealed record InspectionRequest(InspectionPurpose Purpose)
{
    internal string? Repository { get; init; }
    internal ResourceKind Collection { get; init; } = ResourceKind.Repository;
    internal string? Name { get; init; }
    internal string? Cursor { get; init; }
    internal bool Comparison { get; init; }
    internal SubjectSelector? Subject { get; init; }
    internal SelectionReference? ExpectedSelection { get; init; }
    internal SelectionStrength Strength { get; init; } = SelectionStrength.Verified;
    internal ImmutableDictionary<ResourceKind, string> Filters { get; init; } = ImmutableDictionary<ResourceKind, string>.Empty;

    internal SelectionConstraints? Bind(ResourceCatalog catalog)
    {
        Dictionary<ResourceKind, ResourceKey> keys = [];
        foreach (var (kind, id) in Filters)
        {
            if (!ResourceKey.TryCreate(repository: catalog.Repository.Id, kind: kind, id: id, key: out var key) ||
                !catalog.Resources.ContainsKey(key))
            {
                return null;
            }
            keys.Add(kind, key);
        }

        return new SelectionConstraints
        {
            Project = Get(ResourceKind.Project),
            Solution = Get(ResourceKind.Solution),
            Profile = Get(ResourceKind.Profile),
            Framework = Get(ResourceKind.Framework),
            Runtime = Get(ResourceKind.Runtime),
            Provider = Get(ResourceKind.Provider),
        };

        ResourceKey? Get(ResourceKind kind) => keys.TryGetValue(kind, out var key) ? key : null;
    }
}
