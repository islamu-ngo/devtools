using DevTools.Core.Catalog;
using DevTools.Core.Selection;

namespace DevTools.Core.Membership;

/// <summary>Check both directions before comparing with the independently approved generation.</summary>
public sealed class MembershipComparison
{
    private readonly Dictionary<ObservationKey, NativeBinding> _bindings = [];
    private readonly HashSet<(ConfiguredModule Owner, MethodIdentity Method)> _methods = [];

    public IEnumerable<NativeBinding> Bindings => _bindings.Values;

    public void Add(NativeBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        if (!binding.Method.IsValid || !binding.Primary.IsValid || !binding.Observation.Occurrence.IsValid ||
            !Identity.IdentifierRules.IsQualified(binding.Claim) || binding.Secondary.Contains(binding.Primary) ||
            binding.Secondary.Distinct().Count() != binding.Secondary.Length ||
            _bindings.Count >= ResourceCatalog.MaximumEntries ||
            _methods.Contains((binding.Observation.Module, binding.Method)) || !_bindings.TryAdd(binding.Observation, binding))
        {
            throw new InvalidDataException("Duplicate occurrence or ambiguous method.");
        }
        _methods.Add((binding.Observation.Module, binding.Method));
    }

    public bool Covers(ResourceCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var required = new HashSet<RequiredOccurrence>();
        var claims = new HashSet<ObservationKey>();
        foreach (ConfigurationRow row in catalog.Configurations.Values)
        {
            foreach (RequiredOccurrence edge in row.Obligations)
            {
                required.Add(edge);
                var key = new ObservationKey(Module: edge.Module, Occurrence: edge.Occurrence);
                if (_bindings.TryGetValue(key, out NativeBinding? binding) &&
                    binding.Primary == edge.Scenario && binding.Claim == row.Subject.Id)
                {
                    claims.Add(key);
                }
            }
        }
        if (claims.Count != _bindings.Count || claims.Count == 0)
        {
            return false;
        }
        foreach (var (observation, binding) in _bindings)
        {
            foreach (ResourceKey scenario in binding.Secondary.Prepend(binding.Primary))
            {
                if (!required.Remove(new RequiredOccurrence(
                    Scenario: scenario, Module: observation.Module, Occurrence: observation.Occurrence)))
                {
                    return false;
                }
            }
        }
        return required.Count == 0;
    }
}
