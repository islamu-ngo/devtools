using System.Collections.Immutable;
using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

/// <summary>Suggestions are never a source of candidates or a fallback lookup.</summary>
internal static class SelectionAdvice
{
    internal static ImmutableArray<ResourceKey> Suggest(
        ResourceCatalog catalog,
        SubjectSelector selector,
        IReadOnlySet<ResourceKey> visible)
    {
        const int Limit = 3;
        var matches = new SortedSet<ResourceKey>(Comparer<ResourceKey>.Create(
            (left, right) => StringComparer.Ordinal.Compare(left.Id, right.Id)));
        foreach (ResourceKey resource in visible)
        {
            if (resource.Kind != selector.Kind || !catalog.Resources.ContainsKey(resource))
            {
                continue;
            }

            string compared = ResourceKey.RequiresNamespace(resource.Kind) && !selector.Name.Contains('.')
                ? resource.ShortName
                : resource.Id;
            if (Similar(input: selector.Name, candidate: compared))
            {
                matches.Add(resource);
                if (matches.Count > Limit)
                {
                    matches.Remove(matches.Max);
                }
            }
        }

        return [.. matches];
    }

    // At most one insertion, deletion or substitution. No culture-specific equivalence.
    private static bool Similar(ReadOnlySpan<char> input, ReadOnlySpan<char> candidate)
    {
        if (Math.Abs(input.Length - candidate.Length) > 1)
        {
            return false;
        }

        int prefix = input.CommonPrefixLength(candidate);
        if (prefix == Math.Min(input.Length, candidate.Length))
        {
            return true;
        }

        int left = input.Length >= candidate.Length ? prefix + 1 : prefix;
        int right = candidate.Length >= input.Length ? prefix + 1 : prefix;
        return input[left..].SequenceEqual(candidate[right..]);
    }
}
