using DevTools.Core.Identity;

namespace DevTools.Core.Catalog;

public readonly record struct ResourceKey
{
    private ResourceKey(string repository, ResourceKind kind, string id)
    {
        Repository = repository;
        Kind = kind;
        Id = id;
    }

    public string Repository { get; }
    public ResourceKind Kind { get; }
    public string Id { get; }
    public bool IsValid => Id is not null;
    public string ShortName => RequiresNamespace(Kind) ? Id[(Id.IndexOf('.') + 1)..] : Id;

    public static bool TryCreate(string repository, ResourceKind kind, string id, out ResourceKey key)
    {
        key = default;
        if (!Enum.IsDefined(kind) || !IdentifierRules.IsIdentifier(repository) ||
            (kind == ResourceKind.Repository && id != repository) ||
            !(RequiresNamespace(kind) ? IdentifierRules.IsQualified(id) : IdentifierRules.IsIdentifier(id)))
        {
            return false;
        }

        key = new ResourceKey(repository: repository, kind: kind, id: id);
        return true;
    }

    internal static bool RequiresNamespace(ResourceKind kind) =>
        kind is ResourceKind.Capability or ResourceKind.Suite or ResourceKind.Scenario;
}
