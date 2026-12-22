using System.Collections.Frozen;
using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Policy.Documents;
using DevTools.Execution.Policy.Files;
using Microsoft.Win32.SafeHandles;

namespace DevTools.Execution.Policy;

/// <summary>One local workstation binding. This path cannot select or impersonate the protected tier.</summary>
[SupportedOSPlatform("linux")]
public sealed class LocalProvisioning(TimeProvider clock)
{
    public PolicySnapshot Inspect(string invocationDirectory, string? requested)
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!Path.IsPathFullyQualified(home))
        {
            throw new IOException("Missing local profile.");
        }

        var location = PolicyLocation.Local(Path.Combine(home, ".config", "islamu", "devtools"));
        PolicyFile file = ReadHost(location);
        LocalHostDocument document = PolicyDocument.Read(bytes: file.Content, contract: PolicyJsonContext.Default.LocalHostDocument);
        var root = RepositoryRoot.Bind(provisionedRoots: [document.Root], invocationDirectory: invocationDirectory, requested: requested);
        ExecutionHost? execution = ExecutionHost.Bind(host: document, location: location);
        HostRestrictions host = Bind(document: document, identity: root.Identity,
            generation: Sha256Digest.Compute(file.Content.Span), execution: execution);
        var reader = new PolicyReader(host: host, clock: clock);
        var fingerprint = new PolicyFingerprint(Status: file.Status, Digest: host.Generation);
        return reader.ReadSnapshot(root: root, location: location, hostFingerprint: fingerprint, execution: execution);
    }

    internal static PolicyFile ReadHost(PolicyLocation location)
    {
        using SafeFileHandle directory = LinuxPolicyFiles.OpenDirectory(location.Directory);
        LinuxPolicyFiles.RequirePrivate(handle: directory, owner: location.Owner, protectedMount: false);
        return LinuxPolicyFiles.Read(directory: directory, name: "host.json", policy: location);
    }

    private static HostRestrictions Bind(LocalHostDocument document, Sha256Digest identity, Sha256Digest generation, ExecutionHost? execution)
    {
        var limits = new ResourceLimits(
            MemoryMiB: document.Limits.MemoryMiB, Timeout: TimeSpan.FromSeconds(document.Limits.TimeoutSeconds));
        if (document.SchemaVersion != 1 || document.MaximumRevocationSeconds <= 0 || !limits.IsValid ||
            !TrustedBase.TryCreate(reference: document.BaseReference, revision: document.BaseRevision, identity: out var trustedBase) ||
            !ProducerKey.TryCreate(value: document.Producer, key: out var producer))
        {
            throw new JsonException("Invalid host policy.");
        }

        var permissions = new Dictionary<ConfigurationKey, FrozenSet<PlannedEffect>>();
        foreach (PermissionDocument permission in document.Permissions)
        {
            FrozenSet<PlannedEffect> effects = permission.Effects.Select(ConfigurationReader.Effect).ToFrozenSet();
            if (effects.Count == 0 || effects.Count != permission.Effects.Length ||
                !permissions.TryAdd(DeclarationKeys.Configuration(permission.Configuration), effects))
            {
                throw new JsonException("Invalid permission.");
            }
        }

        return new HostRestrictions
        {
            Binding = new PolicyBinding
            {
                Authority = AuthorityTier.Local,
                Repository = new DeclarationKeys(document.Repository).Resource(kind: ResourceKind.Repository, id: document.Repository),
                RootIdentity = identity,
                Base = trustedBase,
                Producer = producer,
                Reviewer = DeclarationKeys.Owner(document.Reviewer),
            },
            Generation = generation,
            Limits = limits,
            MaximumRevocationAge = TimeSpan.FromSeconds(document.MaximumRevocationSeconds),
            PermittedEffects = permissions.ToFrozenDictionary(),
            RegisteredAudits = execution?.Checks ?? FrozenDictionary<ResourceKey, AuditRegistration>.Empty,
        };
    }
}
