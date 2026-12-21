using System.Collections.Frozen;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Selection;

namespace DevTools.Core.Policy;

/// <summary>Provisioned outside candidate documents; each configured row has an independent effect ceiling.</summary>
public sealed record HostRestrictions
{
    public required PolicyBinding Binding { get; init; }
    public required Sha256Digest Generation { get; init; }
    public required TimeSpan MaximumRevocationAge { get; init; }
    public required ResourceLimits Limits { get; init; }
    public required FrozenDictionary<ConfigurationKey, FrozenSet<PlannedEffect>> PermittedEffects { get; init; }
    public required FrozenDictionary<ResourceKey, AuditRegistration> RegisteredAudits { get; init; }
}
