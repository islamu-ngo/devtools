using System.Runtime.Versioning;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;
using Microsoft.Win32.SafeHandles;

namespace DevTools.Execution.Journal;

internal sealed record DiscoveryReceipt(string NativeDigest, string? ChangesDigest)
{
    internal const string PayloadName = "discovery.json";
    [SupportedOSPlatform("linux")]
    internal IReadOnlyList<DiscoveredOccurrence>? Recover(SafeFileHandle payload, DiscoveryIntent intent,
        string outputBinding, ConfiguredModule owner)
    {
        var bytes = LinuxPolicyFiles.ReadPrivate(directory: payload, name: PayloadName, maximumBytes: DiscoveryReader.MaximumBytes);
        if (Sha256Digest.Compute(bytes.Span).Hex != NativeDigest)
        {
            return null;
        }
        bool matches = intent.Final
            ? ChangesDigest is not null && MatchesFile("changes.json", ChangesDigest, 4 * PolicyDocument.MaximumBytes) &&
                MatchesFile("membership.json", outputBinding, PolicyDocument.MaximumBytes)
            : ChangesDigest is null && outputBinding == NativeDigest;
        if (!matches)
        {
            return null;
        }

        // A stopped discovery need not match approved membership. Its own native metadata must still be true.
        var rows = DiscoveryReader.Read(bytes: bytes, owner: owner, assembly: intent.Assembly, mapping: intent.Mapping);
        var observations = new MembershipComparison();
        foreach (DiscoveredOccurrence row in rows)
        {
            observations.Add(row.Binding);
        }
        return rows;

        bool MatchesFile(string name, string expected, int maximumBytes)
        {
            var content = LinuxPolicyFiles.ReadPrivate(directory: payload, name: name, maximumBytes: maximumBytes);
            return Sha256Digest.Compute(content.Span).Hex == expected;
        }
    }
}
