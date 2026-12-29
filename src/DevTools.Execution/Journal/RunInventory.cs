using System.Runtime.Versioning;
using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Execution.Builds;
using DevTools.Execution.Custody;
using DevTools.Execution.Membership;
using DevTools.Execution.Operations;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;
using Microsoft.Win32.SafeHandles;

namespace DevTools.Execution.Journal;

/// <summary>Only the files produced by this operation may accompany its receipt.</summary>
[SupportedOSPlatform("linux")]
internal static class RunInventory
{
    // Discovery publishes through stdout only. Its designated results directory must stay empty.
    internal static bool MatchesDiscoveryResults(SafeFileHandle scratch)
    {
        using var results = LinuxPolicyFiles.Child(scratch, "results");
        LinuxFileStatus before = LinuxPolicyFiles.Status(results);
        return before.Owner == LinuxPolicyNative.EffectiveUser() && before.Mount == LinuxPolicyFiles.Status(scratch).Mount &&
            !Entries(results).Any() && before.SameVersion(LinuxPolicyFiles.Status(results));
    }

    internal static bool MatchesPayload(SafeFileHandle payload, RunIntent intent, RunReceipt receipt)
    {
        HashSet<string> expected = intent.InspectedCompletion switch
        {
            ExecutionCompletion.ReviewConfirmed => ["checker.dll", "checker.runtimeconfig.json"],
            ExecutionCompletion.BuildInspected => [".worker-passwd", "source"],
            ExecutionCompletion.DiscoveryInspected or ExecutionCompletion.AssertionsInspected => [".worker-passwd", "isolated.json"],
            _ => throw new InvalidDataException("Unknown operation payload."),
        };
        if (intent.RequiresDeclarations)
        {
            expected.Add("repository.json");
            expected.Add("requirements.json");
        }
        if (receipt.Assertion is not null)
        {
            expected.Add(AssertionReceipt.PayloadName);
        }
        if (receipt.Discovery is { } discovery)
        {
            expected.Add(DiscoveryReceipt.PayloadName);
            if (discovery.ChangesDigest is not null)
            {
                expected.Add("membership.json");
                expected.Add("changes.json");
                if (intent.Comparison?.Reference is not null)
                {
                    expected.Add("reference.json");
                }
            }
        }

        // A pending publication, even beside the final bytes, is not a completed transaction.
        LinuxFileStatus before = LinuxPolicyFiles.Status(payload);
        foreach (var item in Entries(payload))
        {
            if (!expected.Remove(item.Name) || item.LinkTarget is not null ||
                (item is DirectoryInfo) != (item.Name == "source"))
            {
                return false;
            }
            if (item.Name == "source")
            {
                using var source = LinuxPolicyFiles.Child(payload, item.Name);
                if (intent.Build is not { } build || !MatchesSource(source, build, before.Mount))
                {
                    return false;
                }
            }
            else if (item.Name is ".worker-passwd" or "isolated.json" or "checker.dll" or "checker.runtimeconfig.json")
            {
                var content = LinuxPolicyFiles.ReadPrivate(payload, item.Name);
                if ((item.Name == "isolated.json" && !content.Span.SequenceEqual("{}"u8)) ||
                    (item.Name == ".worker-passwd" && !content.Span.SequenceEqual(LinuxSandbox.WorkerAccount())) ||
                    (item.Name == "checker.runtimeconfig.json" && !content.Span.SequenceEqual(OperationInputs.CheckerRuntime)) ||
                    (item.Name == "checker.dll" && Sha256Digest.Compute(content.Span).Hex != intent.Checker))
                {
                    return false;
                }
            }
        }
        return expected.Count == 0 && before.SameVersion(LinuxPolicyFiles.Status(payload));
    }

    // Generate the complete finite set of allowed paths before inspecting the directory.
    // Generated SDK outputs belong to scratch, never to the immutable source tree.
    private static bool MatchesSource(SafeFileHandle source, BuildIntent build, ulong mount)
    {
        var files = new Dictionary<string, string>(build.Inputs, StringComparer.Ordinal);
        foreach (var (archive, pin) in build.Packages)
        {
            files.Add(DiscoveryProfile.FeedDirectory + "/" + archive, pin);
        }
        var directories = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in files.Keys)
        {
            string? parent = Path.GetDirectoryName(file);
            while (!string.IsNullOrEmpty(parent) && directories.Add(parent))
            {
                parent = Path.GetDirectoryName(parent);
            }
        }
        int remaining = InputSnapshot.MaximumBytes;
        byte[] buffer = new byte[64 * 1024];
        return Check(source, prefix: "") && files.Count == 0 && directories.Count == 0;

        bool Check(SafeFileHandle directory, string prefix)
        {
            LinuxFileStatus before = LinuxPolicyFiles.Status(directory);
            LinuxPolicyFiles.RequirePrivate(before, LinuxPolicyNative.EffectiveUser());
            if (before.Mount != mount)
            {
                return false;
            }
            foreach (var item in Entries(directory))
            {
                string path = prefix + item.Name;
                if (item.LinkTarget is not null)
                {
                    return false;
                }
                if (item is DirectoryInfo)
                {
                    if (!directories.Remove(path))
                    {
                        return false;
                    }
                    using var child = LinuxPolicyFiles.Child(directory, item.Name);
                    if (!Check(child, path + "/"))
                    {
                        return false;
                    }
                    continue;
                }
                if (!files.Remove(path, out string? digest))
                {
                    return false;
                }
                bool archive = prefix == DiscoveryProfile.FeedDirectory + "/";
                int limit = archive ? ProducerFeed.MaximumArchiveBytes : Math.Min(remaining, PolicyDocument.MaximumBytes);
                if (path == "global.json")
                {
                    // Interpret exactly the private bytes whose digest is committed by the build.
                    var pin = LinuxPolicyFiles.ReadPrivate(directory, item.Name, limit);
                    if (Sha256Digest.Compute(pin.Span).Hex != digest || !InputSnapshot.MatchesSdk(pin, build.ConsumerSdk))
                    {
                        return false;
                    }
                    remaining -= pin.Length;
                    continue;
                }
                PolicyFingerprint file = LinuxPolicyFiles.FingerprintPrivate(directory, item.Name, maximumBytes: limit, buffer: buffer);
                if (file.Digest.Hex != digest)
                {
                    return false;
                }
                if (!archive)
                {
                    remaining -= checked((int)file.Status.Length);
                }
            }
            return before.SameVersion(LinuxPolicyFiles.Status(directory));
        }
    }

    internal static IEnumerable<FileSystemInfo> Entries(SafeFileHandle directory) =>
        new DirectoryInfo(FormattableString.Invariant($"/proc/self/fd/{directory.DangerousGetHandle()}")).EnumerateFileSystemInfos();
}
