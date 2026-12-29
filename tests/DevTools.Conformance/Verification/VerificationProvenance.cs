using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal sealed class VerificationProvenance(ComparisonFixture fixture, string entry)
{
    internal async Task RequireStoppedBuildAsync(string discovery, List<string> failures)
    {
        string source = Path.Combine(fixture.Store, Intent(discovery)["discovery"]!["buildRun"]!.ToString());
        string peer = Directory.EnumerateDirectories(fixture.Store).Single(run => run != source && Intent(run)["discovery"] is null);
        var build = Intent(source);
        var alpha = Intent(peer);
        string other = alpha["selection"]!.ToString();
        if (build["authorization"] is not null || build["selection"]!.ToString() == other ||
            build["selection"]!.ToString() != ComparisonFixture.BuildReference(build, "beta-build", "beta", "unit", "net11.0") ||
            alpha["build"]!["module"]!.ToString() != "alpha" || alpha["profile"]!.ToString() != "unit" ||
            alpha["build"]!["framework"]!.ToString() != "net11.0" ||
            build["build"]!["packages"]!.AsObject().Count == 0 || build["build"]!["outputType"]!.ToString() != "Exe")
        {
            throw new InvalidDataException("Expected a distinct comparison build with its producer feed.");
        }

        // A successor would reject a mismatched copy even if the build was never validated on its own.
        await WithoutAsync(discovery, async () =>
        {
            if (build["sandbox"]!.ToString() != alpha["sandbox"]!.ToString() ||
                build["sandbox"]!.ToString() == build["root"]!.ToString())
            {
                throw new InvalidDataException("Expected a shared sandbox distinct from the checkout identity.");
            }
            var valid = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 4, "compare", "membership");
            if (valid.Answer.Text("outcome") != "unchanged")
            {
                throw new InvalidDataException("An intact stopped comparison blocked fresh work.");
            }
            await ChallengeAsync("crossed selection", record => record["selection"] = other);
            await ChallengeAsync("crossed sandbox", record => record["sandbox"] = build["root"]!.DeepClone());
            await ChallengeAsync("library output", record => record["build"]!["outputType"] = "Library");
            await OwnerAsync("project alias", "ALPHA", "unit", "net11.0");
            await OwnerAsync("profile alias", "beta", "UNIT", "net11.0");
            await OwnerAsync("framework alias", "beta", "unit", "NET11.0");
            await OwnerAsync("distinct profile", "beta", "other", "net11.0", valid: true);
        });

        // A stopped comparison has no verification parent or final declaration copy.
        // Rebind the physical Beta build to isolate just the cross-owner naming rule.
        Task OwnerAsync(string label, string project, string profile, string framework, bool valid = false) =>
            ChallengeAsync(label, record =>
            {
                record["profile"] = profile;
                record["build"]!["module"] = project;
                record["build"]!["framework"] = framework;
                record["selection"] = ComparisonFixture.BuildReference(build, "beta-build", project, profile, framework);
            }, valid);

        async Task ChallengeAsync(string label, Action<JsonObject> change, bool valid = false)
        {
            try
            {
                await DiscoveryRecovery.RequireRejectionAsync(source, "intent", "stopped comparison " + label, change, async () =>
                {
                    var result = await ObservedInvocation.CaptureAsync(fixture, entry, valid ? 0 : 8, valid ? 4 : 0,
                        "compare", "membership");
                    if (valid ? result.Answer.Text("outcome") != "unchanged" :
                        result.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
                    {
                        throw new InvalidDataException("Unexpected comparison history decision.");
                    }
                });
            }
            catch (InvalidDataException error)
            {
                failures.Add($"Stopped comparison {label}: {error.Message}");
            }
        }
    }

    internal static async Task RequireEmptyResultsAsync(string discovery, Func<Task> requireBlocked)
    {
        string results = Path.Combine(discovery, "scratch", "results");
        if (Directory.EnumerateFileSystemEntries(results).Any())
        {
            throw new InvalidDataException("Discovery already emitted a result.");
        }
        string extra = Path.Combine(results, "unexpected.json");
        File.Copy(Path.Combine(discovery, "payload", "discovery.json"), extra);
        try
        {
            Console.WriteLine("Checking unexpected result after published discovery.");
            await requireBlocked();
        }
        finally
        {
            File.Delete(extra);
        }
    }

    internal static Task RequireSeparateBuildsAsync(string earlier, string later, Func<Task> requireBlocked)
    {
        var first = Intent(earlier);
        var second = Intent(later);
        string source = first["discovery"]!["buildRun"]!.ToString();
        if (source == second["discovery"]!["buildRun"]!.ToString() ||
            first["created"]!.GetValue<DateTimeOffset>() >= second["created"]!.GetValue<DateTimeOffset>())
        {
            throw new InvalidDataException("Expected two ordered comparisons with distinct builds.");
        }
        // All inputs agree, but a second invocation cannot consume the first invocation's build.
        if (first["comparison"]!["invocation"]!.ToString() == second["comparison"]!["invocation"]!.ToString())
        {
            throw new InvalidDataException("Expected distinct comparison invocations.");
        }
        second["comparison"]!["invocation"] = first["comparison"]!["invocation"]!.DeepClone();
        second["discovery"]!["buildRun"] = source;
        var prior = first["discovery"]!["priorDiscoveries"]!.AsArray().Single()!;
        var peer = second["discovery"]!["priorDiscoveries"]!.AsArray().Single()!;
        if (peer["run"]!.ToString() == prior["run"]!.ToString())
        {
            throw new InvalidDataException("Expected independent first discoveries.");
        }
        // Normalize only the run ID for comparison, never in the challenged intent. Both digests must match.
        peer["run"] = prior["run"]!.DeepClone();
        second["run"] = first["run"]!.DeepClone();
        second["created"] = first["created"]!.DeepClone();
        if (!JsonNode.DeepEquals(first, second))
        {
            throw new InvalidDataException("Comparison inputs differ independently of the source build.");
        }
        return DiscoveryRecovery.RequireRejectionAsync(later, "intent", "already consumed comparison build",
            intent => intent["discovery"]!["buildRun"] = source, requireBlocked);
    }

    internal async Task RequireSdkAsync(string[] runs, Func<Task> requireBlocked, Func<Task> requireAllowed)
    {
        string discovery = runs.Single(run => Intent(run)["discovery"] is not null);
        string first = Path.Combine(fixture.Store, Intent(discovery)["discovery"]!["buildRun"]!.ToString());
        string second = runs.Single(run => run != discovery && run != first);
        string path = Path.Combine(first, "payload", "source", "global.json");
        byte[] original = File.ReadAllBytes(path);
        var build = Intent(first)["build"]!;
        string sdk = build["consumerSdk"]!.ToString();
        if (build["inputs"]!["global.json"]!.ToString() != ComparisonFixture.Hash(original) ||
            ComparisonFixture.Read(path)["sdk"]!["version"]!.ToString() != sdk)
        {
            throw new InvalidDataException("Expected a materialized pin for the recorded SDK.");
        }

        await WithoutAsync(discovery, async () =>
        {
            // Same SDK and policy, different bytes. Only the peer's shared input can disqualify this.
            await ChangeAsync("peer SDK formatting", _ => { }, requireBlocked);
            await WithoutAsync(second, async () =>
            {
                await ChangeAsync("isolated SDK formatting", _ => { }, requireAllowed);
                await ChangeAsync("isolated SDK version", pin => pin["version"] = "11.0.100", requireBlocked);
                await ChangeAsync("isolated SDK roll forward", pin => pin["rollForward"] = "latestPatch", requireBlocked);
                await ChangeAsync("isolated SDK paths", pin => pin["paths"] = new JsonArray("."), requireBlocked);
                await ChangeAsync("isolated malformed SDK", pin => pin["version"] = 11, requireBlocked);
            });
        });

        async Task ChangeAsync(string label, Action<JsonNode> edit, Func<Task> observe)
        {
            var document = ComparisonFixture.Read(path);
            edit(document["sdk"]!);
            try
            {
                File.WriteAllText(path, document.ToJsonString());
                string digest = ComparisonFixture.Digest(path);
                if (digest == ComparisonFixture.Hash(original))
                {
                    throw new InvalidDataException("The SDK control did not change the captured bytes.");
                }
                await DiscoveryRecovery.RequireRejectionAsync(first, "intent", label,
                    record => record["build"]!["inputs"]!["global.json"] = digest, observe);
            }
            finally
            {
                File.WriteAllBytes(path, original);
            }
        }
    }

    internal async Task RequireLocalFreezeAsync(string cancelled, string[] later)
    {
        string alpha = later.Single(run => Intent(run)["assertion"] is JsonObject assertion && assertion["previous"] is null);
        string beta = later.Single(run => Intent(run)["assertion"]?["previous"] is not null);
        var donor = Intent(cancelled);
        var recipient = Intent(alpha);
        var source = donor["assertion"]!;
        var local = recipient["assertion"]!;
        var earlier = source["frozenDiscoveries"]!.AsArray();
        var current = local["frozenDiscoveries"]!.AsArray();
        if (earlier.Count != 2 || current.Count != 2 ||
            donor["authorization"]!["invocation"]!.ToString() == recipient["authorization"]!["invocation"]!.ToString() ||
            source["selection"]!.ToString() != local["selection"]!.ToString() ||
            !JsonNode.DeepEquals(source["uids"], local["uids"]) || source["previous"] is not null)
        {
            throw new InvalidDataException("Expected two independent invocations of the same selection.");
        }

        // Keep the entire earlier discovery phase together. Mixing phases could fail chronology on its own.
        await WithoutAsync(cancelled, () => WithoutAsync(beta, async () =>
        {
            var assertions = Directory.EnumerateDirectories(fixture.Store).Where(run => Intent(run)["assertion"] is not null);
            if (assertions.Single() != alpha)
            {
                throw new InvalidDataException("A discovery is already consumed or a successor remains.");
            }
            for (int i = 0; i < earlier.Count; i++)
            {
                var foreign = earlier[i]!;
                var own = current[i]!;
                string path = Path.Combine(fixture.Store, foreign["run"]!.ToString());
                var receipt = ComparisonFixture.Read(Path.Combine(path, "receipt.json"));
                if (own["run"]!.ToString() == foreign["run"]!.ToString() ||
                    own["digest"]!.ToString() != foreign["digest"]!.ToString() ||
                    own["runtimeDigest"]!.ToString() != foreign["runtimeDigest"]!.ToString() ||
                    foreign["digest"]!.ToString() != ComparisonFixture.Digest(Path.Combine(path, "payload", "discovery.json")) ||
                    receipt["finished"]!.GetValue<DateTimeOffset>() > recipient["created"]!.GetValue<DateTimeOffset>() ||
                    !JsonNode.DeepEquals(Intent(path)["authorization"], donor["authorization"]))
                {
                    throw new InvalidDataException("The donor must be earlier, independently bound and byte-equivalent.");
                }
            }

            var valid = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 4, "compare", "membership");
            if (valid.Launches.Length != 4 || valid.Answer.Text("outcome") != "unchanged")
            {
                throw new InvalidDataException("The intact prefixes did not admit a fresh comparison.");
            }
            await DiscoveryRecovery.RequireRejectionAsync(alpha, "intent", "earlier unused foreign freeze", record =>
            {
                var batch = record["assertion"]!;
                batch["discoveryRun"] = source["discoveryRun"]!.DeepClone();
                batch["frozenDiscoveries"] = earlier.DeepClone();
            }, async () =>
            {
                var refused = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 0, "compare", "membership");
                if (refused.Launches.Length != 0 || refused.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
                {
                    throw new InvalidDataException("Foreign discovery admitted a new operation.");
                }
            });
        }));
    }

    private async Task WithoutAsync(string run, Func<Task> check)
    {
        string held = Path.Combine(fixture.Home, Path.GetFileName(run));
        Directory.Move(run, held);
        try
        {
            await check();
        }
        finally
        {
            Directory.Move(held, run);
        }
    }

    private static JsonObject Intent(string run) => ComparisonFixture.Read(Path.Combine(run, "intent.json"));
}
