using System.Runtime.Versioning;
using DevTools.Core.Identity;
using DevTools.Execution.Evidence;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Journal;

/// <summary>Re-evaluate the exact physical selection from sealed inputs, never from a current checkout or fresh launch.</summary>
[SupportedOSPlatform("linux")]
internal sealed record AssertionRecovery(DiscoveryIntent Source, DiscoveredOccurrence[] Selected)
{
    internal static AssertionRecovery? ReadPeer(RecoveredRun discovery)
    {
        RunIntent origin = discovery.Intent;
        if (origin.Discovery is not { } source || discovery.Rows is not { } rows || origin.Obligations is not { } obligations)
        {
            return null;
        }

        var required = obligations.ToLookup(item => item.Occurrence, StringComparer.Ordinal);
        var selected = rows.Where(row => required.Contains(row.Binding.Observation.Occurrence.Value))
            .OrderBy(row => row.Uid, StringComparer.Ordinal).ToArray();
        if (selected.Length != required.Count || !NativeUid.IsSupportedBatch(selected) ||
            selected.Any(row => required[row.Binding.Observation.Occurrence.Value].Any(edge =>
                edge.Scenario != row.Binding.Primary.Id && !row.Binding.Secondary.Any(label => label.Id == edge.Scenario))))
        {
            return null;
        }
        return new AssertionRecovery(Source: source, Selected: selected);
    }

    internal bool Matches(string path, RecoveredRun assertion)
    {
        if (Source.SimpleName is not string assembly)
        {
            return false;
        }
        var native = NativePublication.Read(Path.Combine(path, "scratch"), assembly);
        if (assertion.Receipt.Assertion is not { } receipt)
        {
            // A cancelled child may publish nothing. A present but unreadable publication is not absence.
            return assertion.Receipt.OutputBinding is null && native is null;
        }
        // A bad stream can disqualify an exact inventory. The reverse can never establish clean transport.
        if (native is null || (receipt.CleanTransport && !native.ExactArtifacts) || assertion.Receipt.ExitCode is not int exit)
        {
            return false;
        }
        using var root = LinuxPolicyFiles.OpenDirectory(path);
        using var payload = LinuxPolicyFiles.Child(root, "payload");
        var report = LinuxPolicyFiles.ReadPrivate(payload, AssertionReceipt.PayloadName, CompanionReader.MaximumBytes);
        if (!report.Span.SequenceEqual(native.Bytes.Span) || Sha256Digest.Compute(report.Span).Hex != assertion.Receipt.OutputBinding)
        {
            return false;
        }
        CompanionInspection inspection = CompanionReader.Read(bytes: report, expected: Selected,
            mapping: Source.Mapping, assembly: assembly, started: assertion.Intent.Created,
            finished: assertion.Receipt.Finished, exitCode: exit, publications: new HashSet<Guid>());
        return inspection.Bound && inspection.Publication == receipt.Publication &&
            inspection.WithTransport(receipt.CleanTransport) == receipt.Decision;
    }

}
