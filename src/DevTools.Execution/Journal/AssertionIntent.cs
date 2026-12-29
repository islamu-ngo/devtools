using DevTools.Execution.Evidence;

namespace DevTools.Execution.Journal;

internal sealed record AssertionIntent(string DiscoveryRun, string DiscoveryDigest, string Selection, string[] Uids,
    FrozenDiscovery[] FrozenDiscoveries, PriorAssertion? Previous)
{
    internal bool IsValidFor(SelectionAuthorization parent) =>
        Selection == parent.Reference && FrozenDiscoveries.Length == parent.OwnerCount &&
        FrozenDiscoveries.All(peer => peer is { IsValid: true }) &&
        FrozenDiscoveries.Any(peer => peer.Run == DiscoveryRun && peer.Digest == DiscoveryDigest) &&
        Uids.Length > 0 && Uids.All(value => NativeUid.TryParse(value, out _)) &&
        Uids.Distinct(StringComparer.Ordinal).Count() == Uids.Length;
}
