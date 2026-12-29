using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Core.Selection;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Journal;

/// <summary>The set of run directories is the durable unresolved index. A missing seal blocks dispatch.</summary>
[SupportedOSPlatform("linux")]
internal static class VerifiedHistory
{
    internal static bool Reconciled(string store, HashSet<Guid>? publications = null)
    {
        try
        {
            int remaining = 10_000;
            publications ??= [];
            var consumed = new HashSet<string>(StringComparer.Ordinal);
            var history = new InvocationHistory();
            foreach (string path in Directory.EnumerateFileSystemEntries(store))
            {
                if (--remaining < 0 || JournalReader.ReadSealed(path) is not { } run || !ReconcilesSource(path, run) ||
                    (run.Intent.Discovery is { } discovery && !consumed.Add(discovery.BuildRun)) ||
                    (run.Intent.Assertion is { } claim && !consumed.Add(claim.DiscoveryRun)) ||
                    (run.Receipt.Assertion is { } batch && !publications.Add(batch.Publication)) || !history.Add(run))
                {
                    return false;
                }
            }
            return history.IsSerial();
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException or
            InvalidDataException or FormatException)
        {
            // A damaged or unreadable prior run is unresolved work, not an absent prerequisite.
            return false;
        }
    }

    internal static bool ReconcilesSource(string path, RecoveredRun? run)
    {
        if (run is null)
        {
            return false;
        }
        if (run.Intent.Assertion is not null)
        {
            return Path.GetDirectoryName(path) is string root &&
                RecoverFreeze(root, run.Intent, run) is { } frozen && frozen.Matches(path, run);
        }
        if (run.Intent.Discovery is not { } link)
        {
            return true;
        }

        if (link.Final)
        {
            return run.Comparison is { } comparison && Path.GetDirectoryName(path) is string directory &&
                comparison.Matches(directory, run);
        }
        return BuildFor(path, run, link) is not null;
    }

    // Resolve only a validated sibling. A discovery cannot serve as a build, so never follow a chain.
    internal static RecoveredRun? BuildFor(string path, RecoveredRun discovery, DiscoveryIntent link)
    {
        if (!RunKey.TryParse(link.BuildRun, out RunKey source) || Path.GetDirectoryName(path) is not string store)
        {
            return null;
        }
        RecoveredRun? build = JournalReader.ReadSealed(Path.Combine(store, source.Value));
        return build is not null && build.IsSourceFor(discovery) ? build : null;
    }

    // Validate the entire discovery barrier, including owners whose assertions never started.
    internal static bool MatchesFreeze(string store, RunIntent assertion) => RecoverFreeze(store, assertion) is not null;

    private static AssertionRecovery? RecoverFreeze(string store, RunIntent assertion, RecoveredRun? current = null)
    {
        if (assertion.Authorization is not { } expected || assertion.Assertion is not { } batch ||
            batch.FrozenDiscoveries.Length != expected.OwnerCount || expected.Reference != batch.Selection)
        {
            return null;
        }
        var owners = new HashSet<ConfiguredModule>();
        var observed = new MembershipComparison();
        var edges = new List<ProofEdge>();
        var chain = new AssertionChain(current);
        foreach (FrozenDiscovery peer in batch.FrozenDiscoveries)
        {
            if (!RunKey.TryParse(peer.Run, out var key))
            {
                return null;
            }
            string path = Path.Combine(store, key.Value);
            RecoveredRun? source = JournalReader.ReadSealed(path);
            if (source?.Intent.Discovery is not { Final: false } link || source.Owner is not { } owner || source.Rows is not { } rows ||
                !owners.Add(owner) || !source.IsFrozenFor(assertion, peer) || source.Intent.Obligations is not { } obligations)
            {
                return null;
            }
            if (BuildFor(path, source, link) is not { } build ||
                AssertionRecovery.ReadPeer(source) is not { } recovered || !chain.Append(build, source, recovered))
            {
                return null;
            }
            edges.AddRange(obligations.Select(label => label.Bind(owner)));
            foreach (var row in rows)
            {
                observed.Add(row.Binding);
            }
        }
        return expected.Covers(assertion, edges) && MembershipDocument.BindingDigest(observed.Bindings).Hex == expected.ReviewedBindings
            ? chain.Resolve(store, assertion, batch) : null;
    }

}
