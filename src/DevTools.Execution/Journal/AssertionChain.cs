using System.Runtime.Versioning;
using DevTools.Core.Execution;
using DevTools.Core.Identity;

namespace DevTools.Execution.Journal;

/// <summary>Validate the serial prefix against the same ordered freeze, bounded by the selected owners.</summary>
[SupportedOSPlatform("linux")]
internal sealed class AssertionChain(RecoveredRun? currentRun)
{
    private readonly List<(RecoveredRun Discovery, AssertionRecovery Proof)> _owners = [];
    private readonly InvocationHistory _history = new();

    internal bool Append(RecoveredRun build, RecoveredRun discovery, AssertionRecovery proof)
    {
        // History validates the serial timeline; the freeze must also list owners in that order.
        if (!_history.Add(build) || !_history.Add(discovery) ||
            (_owners.Count > 0 && string.CompareOrdinal(_owners[^1].Discovery.Intent.Configuration, discovery.Intent.Configuration) >= 0))
        {
            return false;
        }
        _owners.Add((discovery, proof));
        return true;
    }

    internal AssertionRecovery? Resolve(string store, RunIntent current, AssertionIntent batch)
    {
        int index = _owners.FindIndex(item => item.Discovery.Intent.Run == batch.DiscoveryRun);
        if (index < 0 || !Matches(index, current) || (currentRun is not null && !_history.Add(currentRun)))
        {
            return null;
        }
        AssertionRecovery selected = _owners[index].Proof;
        // Never follow a caller-supplied chain recursively. Each step must consume exactly the preceding owner.
        while (index > 0)
        {
            index--;
            if (current.Assertion?.Previous is not { } link || !RunKey.TryParse(link.Run, out var key) ||
                !Sha256Digest.TryParse(link.Seal, out var seal))
            {
                return null;
            }
            string path = Path.Combine(store, key.Value);
            if (JournalReader.ReadSealed(path, seal) is not { } prior ||
                !_history.Add(prior) || prior.Outcome != ExecutionOutcome.Passed ||
                prior.Completion != ExecutionCompletion.AssertionsInspected ||
                prior.Receipt.Finished > current.Created || !Matches(index, prior.Intent) ||
                !_owners[index].Proof.Matches(path, prior))
            {
                return null;
            }
            current = prior.Intent;
        }
        return current.Assertion?.Previous is null && _history.IsSerial() ? selected : null;

        bool Matches(int position, RunIntent intent)
        {
            var (source, proof) = _owners[position];
            return intent.Assertion is { } claim && source.IsDiscoveryFor(intent) &&
                _owners[^1].Discovery.Receipt.Finished <= intent.Created &&
                claim.FrozenDiscoveries.SequenceEqual(batch.FrozenDiscoveries) &&
                claim.Uids.SequenceEqual(proof.Selected.Select(row => row.Uid));
        }
    }
}
