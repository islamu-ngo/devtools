using System.Runtime.Versioning;
using DevTools.Core.Evidence;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Evidence;

/// <summary>One nonempty batch selected from a completely reconciled suite. No expression or response-file fallback.</summary>
[SupportedOSPlatform("linux")]
internal sealed class NativeSuite
{
    private readonly DiscoveredOccurrence[] _selected;
    private readonly NativeDiscovery _module;
    private readonly HashSet<Guid> _publications;

    internal NativeSuite(NativeDiscovery module, SelectionFreeze frozen, SelectionReference selection, HashSet<Guid> publications)
    {
        _module = module;
        _publications = publications;
        var required = frozen.Observations.ToHashSet();
        _selected = [.. module.Tests.Where(row => required.Contains(row.Binding.Observation))
            .OrderBy(row => row.Uid, StringComparer.Ordinal)];
        if (_selected.Length == 0 || _selected.Sum(row => (long)row.Uid.Length + 1) > 32 * 1024 ||
            _selected.Any(row => !NativeUid.TryParse(row.Uid, out _)) || !module.Run.IsValid || module.Receipt is null)
        {
            throw new InvalidDataException("Unsafe or empty native batch.");
        }
        Intent = new AssertionIntent(DiscoveryRun: module.Run.Value, DiscoveryDigest: module.Receipt.NativeDigest,
            Selection: selection.ToString(), Uids: [.. _selected.Select(row => row.Uid)]);
    }

    internal AssertionIntent Intent { get; }
    internal AssertionReceipt? Receipt { get; private set; }

    internal string[] Arguments() =>
        [_module.Entry, "--no-banner", "--config-file", "/settings/isolated.json", "--results-directory", "/tmp/results",
            "--maximum-parallel-tests", "1", "--filter-uid", .. Intent.Uids];

    internal Sha256Digest Inspect(RunStore store, TraitMapping mapping, DateTimeOffset started, DateTimeOffset finished,
        int exitCode, bool cleanStreams)
    {
        string prefix = _module.Assembly + "-linux-net11.0";
        string report = prefix + ".tunit-report.json";
        string html = prefix + "-report.html";
        using var scratch = LinuxPolicyFiles.OpenDirectory(store.Scratch);
        using var results = LinuxPolicyFiles.Child(scratch, "results");
        var directory = new DirectoryInfo(Path.Combine(store.Scratch, "results"));
        FileSystemInfo[] artifacts = [.. directory.EnumerateFileSystemInfos().Take(3)];
        bool exact = artifacts.Length is 1 or 2 && artifacts.All(item => item is FileInfo && item.LinkTarget is null &&
            (item.Name == report || item.Name == html));
        var file = LinuxPolicyFiles.Read(directory: results, name: report, maximumBytes: CompanionReader.MaximumBytes);
        EvidenceDecision decision = CompanionReader.Read(bytes: file.Content, expected: _selected,
            mapping: mapping, assembly: _module.Assembly, started: started, finished: finished,
            exitCode: exitCode, publications: _publications, out Guid publication);
        if (publication == Guid.Empty)
        {
            return default;
        }
        bool cleanTransport = cleanStreams && exact;
        if (decision == EvidenceDecision.Clean && !cleanTransport)
        {
            decision = EvidenceDecision.Incomplete;
        }
        DurableFiles.Publish(store.Payload, "assertions.json", file.Content.Span);
        Receipt = new AssertionReceipt(Publication: publication, Decision: decision, CleanTransport: cleanTransport);
        return Sha256Digest.Compute(file.Content.Span);
    }
}
