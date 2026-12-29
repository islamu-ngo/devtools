using System.Reflection;
using System.Reflection.Metadata;
using DevTools.Core.Identity;
using DevTools.Core.Policy;

namespace DevTools.Execution.Journal;

internal sealed record DiscoveryIntent(string BuildRun, string RuntimeDigest, FrozenDiscovery[]? PriorDiscoveries,
    string Module, string Assembly, TraitMapping Mapping)
{
    // Only the last comparison owner captures its predecessors. A single owner captures an empty prefix.
    internal bool Final => PriorDiscoveries is not null;

    internal bool IsValidFor(RunIntent intent) =>
        Module == intent.Build?.Module && Mapping.HasValidKeys() && SimpleName is not null &&
        Sha256Digest.TryParse(RuntimeDigest, out _) && RunKey.TryParse(BuildRun, out _) && BuildRun != intent.Run &&
        (PriorDiscoveries is null || (intent.Comparison is { } scope && PriorDiscoveries.Length == scope.OwnerCount - 1 &&
            PriorDiscoveries.All(peer => peer is { IsValid: true })));

    // The launcher records the entry's full display name, never a partial assembly reference.
    internal string? SimpleName { get; } = ParseIdentity(Assembly);

    private static string? ParseIdentity(string assembly) =>
        AssemblyNameInfo.TryParse(assembly, out var identity) &&
        identity.Version is { Revision: >= 0 } && identity.CultureName is not null &&
        (identity.Flags & AssemblyNameFlags.PublicKey) == 0 &&
        !identity.PublicKeyOrToken.IsDefault && identity.PublicKeyOrToken.Length is 0 or 8 &&
        identity.FullName == assembly ? identity.Name : null;
}
