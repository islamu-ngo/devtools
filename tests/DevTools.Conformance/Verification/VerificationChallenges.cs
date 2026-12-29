using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal static class VerificationChallenges
{
    internal static async Task RequireRejectionsAsync(ObservedInvocation member, JsonElement aggregate,
        ObservedInvocation complete, ObservedInvocation repeated, ObservedInvocation failed, ObservedInvocation stopped, Func<Task> requireBlocked)
    {
        List<string> failures = [];
        await ChallengeAsync(() => VerificationHistory.RequireOrderAsync(complete, requireBlocked));
        await ChallengeAsync(PromoteMemberAsync);
        string alpha = member.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "alpha");
        await ChallengeAsync(() => DiscoveryRecovery.RequireRejectionAsync(directory: alpha, field: "intent",
            label: "substituted module", mutate: record => record["discovery"]!["module"] = "beta",
            requireBlocked: requireBlocked));
        string beta = failed.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "beta");
        await ChallengeAsync(ReplacePeerAsync);
        string otherAssembly = Intent(alpha)["discovery"]!["assembly"]!.ToString();
        await ChallengeAsync(() => DiscoveryRecovery.RequireRejectionAsync(directory: beta, field: "intent",
            label: "unstarted peer assembly", mutate: record => record["discovery"]!["assembly"] = otherAssembly,
            requireBlocked: requireBlocked));
        await VerificationReceipts.ChallengeFailureAsync(failed, ChallengeAsync, requireBlocked);
        await ChallengeAsync(() => ExchangeAssertionsAsync(complete, repeated, requireBlocked));
        await ChallengeAsync(() => VerificationPeers.CrossRuntimeAsync(complete, requireBlocked));
        await ChallengeAsync(() => SubstituteSelectionAsync(failed, "beta", false, requireBlocked));
        await ChallengeAsync(() => SubstituteSelectionAsync(complete, "alpha", true, requireBlocked));
        string alphaRun = complete.Runs.Single(run => Intent(run)["assertion"] is not null &&
            Intent(run)["build"]!["module"]!.ToString() == "alpha");
        string betaDiscovery = complete.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "beta");
        await ChallengeAsync(() => OverlapAsync(complete, requireBlocked));
        await ChallengeAsync(() => DiscoveryRecovery.RequireRejectionAsync(directory: betaDiscovery, field: "intent",
            label: "discovery created after first assertion", mutate: record =>
                record["created"] = Intent(alphaRun)["created"]!.GetValue<DateTimeOffset>().AddSeconds(1),
            requireBlocked: requireBlocked));
        await ChallengeAsync(() => DiscoveryRecovery.RequireRejectionAsync(directory: alphaRun, field: "receipt",
            label: "successor after timeout", mutate: record =>
            {
                record["completion"] = "DeadlineExpired";
                record["outcome"] = "TimedOut";
            }, requireBlocked: requireBlocked));
        await ChallengeAsync(() => SubstituteProjectAsync(complete, requireBlocked));
        await ChallengeAsync(() => OverlapAsync(stopped, requireBlocked));
        string stoppedBeta = stopped.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "beta");
        await VerificationPeers.ChallengeMembershipAsync(failed, stoppedBeta, ChallengeAsync, requireBlocked);
        await ChallengeAsync(() => VerificationPeers.RetainedAsync(stoppedBeta, requireBlocked));
        await ChallengeAsync(() => DiscoveryRecovery.RequireRejectionAsync(stoppedBeta, "intent", "stopped assembly",
            record => record["discovery"]!["assembly"] = otherAssembly, requireBlocked));
        await ChallengeAsync(() => DiscoveryRecovery.RequireRejectionAsync(stoppedBeta, "intent", "stopped trait mapping",
            record => record["discovery"]!["mapping"]!["occurrence"] = "case.different", requireBlocked));
        await VerificationPeers.ChallengeAsync(member, failed, ChallengeAsync, requireBlocked);
        var memberProof = Intent(member.Runs[0])["authorization"]!["commitment"]!;
        foreach (string owner in new[] { "alpha", "beta" })
        {
            await ChallengeAsync(() => ReplacePairAsync(stopped.Runs, owner, "foreign commitment on " + owner,
                record => record["authorization"]!["commitment"] = memberProof.DeepClone(), requireBlocked));
        }
        foreach (var (field, value) in new[] { ("outputType", "Library"), ("consumerSdk", "11.0.100"),
            ("moniker", ".NETCoreApp,Version=v10.0"), ("toolRuntime", "11.0.0"), ("workingDirectory", "/other") })
        {
            await ChallengeAsync(() => ReplacePairAsync(failed.Runs, "beta", "unqualified " + field,
                record => record["build"]![field] = value, requireBlocked));
        }
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }

        async Task ChallengeAsync(Func<Task> challenge)
        {
            try
            {
                await challenge();
            }
            catch (InvalidDataException error)
            {
                failures.Add(error.Message);
            }
        }

        Task PromoteMemberAsync()
        {
            string subject = aggregate.Text("scope");
            string reference = aggregate.Text("selectionRef");
            string root = aggregate.GetProperty("requiredRows").EnumerateArray().Single(row => row.Text("subject") == subject).Text("id");
            var commitment = Intent(complete.Runs[0])["authorization"]!["commitment"]!;
            return ReplaceAsync(0);

            Task ReplaceAsync(int index) => index == member.Runs.Length ? requireBlocked() :
                DiscoveryRecovery.RequireRejectionAsync(directory: member.Runs[index], field: "intent",
                    label: "member promoted to aggregate", mutate: record =>
                    {
                        var parent = record["authorization"]!;
                        parent["reference"] = reference;
                        parent["subject"] = subject;
                        parent["configuration"] = root;
                        parent["commitment"] = commitment.DeepClone();
                        if (record["assertion"] is JsonObject assertion)
                        {
                            assertion["selection"] = reference;
                        }
                    }, requireBlocked: () => ReplaceAsync(index + 1));
        }

        async Task ReplacePeerAsync()
        {
            // Beta has no assertion of its own to catch the altered bytes. Alpha must bind both discoveries.
            string path = Path.Combine(beta, "payload", "discovery.json");
            byte[] original = File.ReadAllBytes(path);
            try
            {
                var document = ComparisonFixture.Read(path);
                document["tests"]![0]!["displayName"] = "Substituted display";
                File.WriteAllText(path, document.ToJsonString());
                string digest = ComparisonFixture.Digest(path);
                await DiscoveryRecovery.RequireRejectionAsync(directory: beta, field: "receipt", label: "substituted peer payload",
                    mutate: record =>
                    {
                        record["outputBinding"] = digest;
                        record["discovery"]!["nativeDigest"] = digest;
                    }, requireBlocked: requireBlocked);
            }
            finally
            {
                File.WriteAllBytes(path, original);
            }
        }
    }

    internal static Task ReplacePairAsync(string[] runs, string owner, string label,
        Action<JsonObject> replace, Func<Task> requireBlocked)
    {
        string[] pair = runs.Where(run => Intent(run)["build"]!["module"]!.ToString() == owner).ToArray();
        if (pair.Length != 2 || pair.Any(run => Intent(run)["assertion"] is not null))
        {
            throw new InvalidDataException("Expected a build and discovery without assertion.");
        }
        return DiscoveryRecovery.RequireRejectionAsync(pair[0], "intent", label, replace, () =>
            DiscoveryRecovery.RequireRejectionAsync(pair[1], "intent", label, replace, requireBlocked));
    }

    private static Task OverlapAsync(ObservedInvocation observed, Func<Task> requireBlocked)
    {
        string alpha = observed.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "alpha");
        string beta = observed.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "beta");
        string build = observed.Runs.Single(run => Path.GetFileName(run) == Intent(beta)["discovery"]!["buildRun"]!.ToString());
        return DiscoveryRecovery.RequireRejectionAsync(directory: build, field: "receipt",
            label: "Beta build still active at Alpha discovery", mutate: record =>
                record["finished"] = ComparisonFixture.Read(Path.Combine(alpha, "receipt.json"))["finished"]!.DeepClone(),
            requireBlocked: requireBlocked);
    }

    private static Task SubstituteProjectAsync(ObservedInvocation observed, Func<Task> requireBlocked)
    {
        string[] chain = observed.Runs.Where(run => Intent(run)["build"]!["module"]!.ToString() == "alpha").ToArray();
        string project = Intent(observed.Runs.Except(chain).First())["build"]!["project"]!.ToString();
        if (chain.Length != 3 || chain.Any(run => Intent(run)["build"]!["inputs"]![project] is not null))
        {
            throw new InvalidDataException("Expected a complete owner chain without the foreign input.");
        }
        return ReplaceAsync(0);

        Task ReplaceAsync(int index) => index == chain.Length ? requireBlocked() :
            DiscoveryRecovery.RequireRejectionAsync(directory: chain[index], field: "intent",
                label: "physical project outside input map", mutate: record => record["build"]!["project"] = project,
                requireBlocked: () => ReplaceAsync(index + 1));
    }

    internal static Task CrossParentAsync(string cancelled, string[] paths, Func<Task> requireBlocked)
    {
        var prior = Intent(cancelled);
        string later = paths.Single(run => Intent(run)["assertion"] is not null &&
            Intent(run)["build"]!["module"]!.ToString() == "beta");
        var peers = prior["assertion"]!["frozenDiscoveries"]!.AsArray();
        var beta = peers.Single(peer => peer!["run"]!.ToString() != prior["assertion"]!["discoveryRun"]!.ToString())!;
        return DiscoveryRecovery.RequireRejectionAsync(directory: later, field: "intent",
            label: "later Beta transferred to cancelled parent", mutate: record =>
            {
                var batch = record["assertion"]!;
                if (record["policy"]!.ToString() != prior["policy"]!.ToString() ||
                    batch["discoveryDigest"]!.ToString() != beta["digest"]!.ToString() ||
                    batch["selection"]!.ToString() != prior["assertion"]!["selection"]!.ToString())
                {
                    throw new InvalidDataException("Expected identical policy, selection and Beta discovery.");
                }
                record["authorization"] = prior["authorization"]!.DeepClone();
                batch["frozenDiscoveries"] = peers.DeepClone();
                batch["discoveryRun"] = beta["run"]!.DeepClone();
                batch["previous"] = new JsonObject
                {
                    ["run"] = Path.GetFileName(cancelled),
                    ["seal"] = ComparisonFixture.Digest(Path.Combine(cancelled, "seal.json")),
                };
            }, requireBlocked: requireBlocked);
    }

    private static Task ExchangeAssertionsAsync(ObservedInvocation first, ObservedInvocation second, Func<Task> requireBlocked)
    {
        string earlier = Assertion(first);
        string later = Assertion(second);
        var left = Intent(earlier);
        var right = Intent(later);
        return DiscoveryRecovery.RequireRejectionAsync(directory: earlier, field: "intent", label: "future discovery set",
            mutate: record => Exchange(record, right), requireBlocked: () =>
                DiscoveryRecovery.RequireRejectionAsync(directory: later, field: "intent", label: "earlier discovery set",
                    mutate: record => Exchange(record, left), requireBlocked: requireBlocked));

        static string Assertion(ObservedInvocation observed) => observed.Runs.Single(run =>
            Intent(run)["assertion"] is not null && Intent(run)["build"]!["module"]!.ToString() == "alpha");

        static void Exchange(JsonObject record, JsonObject foreign)
        {
            record["authorization"] = foreign["authorization"]!.DeepClone();
            record["assertion"] = foreign["assertion"]!.DeepClone();
        }
    }

    private static Task SubstituteSelectionAsync(ObservedInvocation observed, string owner, bool changeConfiguration,
        Func<Task> requireBlocked)
    {
        string[] peers = observed.Runs.Where(run => Intent(run)["build"]!["module"]!.ToString() == owner).ToArray();
        var foreign = Intent(observed.Runs.Except(peers).First());
        if (peers.Length != (changeConfiguration ? 3 : 2))
        {
            throw new InvalidDataException("Expected a complete configured owner chain.");
        }
        return SubstituteAsync(0);

        Task SubstituteAsync(int index) => index == peers.Length ? requireBlocked() :
            DiscoveryRecovery.RequireRejectionAsync(directory: peers[index], field: "intent",
                label: "crossed configured module selection", mutate: record =>
                {
                    record["selection"] = foreign["selection"]!.DeepClone();
                    if (changeConfiguration)
                    {
                        record["configuration"] = foreign["configuration"]!.DeepClone();
                    }
                }, requireBlocked: () => SubstituteAsync(index + 1));
    }

    private static JsonObject Intent(string run) => ComparisonFixture.Read(Path.Combine(run, "intent.json"));
}
