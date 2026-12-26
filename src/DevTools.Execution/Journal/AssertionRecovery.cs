using System.Reflection;
using System.Runtime.Versioning;
using DevTools.Core.Catalog;
using DevTools.Core.Evidence;
using DevTools.Core.Identity;
using DevTools.Execution.Evidence;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Journal;

/// <summary>Re-evaluate the exact physical selection from sealed inputs, never from a current checkout or fresh launch.</summary>
[SupportedOSPlatform("linux")]
internal static class AssertionRecovery
{
    internal static bool Matches(string path, RecoveredRun assertion, string sourcePath, RecoveredRun discovery)
    {
        RunIntent origin = discovery.Intent;
        if (assertion.Intent.Assertion is not { } batch || origin.Discovery is not { } source ||
            origin.Build is not { } build || !source.Mapping.IsValid ||
            !ResourceKey.TryCreate(origin.Repository, ResourceKind.Project, source.Module, out var project) ||
            !ResourceKey.TryCreate(origin.Repository, ResourceKind.Framework, build.Framework, out var framework) ||
            !ResourceKey.TryCreate(origin.Repository, ResourceKind.Profile, origin.Profile, out var profile))
        {
            return false;
        }

        ReadOnlyMemory<byte> bytes = Payload(sourcePath, "discovery.json", DiscoveryReader.MaximumBytes);
        if (Sha256Digest.Compute(bytes.Span).Hex != batch.DiscoveryDigest)
        {
            return false;
        }
        var owner = new ConfiguredModule(Project: project, Framework: framework, Profile: profile);
        var rows = DiscoveryReader.Read(bytes, owner, source.Assembly, source.Mapping).ToDictionary(row => row.Uid, StringComparer.Ordinal);
        if (!batch.Uids.All(rows.ContainsKey))
        {
            return false;
        }
        if (assertion.Receipt.Assertion is not { } receipt)
        {
            return assertion.Receipt.OutputBinding is null;
        }
        ReadOnlyMemory<byte> report = Payload(path, "assertions.json", CompanionReader.MaximumBytes);
        if (Sha256Digest.Compute(report.Span).Hex != assertion.Receipt.OutputBinding ||
            new AssemblyName(source.Assembly).Name is not string assembly || assertion.Receipt.ExitCode is not int exit)
        {
            return false;
        }
        EvidenceDecision decision = CompanionReader.Read(bytes: report, expected: [.. batch.Uids.Select(uid => rows[uid])],
            mapping: source.Mapping, assembly: assembly, started: assertion.Intent.Created,
            finished: assertion.Receipt.Finished, exitCode: exit, publications: new HashSet<Guid>(), publication: out Guid publication);
        if (!receipt.CleanTransport && decision == EvidenceDecision.Clean)
        {
            decision = EvidenceDecision.Incomplete;
        }
        return publication == receipt.Publication && decision == receipt.Decision;
    }

    private static ReadOnlyMemory<byte> Payload(string run, string name, int maximum)
    {
        using var root = LinuxPolicyFiles.OpenDirectory(run);
        using var payload = LinuxPolicyFiles.Child(root, "payload");
        return LinuxPolicyFiles.Read(directory: payload, name: name, maximumBytes: maximum).Content;
    }
}
