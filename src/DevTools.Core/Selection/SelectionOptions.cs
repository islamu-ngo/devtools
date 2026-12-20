using System.Collections.Immutable;
using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

/// <summary>Static choices only. No plan, authorization or execution reference is available here.</summary>
public sealed record SelectionOptions(
    ImmutableArray<ResourceKey> Subjects,
    ImmutableArray<ConfigurationRow> Compatible,
    ImmutableArray<RejectedAlternative> Rejected);
