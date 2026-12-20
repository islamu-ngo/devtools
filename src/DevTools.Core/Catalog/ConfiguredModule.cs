namespace DevTools.Core.Catalog;

public readonly record struct ConfiguredModule(
    ResourceKey Project,
    ResourceKey Framework,
    ResourceKey Profile,
    ResourceKey? Provider = null,
    ResourceKey? Runtime = null);
