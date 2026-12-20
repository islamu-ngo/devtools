using System.Collections.Frozen;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
using static DevTools.Tests.Policy.PolicyExample;

namespace DevTools.Tests.Policy;

[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class PolicyTests
{
    [Test, Property("Case", "declarations-not-permission")]
    public async Task DefaultSelectionCannotSupplyExternalReviewAsync()
    {
        var sample = new PolicyExample();
        PolicySnapshot unreviewed = sample.Reader.Read(root: sample.Root, location: null);
        ResolvedRequest choice = Select(unreviewed);
        await Assert.That(choice.Plan.Selected.Key.Value).IsEqualTo("basic");
        await Assert.That(choice.Plan.Owners.Single().Project.Id).IsEqualTo("checks");
        await Assert.That(choice.Plan.Edges.Select(edge => edge.Scenario.Id)).IsEquivalentTo(["settings.valid", "settings.missing"]);
        await Assert.That(Blocked(unreviewed.Inspect(choice))).IsEqualTo(PolicyIssue.MissingApproval);
        await Assert.That(Directory.EnumerateFiles(sample.Checkout, "*", SearchOption.AllDirectories))
            .IsEquivalentTo([sample.RepositoryFile, sample.RequirementsFile]);
    }

    [Test, Property("Case", "bounded-policy-json")]
    public async Task ExactLimitAcceptedButExtraBytesAndDepthRefusedAsync()
    {
        var sample = new PolicyExample();
        string json = sample.Repository.ToJsonString();
        File.WriteAllText(sample.RepositoryFile, json.PadRight(1_048_576));
        await Assert.That(Blocked(sample.Inspect())).IsEqualTo(PolicyIssue.DeclarationDrift);
        File.AppendAllText(sample.RepositoryFile, " ");
        await Assert.That(Refuses<IOException>(() => sample.Read())).IsTrue();
        File.WriteAllText(sample.RepositoryFile, new string('[', 33) + "{}" + new string(']', 33));
        await Assert.That(Refuses<InvalidDataException>(() => sample.Read())).IsTrue();
    }

    [Test, Property("Case", "strict-policy-json")]
    public async Task DuplicateAndUnknownPropertiesAreNotIgnoredAsync()
    {
        var sample = new PolicyExample();
        string json = sample.Repository.ToJsonString();
        foreach (string declaration in new[]
        {
            "\"schemaVersion\":2", "\"SchemaVersion\":1", "\"command\":\"not-permitted\"", "\"traits\":null",
        })
        {
            File.WriteAllText(sample.RepositoryFile, json.Insert(1, declaration + ","));
            await Assert.That(Refuses<InvalidDataException>(() => sample.Read())).IsTrue();
        }
        File.WriteAllText(sample.RepositoryFile, json.Replace("\"memoryMiB\":512", "\"memoryMiB\":1,\"memoryMiB\":512", StringComparison.Ordinal));
        await Assert.That(Refuses<InvalidDataException>(() => sample.Read())).IsTrue();
    }

    [Test, Property("Case", "typed-policy-edges")]
    public async Task UnknownConsumersAndBrokenObligationsCannotResolveAsync()
    {
        var sample = new PolicyExample();
        JsonNode edge = sample.Requirements["claims"]![0]!["alternatives"]![0]!["obligations"]![0]!;
        edge["module"] = "app";
        File.WriteAllText(sample.RequirementsFile, sample.Requirements.ToJsonString());
        await Assert.That(Refuses<InvalidDataException>(() => sample.Read())).IsTrue();
        edge["module"] = "foreign";
        File.WriteAllText(sample.RequirementsFile, sample.Requirements.ToJsonString());
        await Assert.That(Refuses<InvalidDataException>(() => sample.Read())).IsTrue();
        edge["module"] = "checks";
        sample.Requirements["repository"] = "foreign";
        File.WriteAllText(sample.RequirementsFile, sample.Requirements.ToJsonString());
        await Assert.That(Refuses<InvalidDataException>(() => sample.Read())).IsTrue();
    }

    [Test, Property("Case", "policy-root")]
    public async Task NestedConflictingForeignAndAliasedRootsAreRefusedAsync()
    {
        var sample = new PolicyExample();
        string child = Directory.CreateDirectory(Path.Combine(sample.Checkout, "child")).FullName;
        RepositoryRoot Bind(string directory) =>
            RepositoryRoot.Bind(provisionedRoots: [sample.Checkout], invocationDirectory: directory);
        await Assert.That(Bind(child).Identity).IsEqualTo(sample.Root.Identity);
        await Assert.That(Refuses<IOException>(() => Bind(sample.Workspace))).IsTrue();
        await Assert.That(Refuses<IOException>(() => RepositoryRoot.Bind([sample.Checkout, child], child))).IsTrue();
        string alias = Directory.CreateSymbolicLink(Path.Combine(sample.Workspace, "alias"), sample.Checkout).FullName;
        await Assert.That(Refuses<IOException>(() => RepositoryRoot.Bind([alias], alias))).IsTrue();
        Directory.CreateDirectory(Path.Combine(child, ".config"));
        File.WriteAllText(Path.Combine(child, ".config", "dotnet-tools.json"), "{}");
        await Assert.That(Refuses<IOException>(() => Bind(child))).IsTrue();
    }

    [Test, Property("Case", "linked-policy")]
    public async Task DeclarationAndApprovalLinksAreNeverFollowedAsync()
    {
        foreach (bool external in new[] { true, false })
        {
            var sample = new PolicyExample();
            string path = external ? sample.ApprovalFile : sample.RepositoryFile;
            string outside = Path.Combine(sample.Workspace, "untrusted.json");
            File.Move(path, outside);
            File.CreateSymbolicLink(path, outside);
            await Assert.That(Refuses<IOException>(() => sample.Read())).IsTrue();
        }
    }

    [Test, Property("Case", "local-policy")]
    public async Task LocalReviewCannotBecomeProtectedOrProveMembershipAsync()
    {
        var sample = new PolicyExample();
        var local = (PolicyReviewed)sample.Inspect();
        await Assert.That(local.Authority).IsEqualTo(AuthorityTier.Local);
        await Assert.That(local.Membership).IsEqualTo(MembershipKnowledge.Unknown);
        sample.Approval["authority"] = "protected";
        sample.WriteApproval();
        await Assert.That(Blocked(sample.Inspect())).IsEqualTo(PolicyIssue.AuthorityMismatch);
    }

    [Test, Property("Case", "approval-custody")]
    public async Task CandidateOrWritableProtectedLocationCannotSupplyApprovalAsync()
    {
        var sample = new PolicyExample();
        var inside = PolicyLocation.Local(sample.Checkout);
        await Assert.That(Refuses<UnauthorizedAccessException>(() => sample.Reader.Read(root: sample.Root, location: inside))).IsTrue();
        await Assert.That(sample.Inspect() is PolicyReviewed).IsTrue();

        uint owner = EffectiveUserId();
        sample.Host = sample.Host with { Binding = sample.Host.Binding with { Authority = AuthorityTier.Protected } };
        sample.Approval["authority"] = "protected";
        sample.WriteApproval();
        await Assert.That(Refuses<UnauthorizedAccessException>(() => sample.Read())).IsTrue();

        const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        await Assert.That(File.GetUnixFileMode(sample.PolicyDirectory)).IsEqualTo(PrivateFile | UnixFileMode.UserExecute);
        await Assert.That(File.GetUnixFileMode(sample.ApprovalFile)).IsEqualTo(PrivateFile);

        var wrongOwner = PolicyLocation.Protected(path: sample.PolicyDirectory, provisionedOwner: owner ^ 1u);
        await Assert.That(CustodyRefusal(sample: sample, location: wrongOwner)).IsEqualTo(CustodyIssue.OwnerMismatch);

        var writable = PolicyLocation.Protected(path: sample.PolicyDirectory, provisionedOwner: owner);
        await Assert.That(CustodyRefusal(sample: sample, location: writable)).IsEqualTo(CustodyIssue.WritableMount);
    }

    [Test, Property("Case", "policy-generation")]
    public async Task ChangedDeclarationOrPolicyInvalidatesEarlierSelectionAsync()
    {
        var sample = new PolicyExample();
        PolicySnapshot initial = sample.Read();
        ResolvedRequest original = Select(initial);
        await Assert.That(initial.Inspect(original) is PolicyReviewed).IsTrue();
        sample.Approval["validUntil"] = "2026-12-31T23:59:59Z";
        sample.WriteApproval();
        PolicyDecision retainedApproval = initial.Inspect(original);
        PolicySnapshot renewed = sample.Read();
        ResolvedRequest current = Select(renewed);
        await Assert.That(current.Reference == original.Reference).IsFalse();
        await Assert.That(Blocked(renewed.Inspect(original))).IsEqualTo(PolicyIssue.SelectionDrift);
        sample.Requirements["claims"]![0]!["alternatives"]![0]!["obligations"]!.AsArray().RemoveAt(1);
        File.WriteAllText(sample.RequirementsFile, sample.Requirements.ToJsonString());
        await Assert.That(Blocked(sample.Inspect())).IsEqualTo(PolicyIssue.DeclarationDrift);
        PolicyDecision retainedRequirements = renewed.Inspect(current);
        await Assert.That(new[] { retainedApproval, retainedRequirements }.OfType<PolicyReviewed>()).IsEmpty();
        await Assert.That(Blocked(retainedApproval)).IsEqualTo(PolicyIssue.SelectionDrift);
        await Assert.That(Blocked(retainedRequirements)).IsEqualTo(PolicyIssue.DeclarationDrift);
    }

    [Test, Property("Case", "policy-expiry")]
    public async Task ValidityAndRevocationHaveIndependentDeadlinesAsync()
    {
        var sample = new PolicyExample();
        PolicySnapshot snapshot = sample.Read();
        ResolvedRequest selection = Select(snapshot);
        sample.Clock.Now = sample.Clock.Now.AddMinutes(5);
        await Assert.That(Blocked(snapshot.Inspect(selection))).IsEqualTo(PolicyIssue.StaleRevocation);
        sample.Clock.Now = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await Assert.That(Blocked(snapshot.Inspect(selection))).IsEqualTo(PolicyIssue.StaleApproval);
    }

    [Test, Property("Case", "policy-restrictions")]
    public async Task ResourceAndEffectCeilingsDoNotChangeSubjectAsync()
    {
        var sample = new PolicyExample();
        HostRestrictions original = sample.Host;
        sample.Host = original with { Limits = original.Limits with { MemoryMiB = 511 } };
        await Assert.That(Blocked(sample.Inspect())).IsEqualTo(PolicyIssue.LimitExceeded);
        sample.Host = original with
        {
            PermittedEffects = original.PermittedEffects.ToFrozenDictionary(
                item => item.Key, item => item.Value.Where(effect => effect != PlannedEffect.Assert).ToFrozenSet()),
        };
        await Assert.That(Blocked(sample.Inspect())).IsEqualTo(PolicyIssue.EffectDenied);
        await Assert.That(Select(sample.Read()).Plan.Selected.Key.Value).IsEqualTo("basic");
    }

    [Test, Property("Case", "policy-binding")]
    public async Task ReviewerBaseProducerAndRootMustMatchAsync()
    {
        var sample = new PolicyExample();
        foreach (string field in new[] { "reviewer", "baseReference", "producer", "rootIdentity" })
        {
            string original = sample.Approval[field]!.GetValue<string>();
            sample.Approval[field] = field == "rootIdentity" ? new string('1', 64) : "other";
            sample.WriteApproval();
            await Assert.That(Blocked(sample.Inspect())).IsEqualTo(PolicyIssue.BindingMismatch);
            sample.Approval[field] = original;
        }
    }

    [Test, Property("Case", "trait-mapping")]
    public async Task OnlyDistinctDeclarativeTraitNamesAreAcceptedAsync()
    {
        var sample = new PolicyExample();
        sample.Repository["traits"]!["claim"] = "feature.name";
        File.WriteAllText(sample.RepositoryFile, sample.Repository.ToJsonString());
        await Assert.That(sample.Read().Declarations.Traits.Claim).IsEqualTo("feature.name");
        foreach (string invalid in new[] { "ISLAMU.SCENARIO", "../file", "key=value", "call()" })
        {
            sample.Repository["traits"]!["claim"] = invalid;
            File.WriteAllText(sample.RepositoryFile, sample.Repository.ToJsonString());
            await Assert.That(Refuses<InvalidDataException>(() => sample.Read())).IsTrue();
        }
    }
}
