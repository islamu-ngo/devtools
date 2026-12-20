using DevTools.Core.Catalog;
using DevTools.Core.Selection;

namespace DevTools.Cli.Inspection;

/// <summary>Index same-row matches. Membership adds a whole aggregate to discovery, never a partial selection.</summary>
internal sealed class ResourceRelations
{
    private readonly Dictionary<ResourceKey, Dictionary<ConfigurationKey, ConfigurationRow>> _rows = [];
    private readonly HashSet<ResourceKey> _projects = [];
    private readonly bool _filtered;

    internal ResourceRelations(ResourceCatalog catalog, SelectionConstraints filters)
    {
        _filtered = filters != new SelectionConstraints();
        if (filters.Solution is ResourceKey solution)
        {
            _projects.UnionWith(catalog.Resources[solution].Projects);
        }
        var aggregates = catalog.Configurations.Values.SelectMany(row => row.Members, (row, member) => (row, member))
            .ToLookup(pair => pair.member, pair => pair.row);
        var members = new Queue<ConfigurationRow>();
        foreach (ConfigurationRow row in catalog.Configurations.Values)
        {
            if (!filters.Conflicts(row).IsEmpty)
            {
                continue;
            }

            Add(row.Subject, row);
            Add(row.Project, row);
            Add(row.Solution, row);
            Add(row.Profile, row);
            Add(row.Framework, row);
            Add(row.Provider, row);
            Add(row.Runtime, row);
            foreach (RequiredOccurrence edge in row.Obligations)
            {
                Add(edge.Scenario, row);
                Add(edge.Module.Project, row);
            }
            members.Enqueue(row);
        }

        HashSet<ConfigurationKey> visited = [];
        while (members.TryDequeue(out var member))
        {
            if (visited.Add(member.Key))
            {
                foreach (ConfigurationRow aggregate in aggregates[member.Key])
                {
                    Add(aggregate.Subject, aggregate);
                    members.Enqueue(aggregate);
                }
            }
        }
    }

    internal bool Includes(ResourceKey key) => !_filtered ||
        (key.Kind == ResourceKind.Project ? _projects.Contains(key) : _rows.ContainsKey(key));

    internal ConfigurationRow[] Rows(ResourceKey key) => _rows.TryGetValue(key, out var rows)
        ? [.. rows.Values.OrderBy(row => row.Key.Value, StringComparer.Ordinal)]
        : [];

    private void Add(ResourceKey? resource, ConfigurationRow row)
    {
        if (resource is not ResourceKey key)
        {
            return;
        }
        if (!_rows.TryGetValue(key, out var rows))
        {
            rows = [];
            _rows.Add(key, rows);
        }
        rows.TryAdd(row.Key, row);
    }
}
