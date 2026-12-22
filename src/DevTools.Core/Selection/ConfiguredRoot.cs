using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

/// <summary>One inner build. Neither a solution nor a test occurrence identifies an SDK invocation.</summary>
public readonly record struct ConfiguredRoot(
    ResourceKey Project, ResourceKey Framework, ResourceKey Profile, ResourceKey? Runtime);
