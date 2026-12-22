using System.Reflection;
using System.Runtime.Versioning;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Builds;
using DevTools.Execution.Journal;

namespace DevTools.Execution.Membership;

[SupportedOSPlatform("linux")]
internal sealed class NativeDiscovery(string entry, OutputBinding output, ConfiguredModule owner)
{
    internal string Directory { get; } = Path.GetDirectoryName(entry) ?? throw new InvalidDataException("Missing runtime directory.");
    internal required RunKey BuildRun { get; init; }
    internal DiscoveryIntent Intent => new(BuildRun: BuildRun.Value, RuntimeDigest: output.Digest.Hex, Final: FinalProposal is not null);
    internal DiscoveryReceipt? Receipt { get; private set; }
    internal bool Unchanged() => output.Unchanged();
    internal ComparisonSummary? Summary { get; private set; }
    internal required MembershipComparison Observations { get; init; }
    internal MembershipProposal? FinalProposal { get; init; }

    internal string[] Arguments() =>
        ["/module/" + Path.GetFileName(entry), "--list-tests", "json", "--no-banner",
            "--config-file", "/settings/isolated.json", "--results-directory", "/tmp/results"];

    internal Sha256Digest Inspect(ReadOnlyMemory<byte> bytes, TraitMapping mapping, RunStore store)
    {
        var results = new DirectoryInfo(Path.Combine(store.Scratch, "results"));
        if (results.LinkTarget is not null || results.EnumerateFileSystemInfos().Any())
        {
            throw new InvalidDataException("Discovery emitted an unexpected result artifact.");
        }
        string assembly = AssemblyName.GetAssemblyName(entry).FullName;
        foreach (var binding in DiscoveryReader.Read(bytes: bytes, owner: owner, assembly: assembly, mapping: mapping))
        {
            Observations.Add(binding);
        }
        DurableFiles.Publish(store.Payload, "discovery.json", bytes.Span);
        Summary = FinalProposal?.Publish(observations: Observations, destination: store.Payload);
        Sha256Digest digest = Sha256Digest.Compute(bytes.Span);
        Receipt = new DiscoveryReceipt(NativeDigest: digest.Hex, ChangesDigest: Summary?.Changes.Hex);
        return Summary?.Proposal ?? digest;
    }
}
