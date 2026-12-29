using System.Runtime.Versioning;
using DevTools.Core.Evidence;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Evidence;

/// <summary>One nonempty batch selected from a completely reconciled suite. No expression or response-file fallback.</summary>
[SupportedOSPlatform("linux")]
internal sealed class NativeSuite
{
    private readonly DiscoveredOccurrence[] _selected;
    private readonly NativeDiscovery _module;
    private readonly HashSet<Guid> _publications;

    internal NativeSuite(NativeDiscovery module, SelectionFreeze frozen, SelectionReference selection,
        FrozenDiscovery[] frozenDiscoveries, HashSet<Guid> publications)
    {
        _module = module;
        _publications = publications;
        var required = frozen.Observations.ToHashSet();
        _selected = [.. module.Tests.Where(row => required.Contains(row.Binding.Observation))
            .OrderBy(row => row.Uid, StringComparer.Ordinal)];
        if (!NativeUid.IsSupportedBatch(_selected) || !module.Run.IsValid || module.Receipt is null)
        {
            throw new InvalidDataException("Unsafe or empty native batch.");
        }
        Intent = new AssertionIntent(DiscoveryRun: module.Run.Value, DiscoveryDigest: module.Receipt.NativeDigest,
            Selection: selection.ToString(), Uids: [.. _selected.Select(row => row.Uid)],
            FrozenDiscoveries: frozenDiscoveries, Previous: null);
    }

    internal AssertionIntent Intent { get; }
    internal AssertionReceipt? Receipt { get; private set; }
    internal ReadOnlyMemory<byte> Original { get; private set; }
    internal bool RowsBound { get; private set; }

    internal string[] Arguments() =>
        [_module.Entry, "--no-banner", "--config-file", "/settings/isolated.json", "--results-directory", "/tmp/results",
            "--maximum-parallel-tests", "1", "--filter-uid", .. Intent.Uids];

    internal Sha256Digest Inspect(RunStore store, TraitMapping mapping, DateTimeOffset started, DateTimeOffset finished,
        int exitCode, bool cleanStreams)
    {
        if (NativePublication.Read(store.Scratch, _module.Assembly) is not { } native)
        {
            return default;
        }
        CompanionInspection inspection = CompanionReader.Read(bytes: native.Bytes, expected: _selected,
            mapping: mapping, assembly: _module.Assembly, started: started, finished: finished,
            exitCode: exitCode, publications: _publications);
        if (inspection.Publication is not Guid publication)
        {
            return default;
        }
        bool cleanTransport = cleanStreams && native.ExactArtifacts;
        Original = native.Bytes;
        RowsBound = inspection.Bound;
        Receipt = new AssertionReceipt(Publication: publication, Decision: inspection.WithTransport(cleanTransport),
            CleanTransport: cleanTransport);
        return Sha256Digest.Compute(Original.Span);
    }
}
