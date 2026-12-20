using DevTools.Core.Catalog;

namespace DevTools.Cli.Grammar;

internal static class ResourceNames
{
    internal static string Singular(ResourceKind kind) => kind.ToString().ToLowerInvariant();

    internal static string Plural(ResourceKind kind) => kind switch
    {
        ResourceKind.Repository => throw new ArgumentOutOfRangeException(nameof(kind)),
        ResourceKind.Capability => "capabilities",
        _ => Singular(kind) + "s",
    };

    internal static ResourceKind? Match(string name, bool plural)
    {
        foreach (ResourceKind kind in Enum.GetValues<ResourceKind>())
        {
            if ((!plural || kind != ResourceKind.Repository) && (plural ? Plural(kind) : Singular(kind)) == name)
            {
                return kind;
            }
        }
        return null;
    }

    internal static bool Allows(ResourceKind collection, ResourceKind filter) => collection switch
    {
        ResourceKind.Repository or ResourceKind.Solution or ResourceKind.Audit => false,
        ResourceKind.Project => filter == ResourceKind.Solution,
        _ => filter != collection,
    };
}
