using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal static class VerificationHistory
{
    internal static async Task RequireComparisonAsync(ComparisonFixture fixture, string entry, List<string> failures)
    {
        string discovery = Directory.EnumerateDirectories(fixture.Store).Single(run =>
            Intent(run)["discovery"]?["priorDiscoveries"] is JsonArray);
        await new VerificationProvenance(fixture, entry).RequireStoppedBuildAsync(discovery, failures);
        await RequirePublicationsAsync(discovery, fixture, entry, failures);
        string source = Intent(discovery)["discovery"]!["buildRun"]!.ToString();
        var build = ComparisonFixture.Read(Path.Combine(fixture.Store, source, "launch.json"));
        var launch = ComparisonFixture.Read(Path.Combine(discovery, "launch.json"));
        ulong ticks = build["startTicks"]!.GetValue<ulong>();
        if (ticks <= 1 || launch["startTicks"]!.GetValue<ulong>() <= ticks ||
            launch["boot"]!.ToString() != build["boot"]!.ToString() || launch["pid"]!.ToString() == build["pid"]!.ToString())
        {
            throw new InvalidDataException("Expected a later comparison discovery on the same boot.");
        }
        string first = Directory.EnumerateDirectories(fixture.Store).Single(run =>
            Intent(run)["discovery"] is JsonObject link && link["priorDiscoveries"] is null &&
            Intent(run)["comparison"]!["invocation"]!.ToString() == Intent(discovery)["comparison"]!["invocation"]!.ToString());
        var prior = ComparisonFixture.Read(Path.Combine(first, "launch.json"));
        if (prior["startTicks"]!.GetValue<ulong>() <= ticks || prior["pid"]!.ToString() == launch["pid"]!.ToString() ||
            prior["pid"]!.ToString() == build["pid"]!.ToString())
        {
            throw new InvalidDataException("Expected a distinct intervening discovery after the last build.");
        }
        foreach (string change in new[] { "other boot", "earlier tick", "before peer", "equal tick" })
        {
            try
            {
                await DiscoveryRecovery.RequireRejectionAsync(discovery, "launch", "comparison " + change, record =>
                {
                    if (change == "other boot")
                    {
                        record["boot"] = Guid.NewGuid();
                    }
                    else
                    {
                        // Only the earlier-tick control predates the source build. The peer
                        // control leaves the intervening discovery later than the final one.
                        record["startTicks"] = change == "earlier tick" ? ticks - 1 : ticks;
                    }
                }, () => change == "equal tick"
                    ? DiscoveryRecovery.RequireRejectionAsync(first, "launch", "intervening discovery on equal tick",
                        record => record["startTicks"] = ticks, () => ObserveAsync(valid: true))
                    : ObserveAsync(valid: false));

                async Task ObserveAsync(bool valid)
                {
                    var result = await ObservedInvocation.CaptureAsync(fixture, entry, valid ? 0 : 8, valid ? 4 : 0,
                        "compare", "membership");
                    if (valid ? result.Launches.Length != 4 || result.Answer.Text("outcome") != "unchanged" :
                        result.Launches.Length != 0 || result.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
                    {
                        throw new InvalidDataException("Unexpected comparison chronology decision.");
                    }
                }
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{change}: {error.Message}");
            }
        }
    }

    private static async Task RequirePublicationsAsync(string discovery, ComparisonFixture fixture, string entry,
        List<string> failures)
    {
        string payload = Path.Combine(discovery, "payload");
        string changes = Path.Combine(payload, "changes.json");
        string membership = Path.Combine(payload, "membership.json");
        string native = ComparisonFixture.Digest(Path.Combine(payload, "discovery.json"));
        byte[] report = File.ReadAllBytes(changes);
        byte[] proposal = File.ReadAllBytes(membership);
        if (native == ComparisonFixture.Hash(proposal) ||
            ComparisonFixture.Read(changes)["proposal"]!.ToString() != ComparisonFixture.Hash(proposal))
        {
            throw new InvalidDataException("Expected a distinct bound membership proposal.");
        }
        foreach (string change in new[] { "proposal", "schema", "claims", "alpha", "beta" })
        {
            var delta = ComparisonFixture.Read(changes);
            try
            {
                switch (change)
                {
                    case "proposal": delta["proposal"] = native; break;
                    case "schema": delta["schemaVersion"] = 2; break;
                    case "claims":
                        var claim = delta["currentClaims"]![0]!;
                        claim["isDefault"] = !claim["isDefault"]!.GetValue<bool>();
                        break;
                    default:
                        // Keep the initial delta internally consistent; only native discovery contradicts it.
                        var document = ComparisonFixture.Read(membership);
                        var members = document["members"]!.AsArray();
                        foreach (var member in members.Where(item => item!["project"]!.ToString() == change))
                        {
                            member!["method"] = "Other" + member["method"]!.ToString();
                        }
                        File.WriteAllText(membership, document.ToJsonString() + "\n");
                        delta["added"] = members.DeepClone();
                        delta["proposal"] = ComparisonFixture.Digest(membership);
                        break;
                }
                File.WriteAllText(changes, delta.ToJsonString());
                await DiscoveryRecovery.RequireRejectionAsync(discovery, "receipt", "comparison publication " + change, receipt =>
                {
                    receipt["outputBinding"] = ComparisonFixture.Digest(membership);
                    receipt["discovery"]!["changesDigest"] = ComparisonFixture.Digest(changes);
                }, RequireBlockedAsync);
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{change}: {error.Message}");
            }
            finally
            {
                File.WriteAllBytes(changes, report);
                File.WriteAllBytes(membership, proposal);
            }
        }
        string account = Path.Combine(payload, ".worker-passwd");
        byte[] original = File.ReadAllBytes(account);
        try
        {
            File.WriteAllBytes(account, []);
            await RequireBlockedAsync();
            byte[] substitute = [.. original];
            substitute[0] ^= 1;
            File.WriteAllBytes(account, substitute);
            Console.WriteLine("Checking same-length worker account substitution.");
            await RequireBlockedAsync();
        }
        catch (InvalidDataException error)
        {
            failures.Add($"worker account: {error.Message}");
        }
        finally
        {
            File.WriteAllBytes(account, original);
        }

        async Task RequireBlockedAsync()
        {
            var refusal = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 0, "compare", "membership");
            if (refusal.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
            {
                throw new InvalidDataException("Inconsistent comparison evidence admitted.");
            }
        }
    }

    internal static async Task<ObservedInvocation> WithEqualTicksAsync(ObservedInvocation complete,
        Func<Task<ObservedInvocation>> verify)
    {
        string first = complete.Runs.Single(run => Intent(run)["assertion"] is JsonObject { } batch && batch["previous"] is null);
        string second = complete.Runs.Single(run => Intent(run)["assertion"]?["previous"] is not null);
        var earlier = ComparisonFixture.Read(Path.Combine(first, "launch.json"));
        string path = Path.Combine(second, "launch.json");
        var later = ComparisonFixture.Read(path);
        if (earlier["pid"]!.ToString() == later["pid"]!.ToString() || earlier["boot"]!.ToString() != later["boot"]!.ToString())
        {
            throw new InvalidDataException("Equal ticks require distinct launchers on the same boot.");
        }
        ObservedInvocation? result = null;
        await DiscoveryRecovery.RequireRejectionAsync(second, "launch", "distinct launchers on equal ticks",
            record => record["startTicks"] = earlier["startTicks"]!.DeepClone(), async () =>
            {
                if (ComparisonFixture.Read(path)["startTicks"]!.ToString() != earlier["startTicks"]!.ToString())
                {
                    throw new InvalidDataException("Failed to prepare equal-tick history.");
                }
                result = await verify();
            });
        return result ?? throw new InvalidDataException("Missing equal-tick observation.");
    }

    internal static async Task RequireOrderAsync(ObservedInvocation complete, Func<Task> requireBlocked)
    {
        string first = complete.Runs.Single(run => Intent(run)["assertion"] is JsonObject { } batch && batch["previous"] is null);
        string second = complete.Runs.Single(run => Intent(run)["assertion"]?["previous"] is not null);
        string lastDiscovery = complete.Runs.Single(run => Intent(run)["discovery"]?["module"]?.ToString() == "beta");
        DateTimeOffset start = Intent(first)["created"]!.GetValue<DateTimeOffset>();
        await DiscoveryRecovery.RequireRejectionAsync(lastDiscovery, "receipt", "last discovery overlaps first batch", receipt =>
        {
            if (receipt["finished"]!.GetValue<DateTimeOffset>() > start)
            {
                throw new InvalidDataException("Original discovery already overlaps the first batch.");
            }
            receipt["finished"] = start.AddTicks(1);
        }, async () =>
        {
            // Neither assertion nor any discovery digest changed. Only the barrier time is inconsistent.
            var prior = Intent(second)["assertion"]!["previous"]!;
            if (prior["run"]!.ToString() != Path.GetFileName(first) ||
                prior["seal"]!.ToString() != ComparisonFixture.Digest(Path.Combine(first, "seal.json")))
            {
                throw new InvalidDataException("Chronology control changed the predecessor.");
            }
            await requireBlocked();
        });
        await DiscoveryRecovery.RequireRejectionAsync(second, "intent", "missing predecessor alone",
            intent => intent["assertion"]!["previous"] = null, requireBlocked);
    }

    internal static async Task RequireExactInputsAsync(ComparisonFixture fixture, Func<Task> requireBlocked)
    {
        string build = Directory.EnumerateDirectories(fixture.Store).Single(path => Intent(path)["configuration"]!.ToString() == "alpha-build" &&
            Intent(path)["discovery"] is null && Intent(path)["assertion"] is null);
        string source = Path.Combine(build, "payload", "source");
        var host = fixture.Host["executionHost"]!;
        var packages = host["comparison"]!["packages"]!.AsObject();
        var inputs = host["builds"]!.AsArray().Single(row => row!["configuration"]!.ToString() == "alpha-build")!["inputs"]!.AsObject();
        var snapshot = Intent(build)["build"]!;
        string feed = Path.Combine(source, ".feed");
        if (!JsonNode.DeepEquals(packages, snapshot["packages"]) || !JsonNode.DeepEquals(inputs, snapshot["inputs"]) ||
            packages.Any(pair => ComparisonFixture.Digest(Path.Combine(feed, pair.Key)) != pair.Value!.ToString()) ||
            inputs.Any(pair => ComparisonFixture.Digest(Path.Combine(source, pair.Key)) != pair.Value!.ToString()))
        {
            throw new InvalidDataException("Captured source or package bytes differ from independent approval.");
        }
        string archive = Path.Combine(feed, packages.First().Key);
        List<string> failures = [];
        foreach (string original in new[] { Path.Combine(source, "global.json"), Path.Combine(source, "modules", "alpha", "Access.cs"), archive })
        {
            string pending = original + ".pending";
            File.Copy(original, pending);
            try
            {
                Console.WriteLine($"Checking pending copy beside {Path.GetFileName(original)}.");
                await requireBlocked();
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{Path.GetFileName(original)}: {error.Message}");
            }
            finally
            {
                File.Delete(pending);
            }
        }
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }
    }

    private static JsonObject Intent(string path) => ComparisonFixture.Read(Path.Combine(path, "intent.json"));
}
