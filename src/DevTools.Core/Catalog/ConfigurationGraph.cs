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
            foreach (ConfigurationKey member in row.Members)
            {
                if (!rows.TryGetValue(member, out ConfigurationRow? child) || row.Operation != child.Operation ||
                    !targets.Add(member))
                {
                    return CatalogError.InvalidRelationship;
                }

                incoming[member]++;
            }

            foreach (ConfigurationKey prerequisite in row.Prerequisites)
            {
                if (!rows.ContainsKey(prerequisite) || !targets.Add(prerequisite))
                {
                    return CatalogError.InvalidRelationship;
                }

                incoming[prerequisite]++;
            }
        }

        var ready = new Queue<ConfigurationKey>(incoming.Where(pair => pair.Value == 0).Select(pair => pair.Key));
        int visited = 0;
        while (ready.TryDequeue(out ConfigurationKey key))
        {
            visited++;
            ConfigurationRow row = rows[key];
            foreach (ConfigurationKey child in row.Members.Concat(row.Prerequisites))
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
