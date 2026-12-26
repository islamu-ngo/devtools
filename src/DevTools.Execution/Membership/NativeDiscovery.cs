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
    internal RunKey Run { get; private set; }
    internal required TraitMapping Mapping { get; init; }
    internal DiscoveryIntent Intent => new(BuildRun: BuildRun.Value, RuntimeDigest: output.Digest.Hex,
        Final: FinalProposal is not null, Module: owner.Project.Id, Assembly: _identity.FullName, Mapping: Mapping);
    private readonly AssemblyName _identity = AssemblyName.GetAssemblyName(entry);
    internal DiscoveryReceipt? Receipt { get; private set; }
    internal bool Unchanged() => output.Unchanged();
    internal ComparisonSummary? Summary { get; private set; }
    internal required MembershipComparison Observations { get; init; }
    internal MembershipProposal? FinalProposal { get; init; }
    internal IReadOnlyList<DiscoveredOccurrence> Tests { get; private set; } = [];
    internal string Entry => "/module/" + Path.GetFileName(entry);
    internal string Assembly => _identity.Name ?? throw new InvalidDataException("Missing assembly identity.");

    internal string[] Arguments() =>
        [Entry, "--list-tests", "json", "--no-banner",
            "--config-file", "/settings/isolated.json", "--results-directory", "/tmp/results"];

    internal Sha256Digest Inspect(ReadOnlyMemory<byte> bytes, RunStore store)
    {
        var results = new DirectoryInfo(Path.Combine(store.Scratch, "results"));
        if (results.LinkTarget is not null || results.EnumerateFileSystemInfos().Any())
        {
            throw new InvalidDataException("Discovery emitted an unexpected result artifact.");
        }
        Tests = DiscoveryReader.Read(bytes: bytes, owner: owner, assembly: _identity.FullName, mapping: Mapping);
        foreach (DiscoveredOccurrence test in Tests)
        {
            Observations.Add(test.Binding);
        }
        DurableFiles.Publish(store.Payload, "discovery.json", bytes.Span);
        Run = store.Key;
        Summary = FinalProposal?.Publish(observations: Observations, destination: store.Payload);
        Sha256Digest digest = Sha256Digest.Compute(bytes.Span);
        Receipt = new DiscoveryReceipt(NativeDigest: digest.Hex, ChangesDigest: Summary?.Changes.Hex);
        return Summary?.Proposal ?? digest;
    }
}
