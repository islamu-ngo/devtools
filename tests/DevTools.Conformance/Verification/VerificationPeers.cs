using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal static class VerificationPeers
{
    internal static async Task ChallengeMembershipAsync(ObservedInvocation failed, string donor,
        Func<Func<Task>, Task> challenge, Func<Task> requireBlocked)
    {
        string peer = failed.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "beta");
        string consumer = failed.Runs.Single(run => Intent(run)["assertion"] is not null);
        string path = Path.Combine(peer, "payload", "discovery.json");
        byte[] original = File.ReadAllBytes(path);
        var replacement = ComparisonFixture.Read(Path.Combine(donor, "payload", "discovery.json"));
        var prior = ComparisonFixture.Read(path)["tests"]!.AsArray().Single()!;
        var next = replacement["tests"]!.AsArray().Single()!;
        if (prior["type"]!["methodName"]!.ToString() != "Denied" || next["type"]!["methodName"]!.ToString() != "Replacement" ||
            !JsonNode.DeepEquals(prior["traits"], next["traits"]))
        {
            throw new InvalidDataException("Expected method drift with identical peer traits.");
        }
        await challenge(() => SubstituteAsync("method", replacement));
        var claim = ComparisonFixture.Read(path);
        Traits(claim).Single(tag => tag!["key"]!.ToString() == "case.claim")!["value"] = "alpha.login";
        await challenge(() => SubstituteAsync("claim", claim));
        var labels = ComparisonFixture.Read(path);
        Traits(labels).Add(new JsonObject { ["key"] = "case.secondary", ["value"] = "alpha.shared" });
        await challenge(() => SubstituteAsync("secondary label", labels));

        static JsonArray Traits(JsonObject document) => document["tests"]![0]!["traits"]!.AsArray();

        async Task SubstituteAsync(string label, JsonObject document)
        {
            try
            {
                File.WriteAllText(path, document.ToJsonString());
                string digest = ComparisonFixture.Digest(path);
                await DiscoveryRecovery.RequireRejectionAsync(peer, "receipt", "unstarted peer " + label, receipt =>
                {
                    receipt["outputBinding"] = digest;
                    receipt["discovery"]!["nativeDigest"] = digest;
                }, () => DiscoveryRecovery.RequireRejectionAsync(consumer, "intent", "matching freeze " + label, intent =>
                {
                    var peers = intent["assertion"]!["frozenDiscoveries"]!.AsArray();
                    peers.Single(item => item!["run"]!.ToString() == Path.GetFileName(peer))!["digest"] = digest;
                }, requireBlocked));
            }
            finally
            {
                File.WriteAllBytes(path, original);
            }
        }
    }

    internal static async Task CrossInvocationsAsync(ObservedInvocation first, ObservedInvocation second, Func<Task> requireBlocked)
    {
        string earlier = AlphaAssertion(first);
        var original = Intent(earlier)["assertion"]!;
        var other = Intent(AlphaAssertion(second))["assertion"]!;
        string pin = first.Answer.Text("selectionRef");
        if (original["selection"]!.ToString() != pin || other["selection"]!.ToString() != pin ||
            original["discoveryDigest"]!.ToString() != other["discoveryDigest"]!.ToString())
        {
            throw new InvalidDataException("Crossed source must have identical selection and discovery bytes.");
        }
        await DiscoveryRecovery.RequireRejectionAsync(earlier, "intent", "cross-invocation discovery", record =>
        {
            // Keep the pointer consistent with its own freeze so only the foreign source can disqualify it.
            var batch = record["assertion"]!;
            var local = batch["frozenDiscoveries"]!.AsArray()
                .Single(item => item!["run"]!.ToString() == batch["discoveryRun"]!.ToString())!;
            local["run"] = other["discoveryRun"]!.DeepClone();
            batch["discoveryRun"] = other["discoveryRun"]!.DeepClone();
        }, requireBlocked);
        await DiscoveryRecovery.RequireRejectionAsync(earlier, "intent", "crossed frozen peer", record =>
        {
            var batch = record["assertion"]!;
            var peers = batch["frozenDiscoveries"]!.AsArray();
            int peer = peers.IndexOf(peers.Single(item => item!["run"]!.ToString() != batch["discoveryRun"]!.ToString()));
            peers[peer] = other["frozenDiscoveries"]![peer]!.DeepClone();
        }, requireBlocked);

        static string AlphaAssertion(ObservedInvocation execution) =>
            execution.Runs.Single(run => File.Exists(Path.Combine(run, "scratch", "body")) &&
                File.ReadAllLines(Path.Combine(run, "scratch", "body")).Contains("shared", StringComparer.Ordinal));
    }

    internal static Task RetainedAsync(string peer, Func<Task> requireBlocked)
    {
        if (!File.Exists(Path.Combine(peer, "payload", "discovery.json")))
        {
            throw new InvalidDataException("A retained discovery is required.");
        }
        return DiscoveryRecovery.RequireRejectionAsync(peer, "receipt", "unreleased retained discovery", receipt =>
        {
            receipt["completion"] = "CallerCancelled";
            receipt["outcome"] = "Cancelled";
            receipt["payloadReleased"] = false;
            receipt.Remove("outputBinding");
            receipt.Remove("discovery");
        }, requireBlocked);
    }

    internal static Task CrossRuntimeAsync(ObservedInvocation complete, Func<Task> requireBlocked)
    {
        string Discovery(string owner) => complete.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == owner);
        string beta = Discovery("beta");
        var source = Intent(beta)["discovery"]!;
        string build = complete.Runs.Single(run => Path.GetFileName(run) == source["buildRun"]!.ToString());
        string other = Intent(Discovery("alpha"))["discovery"]!["runtimeDigest"]!.ToString();
        if (source["runtimeDigest"]!.ToString() == other ||
            ComparisonFixture.Read(Path.Combine(build, "receipt.json"))["outputBinding"]!.ToString() != source["runtimeDigest"]!.ToString())
        {
            throw new InvalidDataException("Expected distinct original runtimes and a valid Beta link.");
        }
        return DiscoveryRecovery.RequireRejectionAsync(build, "receipt", "crossed runtime pair",
            receipt => receipt["outputBinding"] = other, () =>
                DiscoveryRecovery.RequireRejectionAsync(beta, "intent", "crossed runtime pair",
                    intent => intent["discovery"]!["runtimeDigest"] = other, requireBlocked));
    }

    internal static async Task ChallengeAsync(ObservedInvocation member, ObservedInvocation failed,
        Func<Func<Task>, Task> challenge, Func<Task> requireBlocked)
    {
        var assertions = member.Runs.Where(path => Intent(path)["assertion"] is not null)
            .OrderBy(path => Intent(path)["configuration"]!.ToString(), StringComparer.Ordinal).ToArray();
        var launch = ComparisonFixture.Read(Path.Combine(assertions[0], "launch.json"));
        await challenge(() => DiscoveryRecovery.RequireRejectionAsync(assertions[1], "launch", "copied launcher", record =>
        {
            record["boot"] = launch["boot"]!.DeepClone();
            record["pid"] = launch["pid"]!.DeepClone();
            record["startTicks"] = launch["startTicks"]!.DeepClone();
        }, requireBlocked));
        await challenge(() => DiscoveryRecovery.RequireRejectionAsync(assertions[1], "launch", "different boot in one invocation",
            record => record["boot"] = Guid.NewGuid(), requireBlocked));
        await challenge(() => DiscoveryRecovery.RequireRejectionAsync(assertions[1], "launch", "successor started before Alpha",
            record => record["startTicks"] = launch["startTicks"]!.GetValue<ulong>() - 1, requireBlocked));
        string peer = member.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "alpha");
        await challenge(() => DiscoveryRecovery.RequireRejectionAsync(peer, "intent", "swapped valid mapping", intent =>
        {
            var mapping = intent["discovery"]!["mapping"]!;
            var original = mapping["claim"]!.DeepClone();
            mapping["claim"] = mapping["scenario"]!.DeepClone();
            mapping["scenario"] = original;
        }, requireBlocked));
        await ChallengeInputsAsync(failed.Runs, challenge, requireBlocked);
    }

    internal static Task RequireMaterializedAsync(string[] runs, Func<Task> requireBlocked)
    {
        var peer = new MaterializedPeer(alpha: Build("alpha"), beta: Build("beta"));
        return ChallengeInputsAsync(runs, check => check(), () => peer.WithMatchingInputsAsync(requireBlocked));

        string Build(string module) => runs.Single(run => Intent(run)["build"]!["module"]!.ToString() == module &&
            Directory.Exists(Path.Combine(run, "payload", "source")));
    }

    private static async Task ChallengeInputsAsync(string[] runs, Func<Func<Task>, Task> challenge, Func<Task> requireBlocked)
    {
        var alpha = runs.Select(Intent).First(intent => intent["build"]!["module"]!.ToString() == "alpha")["build"]!;
        await ReplaceAsync("copied project and inputs", build =>
        {
            build["project"] = alpha["project"]!.DeepClone();
            build["inputs"] = alpha["inputs"]!.DeepClone();
        });
        foreach (string path in new[] { "global.json", "NuGet.Config" })
        {
            await ReplaceAsync("missing " + path, build =>
            {
                if (!build["inputs"]!.AsObject().Remove(path))
                {
                    throw new InvalidDataException("Missing positive input control.");
                }
            });
        }
        await ReplaceAsync("conflicting SDK input", build =>
            build["inputs"]!["global.json"] = alpha["inputs"]!["NuGet.Config"]!.DeepClone());
        foreach (string forbidden in new[] { "modules/beta/global.json", "modules/beta/Directory.Build.rsp" })
        {
            await ReplaceAsync("forbidden " + forbidden, build =>
                build["inputs"]!.AsObject().Add(forbidden, build["inputs"]!["global.json"]!.DeepClone()));
        }
        foreach (string path in new[] { "global.json", "modules/alpha/Access.cs" })
        {
            await ReplaceAsync("aliased " + path, build =>
                build["inputs"]!.AsObject().Add(path.ToUpperInvariant(), alpha["inputs"]![path]!.DeepClone()));
        }

        Task ReplaceAsync(string name, Action<JsonNode> edit) =>
            challenge(() => VerificationChallenges.ReplacePairAsync(runs, "beta", name,
                record => edit(record["build"]!), requireBlocked));
    }

    private static JsonObject Intent(string run) => ComparisonFixture.Read(Path.Combine(run, "intent.json"));
}
