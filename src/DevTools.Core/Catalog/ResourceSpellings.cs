namespace DevTools.Core.Catalog;

/// <summary>References may repeat, but one resource kind cannot contain two spellings of the same ID.</summary>
public sealed class ResourceSpellings
{
    private readonly Dictionary<ResourceKind, Dictionary<string, string>> _names = [];

    public bool Accept(ResourceKey key)
    {
        if (!key.IsValid)
        {
            return false;
        }
        if (!_names.TryGetValue(key.Kind, out var names))
        {
            names = new(StringComparer.OrdinalIgnoreCase);
            _names.Add(key.Kind, names);
        }
        return names.TryAdd(key.Id, key.Id) || names[key.Id] == key.Id;
    }
}
