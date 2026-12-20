using System.Collections.Frozen;
using System.Collections.Immutable;
using DevTools.Core.Catalog;

namespace DevTools.Core.Policy;

public sealed record RequirementSet(
    FrozenDictionary<ResourceKey, RequiredOutcome> Outcomes,
    FrozenDictionary<ResourceKey, ImmutableArray<string>> Omissions);
