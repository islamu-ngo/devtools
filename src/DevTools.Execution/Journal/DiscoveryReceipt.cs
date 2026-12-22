using System.Runtime.Versioning;
using DevTools.Core.Identity;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;
using Microsoft.Win32.SafeHandles;

namespace DevTools.Execution.Journal;

internal sealed record DiscoveryReceipt(string NativeDigest, string? ChangesDigest)
{
    [SupportedOSPlatform("linux")]
    internal bool Matches(SafeFileHandle payload, DiscoveryIntent intent, string outputBinding)
    {
        if (!MatchesFile("discovery.json", NativeDigest, DiscoveryReader.MaximumBytes))
        {
            return false;
        }
        return intent.Final
            ? ChangesDigest is not null && MatchesFile("changes.json", ChangesDigest, 4 * PolicyDocument.MaximumBytes) &&
                MatchesFile("membership.json", outputBinding, PolicyDocument.MaximumBytes)
            : ChangesDigest is null && outputBinding == NativeDigest;

        bool MatchesFile(string name, string expected, int maximumBytes)
        {
            PolicyFile file = LinuxPolicyFiles.Read(directory: payload, name: name, maximumBytes: maximumBytes);
            return Sha256Digest.Compute(file.Content.Span).Hex == expected;
        }
    }
}
