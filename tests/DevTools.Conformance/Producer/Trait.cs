using System.Collections.Immutable;
using System.Text.Json;

namespace DevTools.Conformance.Producer;

internal sealed record Trait(string Key, string Value)
{
    internal static ImmutableArray<Trait> Read(JsonElement traits) =>
        [.. traits.EnumerateArray()
            .Select(item => new Trait(Key: item.Text("key"), Value: item.Text("value")))
            .OrderBy(trait => trait.Key, StringComparer.Ordinal)
            .ThenBy(trait => trait.Value, StringComparer.Ordinal)];
}
