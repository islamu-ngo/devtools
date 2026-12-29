using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Tests.Catalog;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Requests;

[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class RequestTests
{
    private static readonly string[] _betaClaims = ["beta.login", "shared.access"];
    private static readonly string[] _linuxProviders = ["postgresql"];
    private static readonly string[] _loginClaims = ["alpha.login", "beta.login"];

    [Test, Property("Case", "static-help")]
    public async Task HelpAndVersionNeedNoRepositoryAndRespectMachineOutputAsync()
    {
        var fixture = new InspectionExample();
        File.Delete(fixture.Repository);
        foreach (string[] args in new string[][] { [], ["--help"], ["verify", "--help"] })
        {
            JsonElement help = await fixture.JsonAsync(0, args);
            await Assert.That(help.GetProperty("purpose").GetString()).IsEqualTo("help");
        }
        string plain = await fixture.RunAsync(0, "verify", "--help");
        await Assert.That(plain).Contains("--fast requires --plan");
        await Assert.That(plain).Contains("--plan excludes --expect-selection");
        await Assert.That(plain).Contains("--fast excludes --expect-selection");
        foreach (string version in new[] { "version", "--version" })
        {
            JsonElement answer = await fixture.JsonAsync(0, version);
            await Assert.That(answer.GetProperty("purpose").GetString()).IsEqualTo("version");
        }
    }

    [Test, Property("Case", "closed-grammar")]
    public async Task MalformedOrEffectfulRequestsCannotDispatchOrBypassErrorsWithHelpAsync()
    {
        var fixture = new InspectionExample();
        File.WriteAllText(Path.Combine(fixture.Checkout, "request.rsp"), "list");
        string[][] invalid =
        [
            ["@request.rsp"], ["[suggest]", "list"], ["--bogus", "--help"], ["unknown", "--version"],
            ["verify", "--bogus", "--plan"], ["verify", "login"], ["verify", "login", "--plan", "--plan"],
            ["verify", "shared.access", "--fast"], ["verify", "shared.access", "--expect-selection", "unbound"],
            ["verify", "shared.access", "--plan", "--expect-selection", "v1:" + new string('a', 64)],
            ["verify", "shared.access", "--expect-selection", "v1:" + new string('a', 64), "--expect-selection", "v1:" + new string('a', 64)],
            ["verify", "shared.access", "--skip-dependencies"], ["verify", "shared.access", "--dry-run"],
            ["verify", "shared.access", "--parallel"], ["verify", "shared.access", "--clear"],
            ["verify", "shared.access", "--", "--filter-uid", "arbitrary"],
            ["verify", "login", "--plan", "--compare-membership"], ["compare"], ["compare", "membership", "extra"],
            ["compare", "membership", "--project", "alpha"], ["compare", "membership", "--profile", "unit"],
            ["compare", "membership", "--fast"], ["compare", "membership", "--plan"], ["compare", "other"],
            ["test"], ["test", "alpha.login", "--plan"], ["test", "alpha.login", "--fast"],
            ["test", "alpha.login", "--filter-uid", "arbitrary"], ["test", "alpha.login", "--", "--list-tests"],
            ["verify", "login", "--plan", "--project", "beta", "--project", "beta"],
            ["verify", "login", "--plan", "--", "--filter"], ["explain", "audit", "dependencies", "--project", "alpha"],
            ["list", "profiles", "--profile", "unit"], ["doctor", "--fast"], ["list", "--no-color"],
            ["audit"], ["audit", "dependencies", "--project", "alpha"], ["audit", "dependencies", "--profile", "unit"],
            ["audit", "dependencies", "--plan"], ["audit", "dependencies", "--", "extra"], ["audit", "../checker"],
            ["build"], ["build", "unit", "unit"], ["build", "unit", "--profile", "unit"],
            ["build", "unit", "--provider", "sqlite"], ["build", "unit", "--project", "alpha", "--project", "alpha"],
            ["build", "unit", "--configuration", "Debug"], ["build", "unit", "--", "-target:Other"],
        ];
        foreach (string[] args in invalid)
        {
            JsonElement refusal = await fixture.JsonAsync(2, args);
            string expected = args is ["verify", "login"] ? "ambiguous-resource" : "invalid-request";
            await Assert.That(Reason(refusal)).IsEqualTo(expected);
        }
    }

    [Test, Property("Case", "request-decisions")]
    public async Task RefusalsAndCompatibleRowsMatchIndependentDecisionVectorsAsync()
    {
        var fixture = new InspectionExample();
        List<string> differences = [];
        foreach (DecisionExample decision in SelectionCorpus.Load().Decisions)
        {
            List<string> args = ["verify", decision.Input, "--plan"];
            Add("--project", decision.Project);
            Add("--profile", decision.Profile);
            Add("--provider", decision.Provider);
            Add("--runtime", decision.Runtime);
            JsonElement refusal = await fixture.JsonAsync(2, [.. args]);
            await Assert.That(Reason(refusal)).IsEqualTo(decision.Reason);
            await Assert.That(Ids(refusal, "combinations")).IsEquivalentTo(decision.Rows);
            await Assert.That(refusal.TryGetProperty("selectionRef", out _)).IsFalse();
            JsonElement direct = await fixture.JsonAsync(2, [.. args.Where(arg => arg != "--plan")]);
            if (decision.Reason == "would-narrow-claim" && decision.Project == "alpha")
            {
                await Assert.That(direct.GetProperty("nextActions").EnumerateArray().Any(action =>
                    Text(action, "operation") == "describe" && Text(action, "id") == "alpha.login")).IsTrue();
            }
            if (Reason(direct) != decision.Reason || !direct.TryGetProperty("combinations", out _) ||
                !Ids(direct, "combinations").SequenceEqual(Ids(refusal, "combinations")) || direct.TryGetProperty("selectionRef", out _))
            {
                differences.Add($"{decision.Input}: expected {decision.Reason}, got {Reason(direct)}");
            }

            void Add(string name, string? value)
            {
                if (value is not null)
                {
                    args.AddRange([name, value]);
                }
            }
        }
        await Assert.That(differences).IsEmpty();
    }

    [Test, Property("Case", "request-owners")]
    public async Task PreviewPreservesSharedOwnersAndDeduplicatesOnlyIdenticalObservationsAsync()
    {
        var fixture = new InspectionExample();
        fixture.Approve("alpha-unit", "beta-unit", "both");
        var corpus = SelectionCorpus.Load();
        foreach (var (subject, edges, owners, observations) in new[]
        {
            ("beta.login", corpus.BetaEdges, corpus.BetaOwners, 2),
            (corpus.Aggregate, corpus.AggregateEdges, corpus.AggregateOwners, 3),
        })
        {
            JsonElement plan = await fixture.JsonAsync(0, "verify", subject, "--plan");
            var actual = plan.GetProperty("edges").EnumerateArray().Select(edge =>
                (Text(edge, "scenario"), Text(edge, "owner"), Text(edge, "occurrence"))).ToArray();
            await Assert.That(actual).IsEquivalentTo(edges.Select(edge => (edge.Scenario, edge.Owner, edge.Occurrence)));
            await Assert.That(Owners(plan)).IsEquivalentTo(owners);
            await Assert.That(plan.GetProperty("requiredObservations").GetInt32()).IsEqualTo(observations);
            await Assert.That(plan.GetProperty("readiness").GetString()).IsEqualTo("unknown");
            await Assert.That(plan.GetProperty("authority").GetString()).IsEqualTo("local");
            await Assert.That(plan.TryGetProperty("observed", out _)).IsFalse();
        }
        JsonElement integration = await fixture.JsonAsync(0, "verify", "alpha.login", "--runtime", "linux-x64", "--plan");
        await Assert.That(Owners(integration)).IsEquivalentTo(corpus.LinuxOwners);
    }

    [Test, Property("Case", "request-authority")]
    public async Task MissingMemberBlocksTheWholeClaimButNotAnIndependentPureChoiceAsync()
    {
        var fixture = new InspectionExample();
        fixture.Approve("alpha-unit", "both");
        JsonElement alpha = await fixture.JsonAsync(0, "verify", "alpha.login", "--profile", "unit", "--plan");
        await Assert.That(alpha.GetProperty("readiness").GetString()).IsEqualTo("unknown");
        JsonElement blocked = await fixture.JsonAsync(3, "doctor", "verify", "shared.access");
        await Assert.That(Reason(blocked)).IsEqualTo("unapproved-configuration");
        await Assert.That(blocked.GetProperty("requiredObservations").GetInt32()).IsEqualTo(3);
        await Assert.That(Owners(blocked)).IsEquivalentTo(SelectionCorpus.Load().AggregateOwners);
        await Assert.That(blocked.GetProperty("blockedConfiguration").GetString()).IsEqualTo("beta-unit");
    }

    [Test, Property("Case", "request-parity")]
    public async Task PlainAndMachinePreviewsBindTheSameIntentWithoutGrantingAuthorityAsync()
    {
        var fixture = new InspectionExample();
        JsonElement plan = await fixture.JsonAsync(0, "verify", "configuration-validation", "--plan");
        string reference = plan.GetProperty("selectionRef").GetString() ?? throw new InvalidDataException();
        await Assert.That(reference).StartsWith("v1:");
        await Assert.That(Reason(plan)).IsEqualTo("missing-approval");
        string plain = await fixture.RunAsync(0, "verify", "configuration-validation", "--plan", "--format", "plain");
        await Assert.That(plain).Contains(reference);
        await Assert.That(plain).Contains("settings.invalid");
        await Assert.That(plain).Contains("missing-approval");
        JsonElement fast = await fixture.JsonAsync(0, "verify", "configuration-validation", "--fast", "--plan");
        await Assert.That(fast.GetProperty("selectionRef").GetString()).IsNotEqualTo(reference);
    }

    [Test, Property("Case", "request-relations")]
    public async Task RelationFiltersRetainWholeAggregatesAndMatchOnlyCoexistingAxesAsync()
    {
        var fixture = new InspectionExample();
        JsonElement related = await fixture.JsonAsync(0, "list", "capabilities", "--project", "beta");
        await Assert.That(Ids(related, "resources")).IsEquivalentTo(_betaClaims);
        JsonElement providers = await fixture.JsonAsync(0, "list", "providers", "--runtime", "linux-x64");
        await Assert.That(Ids(providers, "resources")).IsEquivalentTo(_linuxProviders);
        JsonElement empty = await fixture.JsonAsync(0, "list", "providers", "--project", "beta");
        await Assert.That(Ids(empty, "resources")).IsEmpty();
        JsonElement matches = await fixture.JsonAsync(0, "describe", "capability", "login");
        await Assert.That(Ids(matches, "resources")).IsEquivalentTo(_loginClaims);
        await Assert.That(matches.GetProperty("ambiguous").GetBoolean()).IsTrue();
    }

    [Test, Property("Case", "request-pages")]
    public async Task ContinuationsCannotCrossAFilterOrGenerationAsync()
    {
        var fixture = new InspectionExample();
        JsonObject data = InspectionExample.ReadObject(fixture.Repository);
        JsonArray resources = data["resources"]!.AsArray();
        for (int index = 0; index < 350; index++)
        {
            resources.Add(new JsonObject
            {
                ["kind"] = "profile", ["id"] = $"p{index:D3}", ["owner"] = "team",
                ["display"] = "Long", ["description"] = new string('x', 900),
            });
        }
        File.WriteAllText(fixture.Repository, data.ToJsonString());
        fixture.Approve("alpha-unit");
        JsonElement first = await fixture.JsonAsync(0, "list", "profiles");
        await Assert.That(first.GetProperty("complete").GetBoolean()).IsFalse();
        string cursor = first.GetProperty("nextCursor").GetString() ?? throw new InvalidDataException();
        JsonElement other = await fixture.JsonAsync(2, "list", "profiles", "--project", "beta", "--cursor", cursor);
        await Assert.That(Reason(other)).IsEqualTo("invalid-cursor");
        List<string> ids = [.. Ids(first, "resources")];
        JsonElement page = first;
        while (!page.GetProperty("complete").GetBoolean())
        {
            page = await fixture.JsonAsync(0, "list", "profiles", "--cursor", page.GetProperty("nextCursor").GetString()!);
            string[] more = Ids(page, "resources");
            if (more.Length == 0 || ids.Count + more.Length > 352)
            {
                throw new InvalidDataException("Continuation made no progress or exceeded the independent inventory.");
            }
            ids.AddRange(more);
        }
        await Assert.That(ids.SequenceEqual(resources.Where(row => row!["kind"]!.ToString() == "profile")
            .Select(row => row!["id"]!.ToString()).Order(StringComparer.Ordinal))).IsTrue();
        File.AppendAllText(fixture.Repository, "\n");
        JsonElement stale = await fixture.JsonAsync(2, "list", "profiles", "--cursor", cursor);
        await Assert.That(Reason(stale)).IsEqualTo("invalid-cursor");
    }

    [Test, Property("Case", "request-root")]
    public async Task UnprovisionedRootsAndCheckoutOwnedAuthorityAreRejectedAsync()
    {
        var fixture = new InspectionExample();
        JsonElement outside = await fixture.JsonAsync(3, "list", "--repository", "..");
        await Assert.That(Reason(outside)).IsEqualTo("repository-unavailable");
        File.WriteAllText(Path.Combine(fixture.Checkout, ".islamu", "devtools", "approval.json"), "{}");
        JsonElement candidate = await fixture.JsonAsync(3, "list");
        await Assert.That(Reason(candidate)).IsEqualTo("repository-unavailable");
    }

    private static string? Reason(JsonElement response) => response.GetProperty("reasons")[0].GetString();

    private static ExpectedOwner[] Owners(JsonElement result) =>
        [.. result.GetProperty("owners").EnumerateArray().Select(owner => new ExpectedOwner(
            Project: Text(owner, "project"), Framework: Text(owner, "framework"),
            Profile: Text(owner, "profile"), Required: owner.GetProperty("required").GetInt32())
        {
            Provider = owner.TryGetProperty("provider", out var provider) ? provider.GetString() : null,
            Runtime = owner.TryGetProperty("runtime", out var runtime) ? runtime.GetString() : null,
        })];

    private static string Text(JsonElement row, string name) =>
        row.GetProperty(name).GetString() ?? throw new InvalidDataException("Null identifier.");

    private static string[] Ids(JsonElement response, string name) =>
        [.. response.GetProperty(name).EnumerateArray().Select(row => Text(row, "id"))];
}
