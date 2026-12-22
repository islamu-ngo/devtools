using System.Collections.Frozen;
using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Execution.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Documents;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Policy;

[SupportedOSPlatform("linux")]
internal sealed record ExecutionHost
{
    internal required string Store { get; init; }
    internal required PolicyLocation Location { get; init; }
    internal required Sha256Digest Sandbox { get; init; }
    internal required FrozenDictionary<ResourceKey, AuditRegistration> Checks { get; init; }
    internal required FrozenDictionary<ConfigurationKey, BuildRegistration> Builds { get; init; }
    internal required bool DelegatedCgroup { get; init; }
    internal ComparisonRegistration? Comparison { get; init; }

    internal static ExecutionHost? Bind(LocalHostDocument host, PolicyLocation location)
    {
        if (host.ExecutionHost is not ExecutionHostDocument document)
        {
            return null;
        }
        string store = document.Store;
        if (!Path.IsPathFullyQualified(store) || Path.TrimEndingDirectorySeparator(Path.GetFullPath(store)) != store ||
            store == "/" || Overlaps(store, host.Root) || Overlaps(store, location.Directory) ||
            !Sha256Digest.TryParse(document.BubblewrapSha256, out var sandbox) ||
            (document.Checks.IsEmpty && document.Builds.IsEmpty))
        {
            throw new JsonException("Invalid execution host.");
        }
        var keys = new DeclarationKeys(host.Repository);
        var checks = new Dictionary<ResourceKey, AuditRegistration>();
        foreach (AuditDocument check in document.Checks)
        {
            ResourceKey subject = keys.Resource(kind: ResourceKind.Audit, id: check.Id);
            if (!Sha256Digest.TryParse(check.CheckerSha256, out var checker) ||
                !checks.TryAdd(subject, new AuditRegistration(
                    Configuration: DeclarationKeys.Configuration(check.Configuration),
                    Profile: keys.Resource(kind: ResourceKind.Profile, id: check.Profile), Checker: checker)))
            {
                throw new JsonException("Missing or repeated audit binding.");
            }
        }
        var builds = new Dictionary<ConfigurationKey, BuildRegistration>();
        foreach (BuildDocument build in document.Builds)
        {
            if (!builds.TryAdd(DeclarationKeys.Configuration(build.Configuration), BuildRegistration.Bind(build)))
            {
                throw new JsonException("Duplicate build registration.");
            }
        }
        return new ExecutionHost
        {
            Store = store, Location = location, Sandbox = sandbox, Checks = checks.ToFrozenDictionary(),
            Builds = builds.ToFrozenDictionary(),
            Comparison = document.Comparison is null ? null : ComparisonRegistration.Bind(document.Comparison),
            DelegatedCgroup = document.DelegatedCgroup,
        };
    }

    internal ReadOnlyMemory<byte> ReadChecker(Sha256Digest expected)
    {
        using var root = LinuxPolicyFiles.OpenDirectory(Location.Directory);
        LinuxPolicyFiles.RequirePrivate(handle: root, owner: Location.Owner, protectedMount: false);
        PolicyFile file = LinuxPolicyFiles.Read(directory: root, name: expected.Hex + ".dll", policy: Location);
        if (Sha256Digest.Compute(file.Content.Span) != expected)
        {
            throw new IOException("Unapproved checker bytes.");
        }
        return file.Content;
    }

    private static bool Overlaps(string left, string right) =>
        left == right || left.StartsWith(right + "/", StringComparison.Ordinal) ||
        right.StartsWith(left + "/", StringComparison.Ordinal);
}
