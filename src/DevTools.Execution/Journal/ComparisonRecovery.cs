using System.Runtime.Versioning;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Journal;

/// <summary>Reconcile every declared owner, even when cancellation prevented the final publication.</summary>
[SupportedOSPlatform("linux")]
internal sealed record ComparisonRecovery(RepositoryPolicy Declarations, MembershipDocument? Approved)
{
    internal bool Matches(string store, RecoveredRun final)
    {
        if (final.Intent.Comparison is not { } scope || final.Intent.Discovery?.PriorDiscoveries is not { } prior ||
            !ProducerKey.TryCreate(final.Intent.Producer, out var producer))
        {
            return false;
        }
        var required = DeclaredModule.Select(Declarations);
        if (required.Length != scope.OwnerCount)
        {
            return false;
        }
        var observations = new MembershipComparison();
        var history = new InvocationHistory();
        for (int i = 0; i < prior.Length; i++)
        {
            // Read only individual seals, never recursively follow another comparison's peer list.
            var peer = prior[i];
            var source = JournalReader.ReadSealed(Path.Combine(store, peer.Run));
            if (source?.Intent.Discovery is not { Final: false } || !source.IsFrozenFor(final.Intent, peer) ||
                !source.MatchesDeclaration(Declarations) || !Include(source, required[i]))
            {
                return false;
            }
        }
        // JournalReader already checked the final owner against its own declaration copy.
        if (!Include(final, required[^1]) || !history.IsSerial())
        {
            return false;
        }
        if (final.Receipt.Discovery is not { } receipt)
        {
            return true;
        }
        var expected = ComparisonPublication.Create(Declarations, producer, observations, scope, Approved).Summary;
        return expected.Proposal == final.Output && expected.Changes.Hex == receipt.ChangesDigest;

        bool Include(RecoveredRun source, DeclaredModule module)
        {
            string path = Path.Combine(store, source.Key.Value);
            if (source.Configuration != module.Build.Key || source.Owner != module.Owner ||
                source.Intent.Discovery is not { } link || VerifiedHistory.BuildFor(path, source, link) is not { } build ||
                !history.Add(build) || !history.Add(source))
            {
                return false;
            }
            if (source.Rows is not { } rows)
            {
                return link.Final && source.Receipt.Discovery is null;
            }
            foreach (var row in rows)
            {
                observations.Add(row.Binding);
            }
            return true;
        }
    }
}
