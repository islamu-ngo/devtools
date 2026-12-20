using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using DevTools.Core.Identity;

namespace DevTools.Core.Catalog;

/// <summary>One fully validated repository generation. Looking up an identity never selects a row.</summary>
public sealed class ResourceCatalog
{
    public const int MaximumEntries = 100_000;

    private readonly FrozenDictionary<ShortName, ImmutableArray<ResourceKey>> _shortNames;
    private readonly FrozenDictionary<ResourceKey, ImmutableArray<ConfigurationRow>> _alternatives;
    private readonly FrozenDictionary<ConfigurationKey, ImmutableArray<ResourceKey>> _aggregates;

    private ResourceCatalog(
        ResourceKey repository,
        Dictionary<ResourceKey, ResourceDescriptor> resources,
        Dictionary<ConfigurationKey, ConfigurationRow> configurations)
    {
        Repository = repository;
        Resources = resources.ToFrozenDictionary();
        Configurations = configurations.ToFrozenDictionary();
        _shortNames = resources.Keys
            .Where(key => ResourceKey.RequiresNamespace(key.Kind))
            .GroupBy(key => new ShortName(Kind: key.Kind, Segment: key.ShortName))
            .ToFrozenDictionary(group => group.Key, group => group.OrderBy(key => key.Id, StringComparer.Ordinal).ToImmutableArray());
        _alternatives = configurations.Values
            .GroupBy(row => row.Subject)
            .ToFrozenDictionary(group => group.Key, group => group.OrderBy(row => row.Key.Value, StringComparer.Ordinal).ToImmutableArray());
        _aggregates = configurations.Values
            .SelectMany(row => row.Members, (row, member) => KeyValuePair.Create(member, row.Subject))
            .GroupBy(link => link.Key)
            .ToFrozenDictionary(group => group.Key, group => group.Select(link => link.Value)
                .Distinct().OrderBy(key => key.Id, StringComparer.Ordinal).ToImmutableArray());
    }

    public ResourceKey Repository { get; }
    public FrozenDictionary<ResourceKey, ResourceDescriptor> Resources { get; }
    public FrozenDictionary<ConfigurationKey, ConfigurationRow> Configurations { get; }

    public ImmutableArray<ConfigurationRow> Alternatives(ResourceKey subject) =>
        _alternatives.TryGetValue(subject, out var rows) ? rows : [];

    public ImmutableArray<ResourceKey> ContainingAggregates(ConfigurationKey member) =>
        _aggregates.TryGetValue(member, out var aggregates) ? aggregates : [];

    public ImmutableArray<ResourceKey> Find(ResourceKind kind, string name)
    {
        if (ResourceKey.TryCreate(repository: Repository.Id, kind: kind, id: name, key: out ResourceKey key))
        {
            return Resources.ContainsKey(key) ? [key] : [];
        }

        return ResourceKey.RequiresNamespace(kind) && IdentifierRules.IsToken(name) &&
            _shortNames.TryGetValue(new ShortName(Kind: kind, Segment: name), out var matches)
            ? matches
            : [];
    }

    public static bool TryCreate(
        IEnumerable<ResourceDescriptor> declarations,
        IEnumerable<ConfigurationRow> rows,
        [NotNullWhen(true)] out ResourceCatalog? catalog,
        out CatalogError error)
    {
        ArgumentNullException.ThrowIfNull(declarations);
        ArgumentNullException.ThrowIfNull(rows);
        catalog = null;
        var validation = new CatalogValidation();
        error = validation.Validate(declarations: declarations, rows: rows);
        if (error != CatalogError.None)
        {
            return false;
        }

        catalog = new ResourceCatalog(
            repository: validation.Repository,
            resources: validation.Resources,
            configurations: validation.Configurations);
        return true;
    }
}
