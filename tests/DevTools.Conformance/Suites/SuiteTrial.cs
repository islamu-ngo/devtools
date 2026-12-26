using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Suites;

[SupportedOSPlatform("linux")]
internal static class SuiteTrial
{
    internal static async Task VerifyAsync(RepositoryLayout layout, QualificationBaseline baseline, string entry)
    {
        var fixture = new ComparisonFixture(layout, baseline);
        SuiteFixture.Configure(fixture);
        await fixture.BindAsync();
        var initial = await ObservedInvocation.CaptureAsync(fixture, entry, exit: 3, launches: 4, "compare", "membership");
        RequireLaunches(initial, []);
        string key = initial.Answer.Text("run");
        if (!Guid.TryParseExact(key, "N", out _) || initial.Answer.Text("outcome") != "initial" ||
            !initial.Answer.GetProperty("obligationsMatch").GetBoolean())
        {
            throw new InvalidDataException("Unreviewable synthetic suite.");
        }
        string proposal = Path.Combine(fixture.Store, key, "payload", "membership.json");
        string[] identities = [.. ComparisonFixture.Read(proposal)["members"]!.AsArray()
            .Select(item => $"{item!["project"]}:{item["scenario"]}:{item["method"]}").Order(StringComparer.Ordinal)];
        if (identities is not ["alpha:alpha.accept:Allowed", "alpha:alpha.exclude:Sentinel", "alpha:alpha.shared:Allowed", "beta:beta.accept:Denied"])
        {
            throw new InvalidDataException("Unreviewed fixture mapping.");
        }
        fixture.Private("membership.json", File.ReadAllText(proposal));
        File.Copy(proposal, fixture.Candidate);
        fixture.Provision();
        var clean = await TestAsync(exit: 0);
        RequireLaunches(clean, ["shared", "denial"]);
        if (clean.Answer.Text("outcome") != "passed" || clean.Answer.GetProperty("passedObservations").GetInt32() != 2)
        {
            throw new InvalidDataException("Clean suite failed to bind two original observations.");
        }
        Console.WriteLine("Shared occurrence entered once; unselected sentinel excluded.");
        string alpha = clean.Runs.Single(run => File.Exists(Path.Combine(run, "scratch", "body")) &&
            File.ReadAllText(Path.Combine(run, "scratch", "body")) == "shared\n");
        await DiscoveryRecovery.RequireRejectionAsync(directory: alpha, field: "intent", label: "substituted UID",
            mutate: record => record["assertion"]!["uids"]![0] = "Synthetic.Access.1.1.Sentinel.1.1.0",
            requireBlocked: RequireBlockedAsync);

        SuiteFixture.SetBeta(fixture, method: "Replacement", retry: false);
        fixture.Provision();
        var drift = await TestAsync(exit: 9);
        RequireLaunches(drift, []);
        Console.WriteLine("Equal-count last-owner substitution prevented every assertion launch and body.");

        SuiteFixture.SetBeta(fixture, method: "Denied", retry: true);
        fixture.Provision();
        var retried = await TestAsync(exit: 5);
        RequireLaunches(retried, ["shared", "denial", "denial"]);
        string last = retried.Answer.Text("run");
        if (!Guid.TryParseExact(last, "N", out _) || retried.Answer.Text("outcome") != "failed")
        {
            throw new InvalidDataException("A passing terminal attempt hid an original failure.");
        }
        var row = ComparisonFixture.Read(Path.Combine(fixture.Store, last, "payload", "assertions.json"))["groups"]![0]!["tests"]![0]!;
        if (row["status"]!.ToString() != "passed" || row["attempts"]![0]!["status"]!.ToString() != "failed")
        {
            throw new InvalidDataException("Did not witness an actual failed-first native history.");
        }
        Console.WriteLine("Original failure retained despite a real final pass.");
        await DiscoveryRecovery.RequireRejectionAsync(directory: Path.Combine(fixture.Store, last), field: "receipt",
            label: "failed-first promotion", mutate: record =>
            {
                record["outcome"] = "Passed";
                record["assertion"]!["decision"] = ComparisonFixture.Read(Path.Combine(alpha, "receipt.json"))["assertion"]!["decision"]!.DeepClone();
            }, requireBlocked: RequireBlockedAsync);
        string replacement = retried.Answer.Text("selectionRef");
        await DiscoveryRecovery.RequireRejectionAsync(directory: alpha, field: "intent", label: "substituted suite selection",
            mutate: record =>
            {
                string original = clean.Answer.Text("selectionRef");
                string module = record["selection"]!.ToString();
                if (record["assertion"]!["selection"]!.ToString() != original || original == replacement ||
                    module == original || module == replacement)
                {
                    throw new InvalidDataException("Expected two distinct suite selections and a separate module selection.");
                }
                record["assertion"]!["selection"] = replacement;
            }, requireBlocked: RequireBlockedAsync);

        SuiteFixture.SetAlpha(fixture, replaceFailure: true);
        SuiteFixture.SetBeta(fixture, method: "Denied", retry: false);
        fixture.Provision();
        var overridden = await ObservedInvocation.CaptureAsync(fixture, entry, exit: 5, launches: 5, "test", "checks.access");
        RequireLaunches(overridden, ["shared"]);
        string overriddenRun = overridden.Runs.Single(run => File.Exists(Path.Combine(run, "scratch", "body")));
        var original = ComparisonFixture.Read(Path.Combine(overriddenRun, "payload", "assertions.json"));
        if (overridden.Answer.Text("outcome") != "failed" || original["groups"]![0]!["tests"]![0]!["status"]!.ToString() != "passed" ||
            !original["spans"]!.AsArray().Any(span => span!["spanType"]!.ToString() == "test body" && span["status"]!.ToString() == "Error"))
        {
            throw new InvalidDataException("A body error was lost after a post-test override.");
        }
        Console.WriteLine("Alpha body error survived its overridden pass; Beta assertions remained idle.");

        async Task RequireBlockedAsync()
        {
            var refused = await ObservedInvocation.CaptureAsync(fixture, entry, exit: 8, launches: 0, "test", "checks.access");
            if (refused.Launches.Length != 0 || refused.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
            {
                throw new InvalidDataException("Contradictory assertion history admitted a new operation.");
            }
        }

        async Task<ObservedInvocation> TestAsync(int exit)
        {
            var result = await ObservedInvocation.CaptureAsync(fixture, entry, exit, launches: exit == 9 ? 4 : 6,
                "test", "checks.access");
            JsonElement answer = result.Answer;
            if (answer.Text("purpose") != "test" || answer.Text("strength") != "suite-only" ||
                answer.GetProperty("complete").GetBoolean() != (exit == 0) ||
                answer.GetProperty("assertionBatches").GetInt32() != (exit == 9 ? 0 : 2))
            {
                throw new InvalidDataException("Incorrect suite evidence strength or coverage.");
            }
            return result;
        }
    }

    private static void RequireLaunches(ObservedInvocation invocation, string[] bodies)
    {
        string[] lines = invocation.Launches;
        string[] actual = [.. invocation.Runs.Select(path => Path.Combine(path, "scratch", "body"))
            .Where(File.Exists).SelectMany(File.ReadLines).Order(StringComparer.Ordinal)];
        if (!actual.SequenceEqual(bodies.Order(StringComparer.Ordinal)) ||
            lines.Length != bodies.Length switch { 0 => 4, 1 => 5, _ => 6 } ||
            lines.Take(2).Any(line => !line.Contains("\"msbuild\"", StringComparison.Ordinal)) ||
            lines.Skip(2).Take(2).Any(line => !line.Contains("\"--list-tests\", \"json\"", StringComparison.Ordinal)) ||
            lines.Skip(4).Any(line => !line.Contains("\"--config-file\", \"/settings/isolated.json\"", StringComparison.Ordinal) ||
                line.Contains("--treenode-filter", StringComparison.Ordinal)) ||
            (bodies.Length != 0 && !lines[4].Contains("\"--filter-uid\", \"Synthetic.Access.1.1.Allowed.1.1.0\"]", StringComparison.Ordinal)) ||
            (bodies.Length > 1 && !lines[5].Contains("\"--filter-uid\", \"Synthetic.Access.1.1.Denied.1.1.0\"]", StringComparison.Ordinal)))
        {
            throw new InvalidDataException("Suite launch sequence or body markers differed.");
        }
    }
}
