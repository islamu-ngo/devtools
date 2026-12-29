using System.Reflection;
using System.Runtime.Versioning;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Builds;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Membership;

[SupportedOSPlatform("linux")]
internal sealed class NativeDiscovery(string entry, OutputBinding output, ConfiguredModule owner)
{
    internal string Directory { get; } = Path.GetDirectoryName(entry) ?? throw new InvalidDataException("Missing runtime directory.");
    internal required RunKey BuildRun { get; init; }
    internal RunKey Run { get; private set; }
    internal required TraitMapping Mapping { get; init; }
    internal DiscoveryIntent Intent => new(BuildRun: BuildRun.Value, RuntimeDigest: output.Digest.Hex,
        PriorDiscoveries: FinalProposal is null ? null : [.. Publications],
        Module: owner.Project.Id, Assembly: _identity.FullName, Mapping: Mapping);
    private readonly AssemblyName _identity = AssemblyName.GetAssemblyName(entry);
    internal DiscoveryReceipt? Receipt { get; private set; }
    internal bool Unchanged() => output.Unchanged();
    internal ComparisonSummary? Summary { get; private set; }
    internal required MembershipComparison Observations { get; init; }
    internal required List<FrozenDiscovery> Publications { get; init; }
    internal (MembershipProposal Proposal, ComparisonScope Scope)? FinalProposal { get; init; }
    internal IReadOnlyList<DiscoveredOccurrence> Tests { get; private set; } = [];
    internal string Entry => "/module/" + Path.GetFileName(entry);
    internal string Assembly => _identity.Name ?? throw new InvalidDataException("Missing assembly identity.");

    internal string[] Arguments() =>
        [Entry, "--list-tests", "json", "--no-banner",
            "--config-file", "/settings/isolated.json", "--results-directory", "/tmp/results"];

    internal Sha256Digest Inspect(ReadOnlyMemory<byte> bytes, RunStore store)
    {
        using var scratch = LinuxPolicyFiles.OpenDirectory(store.Scratch);
        if (!RunInventory.MatchesDiscoveryResults(scratch))
        {
            throw new InvalidDataException("Discovery emitted an unexpected result artifact.");
        }
        Tests = DiscoveryReader.Read(bytes: bytes, owner: owner, assembly: _identity.FullName, mapping: Mapping);
        foreach (DiscoveredOccurrence test in Tests)
        {
            Observations.Add(test.Binding);
        }
        DurableFiles.Publish(store.Payload, DiscoveryReceipt.PayloadName, bytes.Span);
        Run = store.Key;
        Sha256Digest digest = Sha256Digest.Compute(bytes.Span);
        Publications.Add(new FrozenDiscovery(Run: Run.Value, Digest: digest.Hex, RuntimeDigest: output.Digest.Hex));
        if (FinalProposal is { } final)
        {
            Summary = final.Proposal.Publish(Observations, final.Scope, store.Payload);
        }
        Receipt = new DiscoveryReceipt(NativeDigest: digest.Hex, ChangesDigest: Summary?.Changes.Hex);
        return Summary?.Proposal ?? digest;
    }
}
