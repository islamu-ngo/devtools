using System.Collections.Immutable;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;

namespace DevTools.Core.Membership;

/// <summary>One physical row can witness multiple declared scenarios, never multiple row identities.</summary>
public sealed record NativeBinding
{
    public required ObservationKey Observation { get; init; }
    public required MethodIdentity Method { get; init; }
    public required string Claim { get; init; }
    public required ResourceKey Primary { get; init; }
    public required ImmutableArray<ResourceKey> Secondary { get; init; }

    public static NativeBinding Bind(ConfiguredModule module, MethodIdentity method, TraitMapping mapping,
        IEnumerable<KeyValuePair<string, string>> traits)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        ArgumentNullException.ThrowIfNull(traits);
        string? claim = null;
        ResourceKey primary = default;
        OccurrenceKey occurrence = default;
        var secondary = new HashSet<ResourceKey>();
        foreach (var (key, value) in traits)
        {
            if (key == mapping.Claim && claim is null && IdentifierRules.IsQualified(value))
            {
                claim = value;
            }
            else if (key == mapping.Occurrence && !occurrence.IsValid && OccurrenceKey.TryCreate(value, out var identity))
            {
                occurrence = identity;
            }
            else if (ResourceKey.TryCreate(module.Project.Repository, ResourceKind.Scenario, value, out var scenario))
            {
                if (key == mapping.Scenario && !primary.IsValid)
                {
                    primary = scenario;
                }
                else if (key != mapping.Secondary || !secondary.Add(scenario))
                {
                    throw new InvalidDataException("Repeated or unmapped scenario trait.");
                }
            }
            else
            {
                throw new InvalidDataException("Unsafe, repeated or unmapped trait.");
            }
        }
        if (!mapping.HasValidKeys() || claim is null || !method.IsValid || !primary.IsValid || !occurrence.IsValid ||
            secondary.Contains(primary))
        {
            throw new InvalidDataException("Ambiguous native identity.");
        }
        return new NativeBinding
        {
            Observation = new ObservationKey(Module: module, Occurrence: occurrence),
            Method = method, Claim = claim, Primary = primary,
            Secondary = [.. secondary.OrderBy(item => item.Id, StringComparer.Ordinal)],
        };
    }
}
