using System.Collections.Frozen;
using System.Globalization;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;

namespace DevTools.Tests.Policy;

[SupportedOSPlatform("linux")]
internal sealed class PolicyExample
{
    private const UnixFileMode _privateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    internal PolicyExample()
    {
        string fixtures = Path.Combine(AppContext.BaseDirectory, "PolicyCorpus.json");
        JsonNode corpus = JsonNode.Parse(File.ReadAllBytes(fixtures)) ?? throw new InvalidDataException();
        Repository = corpus["repository"]!.AsObject();
        Requirements = corpus["requirements"]!.AsObject();
        Approval = corpus["approval"]!.AsObject();
        Workspace = Directory.CreateTempSubdirectory("policy-").FullName;
        Checkout = Directory.CreateDirectory(Path.Combine(Workspace, "checkout")).FullName;
        PolicyDirectory = Directory.CreateDirectory(Path.Combine(Workspace, "review")).FullName;
        File.SetUnixFileMode(PolicyDirectory, _privateFile | UnixFileMode.UserExecute);
        Location = PolicyLocation.Local(PolicyDirectory);
        string declarations = Directory.CreateDirectory(Path.Combine(Checkout, ".islamu", "devtools")).FullName;
        RepositoryFile = Path.Combine(declarations, "repository.json");
        RequirementsFile = Path.Combine(declarations, "requirements.json");
        ApprovalFile = Path.Combine(PolicyDirectory, "approval.json");
        File.WriteAllText(RepositoryFile, Repository.ToJsonString());
        File.WriteAllText(RequirementsFile, Requirements.ToJsonString());
        Root = RepositoryRoot.Bind(provisionedRoots: [Checkout], invocationDirectory: Checkout);

        Approval["repositoryDigest"] = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(RepositoryFile)));
        Approval["requirementsDigest"] = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(RequirementsFile)));
        Approval["rootIdentity"] = Root.Identity.Hex;
        WriteApproval();

        if (!ResourceKey.TryCreate(repository: "sample", kind: ResourceKind.Repository, id: "sample", key: out var repository) ||
            !TrustedBase.TryCreate(reference: "origin/main", revision: "0123456789abcdef0123456789abcdef01234567", identity: out var identity) ||
            !OwnerRole.TryCreate(value: "review-board", role: out var role) ||
            !ProducerKey.TryCreate(value: "native-tests", key: out var producer) ||
            !ConfigurationKey.TryCreate(value: "basic", key: out var basic))
        {
            throw new InvalidDataException("Invalid independent host fixture.");
        }

        Host = new HostRestrictions
        {
            Binding = new PolicyBinding
            {
                Authority = AuthorityTier.Local, Repository = repository, Base = identity,
                Producer = producer, Reviewer = role, RootIdentity = Root.Identity,
            },
            Generation = Sha256Digest.Compute("fixture-host"u8),
            MaximumRevocationAge = TimeSpan.FromMinutes(5),
            Limits = new ResourceLimits(MemoryMiB: 512, Timeout: TimeSpan.FromSeconds(60)),
            PermittedEffects = new Dictionary<ConfigurationKey, FrozenSet<PlannedEffect>>
            {
                [basic] = new[] { PlannedEffect.Build, PlannedEffect.Discover, PlannedEffect.Assert }.ToFrozenSet(),
            }.ToFrozenDictionary(),
            RegisteredAudits = FrozenDictionary<ResourceKey, AuditRegistration>.Empty,
        };
    }

    internal string Workspace { get; }
    internal string Checkout { get; }
    internal string PolicyDirectory { get; }
    internal string RepositoryFile { get; }
    internal string RequirementsFile { get; }
    internal string ApprovalFile { get; }
    internal JsonObject Repository { get; }
    internal JsonObject Requirements { get; }
    internal JsonObject Approval { get; }
    internal PolicyClock Clock { get; } = new();
    internal RepositoryRoot Root { get; }
    internal PolicyLocation Location { get; }
    internal HostRestrictions Host { get; set; }
    internal PolicyReader Reader => new(host: Host, clock: Clock);

    internal void WriteApproval()
    {
        File.WriteAllText(ApprovalFile, Approval.ToJsonString());
        File.SetUnixFileMode(ApprovalFile, _privateFile);
    }

    internal PolicySnapshot Read() => Reader.Read(root: Root, location: Location);

    internal static ResolvedRequest Select(PolicySnapshot snapshot)
    {
        if (!SubjectSelector.TryCreate(operation: OperationKey.Verify, name: "validation", selector: out var selector))
        {
            throw new InvalidDataException();
        }

        var request = new SelectionRequest { Subject = selector, Strength = SelectionStrength.Verified };
        return snapshot.Selection.Resolve(request) switch
        {
            ResolvedRequest result => result,
            SelectionProblem problem => throw new InvalidDataException($"Missing expected selection: {problem.Reason}"),
        };
    }

    internal PolicyDecision Inspect()
    {
        PolicySnapshot snapshot = Read();
        return snapshot.Inspect(Select(snapshot));
    }

    internal static PolicyIssue Blocked(PolicyDecision decision) => decision switch
    {
        PolicyBlocked block => block.Reason,
        PolicyReviewed => throw new InvalidDataException("Unexpected reviewed disposition."),
    };

    // Linux reports real, effective, saved and filesystem UIDs in that order.
    // Read the worker's own namespace independently of the production native adapter.
    internal static uint EffectiveUserId()
    {
        string line = File.ReadLines("/proc/self/status").Single(row => row.StartsWith("Uid:", StringComparison.Ordinal));
        string[] ids = line["Uid:".Length..].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return uint.Parse(ids[1], NumberStyles.None, CultureInfo.InvariantCulture);
    }

    internal static CustodyIssue CustodyRefusal(PolicyExample sample, PolicyLocation location)
    {
        try
        {
            sample.Reader.Read(root: sample.Root, location: location);
        }
        catch (PolicyCustodyException refusal)
        {
            return refusal.Issue;
        }

        throw new InvalidDataException("A protected policy location was admitted without the required custody.");
    }

    internal static bool Refuses<TException>(Action operation) where TException : Exception
    {
        try
        {
            operation();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }
}
