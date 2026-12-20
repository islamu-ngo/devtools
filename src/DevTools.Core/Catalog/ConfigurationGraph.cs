namespace DevTools.Core.Catalog;

internal static class ConfigurationGraph
{
    // Both prerequisite and aggregate edges participate in one nonrecursive cycle check.
    internal static CatalogError Validate(IReadOnlyDictionary<ConfigurationKey, ConfigurationRow> rows)
    {
        var incoming = rows.Keys.ToDictionary(key => key, _ => 0);
        foreach (ConfigurationRow row in rows.Values)
        {
            var targets = new HashSet<ConfigurationKey>();
            foreach (ConfigurationKey dependency in row.Dependencies)
            {
                if (!rows.TryGetValue(dependency, out ConfigurationRow? child) ||
                    row.Operation != child.Operation || !targets.Add(dependency))
                {
                    return CatalogError.InvalidRelationship;
                }

                incoming[dependency]++;
            }
        }

        var ready = new Queue<ConfigurationKey>(incoming.Where(pair => pair.Value == 0).Select(pair => pair.Key));
        int visited = 0;
        while (ready.TryDequeue(out ConfigurationKey key))
        {
            visited++;
            ConfigurationRow row = rows[key];
            foreach (ConfigurationKey child in row.Dependencies)
            {
                if (--incoming[child] == 0)
                {
                    ready.Enqueue(child);
                }
            }
        }

        return visited == rows.Count ? CatalogError.None : CatalogError.Cycle;
    }
}
