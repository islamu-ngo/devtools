using System.Text.Json;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Discovery;

internal static class OwnerSummary
{
    internal static void Require(JsonElement answer)
    {
        if (!Matches(answer))
        {
            throw new InvalidDataException("Configured owner counts disagree with the required observations.");
        }
    }

    internal static bool Matches(JsonElement answer)
    {
        if (!answer.TryGetProperty("owners", out var owners) || owners.ValueKind != JsonValueKind.Array ||
            owners.GetArrayLength() == 0 || !answer.TryGetProperty("edges", out var edges) ||
            edges.ValueKind != JsonValueKind.Array || !answer.TryGetProperty("requiredObservations", out var total) ||
            !total.TryGetInt32(out int expectedTotal))
        {
            return false;
        }

        // Distinct scenario links may require the very same occurrence. A change to any
        // module axis, however, requires an independent observation of that occurrence.
        Dictionary<DiscoveryOwner, HashSet<string>> pending = [];
        int observations = 0;
        foreach (JsonElement edge in edges.EnumerateArray())
        {
            DiscoveryOwner owner = DiscoveryOwner.FromEdge(edge);
            if (!pending.TryGetValue(owner, out var occurrences))
            {
                occurrences = new HashSet<string>(StringComparer.Ordinal);
                pending.Add(owner, occurrences);
            }
            if (occurrences.Add(edge.Text("occurrence")))
            {
                observations++;
            }
        }

        if (observations != expectedTotal || owners.GetArrayLength() != pending.Count)
        {
            return false;
        }
        foreach (JsonElement summary in owners.EnumerateArray())
        {
            if (!pending.Remove(DiscoveryOwner.FromSummary(summary), out var occurrences) ||
                !summary.TryGetProperty("required", out var count) || !count.TryGetInt32(out int required) ||
                required != occurrences.Count)
            {
                return false;
            }
        }
        return pending.Count == 0;
    }
}
