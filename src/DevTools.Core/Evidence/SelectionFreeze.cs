using System.Collections.Immutable;
using DevTools.Core.Membership;
using DevTools.Core.Selection;

namespace DevTools.Core.Evidence;

/// <summary>No owner is released until the entire selected closure agrees with reviewed row identities.</summary>
public sealed class SelectionFreeze
{
    private SelectionFreeze(ImmutableArray<ObservationKey> observations) => Observations = observations;

    public ImmutableArray<ObservationKey> Observations { get; }

    public static SelectionFreeze? Admit(IEnumerable<ProofEdge> required, IEnumerable<NativeBinding> approved,
        IEnumerable<NativeBinding> discovered)
    {
        ArgumentNullException.ThrowIfNull(required);
        ArgumentNullException.ThrowIfNull(approved);
        ArgumentNullException.ThrowIfNull(discovered);
        ProofEdge[] edges = [.. required];
        if (edges.Length == 0)
        {
            return null;
        }
        var owners = edges.Select(edge => edge.Observation.Module).ToHashSet();
        var expected = new Dictionary<ObservationKey, NativeBinding>();
        foreach (NativeBinding binding in approved.Where(item => owners.Contains(item.Observation.Module)))
        {
            if (!expected.TryAdd(binding.Observation, binding))
            {
                return null;
            }
        }
        foreach (ProofEdge edge in edges)
        {
            if (!expected.TryGetValue(edge.Observation, out var binding) ||
                (binding.Primary != edge.Scenario && !binding.Secondary.Contains(edge.Scenario)))
            {
                return null;
            }
        }
        foreach (NativeBinding observed in discovered)
        {
            if (!expected.Remove(observed.Observation, out var prior) || prior.Method != observed.Method ||
                prior.Claim != observed.Claim || prior.Primary != observed.Primary ||
                !prior.Secondary.SequenceEqual(observed.Secondary))
            {
                return null;
            }
        }
        return expected.Count == 0
            ? new SelectionFreeze([.. edges.Select(edge => edge.Observation).Distinct()]) : null;
    }
}
