using System.Collections.Frozen;
using System.Collections.Immutable;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Cases;

/// <summary>Bind the independently reviewed label to one qualified method, never to its display.</summary>
internal sealed class CaseInventory
{
    private readonly FrozenDictionary<string, CaseBinding> _bindings;

    internal CaseInventory(ImmutableArray<CaseGroup> groups)
    {
        var labels = new Dictionary<string, CaseBinding>(StringComparer.Ordinal);
        var methods = new HashSet<CaseBinding>();
        if (groups.IsDefaultOrEmpty)
        {
            throw new InvalidDataException("Missing reviewed case inventory.");
        }

        foreach (CaseGroup group in groups)
        {
            if (group is null || string.IsNullOrWhiteSpace(group.Namespace) ||
                string.IsNullOrWhiteSpace(group.ClassName) || group.Cases.IsEmpty)
            {
                throw new InvalidDataException("Incomplete reviewed test group.");
            }

            foreach (var (label, method) in group.Cases)
            {
                var binding = new CaseBinding(Namespace: group.Namespace, ClassName: group.ClassName, Method: method);
                if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(method) ||
                    !labels.TryAdd(label, binding) || !methods.Add(binding))
                {
                    throw new InvalidDataException("Case labels and qualified methods must be distinct.");
                }
            }
        }

        _bindings = labels.ToFrozenDictionary(StringComparer.Ordinal);
    }

    internal bool Matches(ImmutableArray<DiscoveredCase> discovery)
    {
        if (discovery.Length != _bindings.Count)
        {
            return false;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ids = new HashSet<NativeUid>();
        foreach (DiscoveredCase row in discovery)
        {
            if (row.Parameterized || row.Traits is not [{ Key: "Case", Value: var label }] ||
                !seen.Add(label) || !ids.Add(row.Uid) || !_bindings.TryGetValue(label, out CaseBinding? expected) ||
                row.Namespace != expected.Namespace || row.ClassName != expected.ClassName || row.Method != expected.Method)
            {
                return false;
            }
        }

        return true;
    }
}
