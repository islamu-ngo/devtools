using System.Runtime.Versioning;
using DevTools.Core.Identity;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Membership;

/// <summary>Capture only the six externally pinned packages, never a user's NuGet cache.</summary>
[SupportedOSPlatform("linux")]
internal sealed class ProducerFeed
{
    internal const int MaximumArchiveBytes = 8 * 1024 * 1024;
    private readonly Dictionary<string, ReadOnlyMemory<byte>> _archives = new(StringComparer.Ordinal);
    internal IReadOnlyDictionary<string, Sha256Digest> Pins { get; }

    internal ProducerFeed(PolicyLocation location, ComparisonRegistration registration)
    {
        Pins = registration.Packages;
        using var root = LinuxPolicyFiles.OpenDirectory(location.Directory);
        LinuxPolicyFiles.RequirePrivate(root, location.Owner, protectedMount: false);
        using var feed = LinuxPolicyFiles.Child(root, "packages");
        LinuxPolicyFiles.RequirePrivate(feed, location.Owner, protectedMount: false);
        foreach (var (name, expected) in registration.Packages)
        {
            PolicyFile package = LinuxPolicyFiles.Read(directory: feed, name: name, policy: location, maximumBytes: MaximumArchiveBytes);
            if (Sha256Digest.Compute(package.Content.Span) != expected)
            {
                throw new IOException("Unapproved producer archive.");
            }
            _archives.Add(name, package.Content);
        }
    }

    internal void Materialize(string payload)
    {
        string feed = DurableFiles.CreateDirectory(payload, DiscoveryProfile.FeedDirectory);
        foreach (var (name, bytes) in _archives)
        {
            DurableFiles.Publish(feed, name, bytes.Span);
        }
    }
}
