using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Conformance.Discovery;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Verification;

/// <summary>Compare the caller's preview to sealed native records without trusting the CLI counters.</summary>
[SupportedOSPlatform("linux")]
internal static class VerificationEvidence
{
    internal static void RequireBodies(ObservedInvocation invocation, string[] expected)
    {
        var bodies = invocation.Runs.Select(run => Path.Combine(run, "scratch", "body")).Where(File.Exists).SelectMany(File.ReadLines);
        if (!bodies.Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal)) ||
            invocation.Launches.Take(2).Any(line => !line.Contains("\"msbuild\"", StringComparison.Ordinal)) ||
            invocation.Launches.Skip(2).Take(2).Any(line => !line.Contains("\"--list-tests\", \"json\"", StringComparison.Ordinal)) ||
            invocation.Launches.Skip(4).Any(line => !line.Contains("\"--filter-uid\"", StringComparison.Ordinal)))
        {
            throw new InvalidDataException("Execution barrier or original body evidence disagrees.");
        }
    }

    internal static async Task<string?> DriftSummaryAsync(ComparisonFixture fixture, string entry, string aggregate)
    {
        var before = Directory.EnumerateDirectories(fixture.Store).ToHashSet(StringComparer.Ordinal);
        var start = SdkProbe.IsolatedHost(fixture.Checkout);
        start.Environment["HOME"] = fixture.Home;
        start.Environment["DOTNET_CLI_HOME"] = fixture.Home;
        foreach (string token in new[] { entry, "verify", aggregate, "--format", "plain" })
        {
            start.ArgumentList.Add(token);
        }
        var result = await SdkProbe.ObserveProcessAsync(start);
        string[] paths = [.. Directory.EnumerateDirectories(fixture.Store).Except(before)];
        if (result.ExitCode != 9 || result.StandardError.Length != 0 || paths.Length != 4 ||
            paths.Count(path => File.Exists(Path.Combine(path, "payload", "discovery.json"))) != 2 ||
            paths.Any(path => !File.Exists(Path.Combine(path, "seal.json")) || File.Exists(Path.Combine(path, "scratch", "body"))))
        {
            throw new InvalidDataException("Expected two settled discoveries and no bodies.");
        }
        bool complete = result.StandardOutput.Contains("Discoveries completed: 2", StringComparison.Ordinal) &&
            result.StandardOutput.Contains("Assertion batches released: 0", StringComparison.Ordinal) &&
            result.StandardOutput.Contains("Operations started: 4", StringComparison.Ordinal);
        Console.WriteLine($"Plain drift names both discoveries, four starts and zero assertion releases: {complete}.");
        return complete ? null : "Plain output omitted discovery or launch information.";
    }

    internal static void RequireInterruption(string active, bool cancel)
    {
        using var seal = NativeJson.Read(new FileInfo(Path.Combine(active, "seal.json")));
        using var receipt = NativeJson.ReadSealed(new FileInfo(Path.Combine(active, "receipt.json")), seal.RootElement.Text("receipt"));
        var observed = receipt.RootElement;
        if (observed.Text("completion") != (cancel ? "CallerCancelled" : "ReviewLost") ||
            !observed.GetProperty("payloadReleased").GetBoolean() ||
            !observed.GetProperty("stdoutClosed").GetBoolean() || !observed.GetProperty("stderrClosed").GetBoolean() ||
            !observed.GetProperty("contained").GetBoolean() || observed.Text("outcome") != (cancel ? "Cancelled" : "Drift"))
        {
            throw new InvalidDataException("Interruption and original evidence did not reconcile.");
        }
        var report = new FileInfo(Path.Combine(active, "payload", "assertions.json"));
        if (!cancel)
        {
            RequireCleanOriginal(report, observed);
        }
        else if (report.Exists || observed.GetProperty("assertion").ValueKind != JsonValueKind.Null ||
            observed.GetProperty("outputBinding").ValueKind != JsonValueKind.Null)
        {
            throw new InvalidDataException("Cancellation control did not witness a genuinely absent report.");
        }
    }

    private static void RequireCleanOriginal(FileInfo report, JsonElement receipt)
    {
        const int CleanDecision = 2; // Private version 1 wire value; the laboratory has no product reference.
        using var original = NativeJson.ReadSealed(report, receipt.Text("outputBinding"));
        var assertion = receipt.GetProperty("assertion");
        var rows = original.RootElement.GetProperty("groups").EnumerateArray()
            .SelectMany(group => group.GetProperty("tests").EnumerateArray()).ToArray();
        var bodies = original.RootElement.GetProperty("spans").EnumerateArray()
            .Where(span => span.Text("spanType") == "test body").ToArray();
        if (receipt.GetProperty("exitCode").GetInt32() != 0 || !assertion.GetProperty("cleanTransport").GetBoolean() ||
            assertion.GetProperty("decision").GetInt32() != CleanDecision ||
            assertion.GetProperty("publication").GetGuid().ToString("N") != original.RootElement.Text("publicationGeneration") ||
            rows.Select(row => row.Text("methodName")).Order(StringComparer.Ordinal).ToArray() is not ["Allowed", "Denied"] ||
            rows.Any(row => row.Text("status") != "passed" || row.TryGetProperty("attempts", out _)) ||
            bodies.Length != 2 || bodies.Any(body => body.Text("status") != "Unset" || body.TryGetProperty("events", out _)))
        {
            throw new InvalidDataException("Peer drift was not isolated from an original test failure.");
        }
    }

    internal static Guid Reconcile(JsonElement plan, ObservedInvocation execution)
    {
        JsonElement answer = execution.Answer;
        var records = execution.Runs.ToDictionary(run => new DirectoryInfo(run).Name, StringComparer.Ordinal);
        var edges = plan.GetProperty("edges").EnumerateArray().GroupBy(DiscoveryOwner.FromEdge)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var discoveries = new HashSet<string>(StringComparer.Ordinal);
        var assertions = new List<JsonElement>();
        var builds = new HashSet<string>(StringComparer.Ordinal);
        var publications = new HashSet<Guid>();
        var invocationIds = new HashSet<Guid>();
        string scope = plan.Text("scope");
        string root = plan.GetProperty("requiredRows").EnumerateArray().Single(row => row.Text("subject") == scope).Text("id");
        foreach (var (id, path) in records)
        {
            using var seal = NativeJson.Read(new FileInfo(Path.Combine(path, "seal.json")));
            using var intent = Read("intent");
            using var launch = Read("launch");
            using var receipt = Read("receipt");
            JsonElement record = intent.RootElement;
            JsonElement parent = record.GetProperty("authorization");
            JsonElement result = receipt.RootElement;
            if (seal.RootElement.Text("run") != id || record.Text("run") != id || result.Text("run") != id ||
                launch.RootElement.Text("run") != id || result.Text("outcome") != "Passed" || !result.GetProperty("payloadReleased").GetBoolean() ||
                record.GetProperty("created").GetDateTimeOffset() > result.GetProperty("finished").GetDateTimeOffset() ||
                parent.Text("purpose") != "Verify" || parent.Text("subject") != scope || parent.Text("configuration") != root ||
                parent.Text("reference") != plan.Text("selectionRef") || record.Text("selection") == parent.Text("reference") ||
                parent.GetProperty("ownerCount").GetInt32() != plan.GetProperty("owners").GetArrayLength() ||
                record.Text("declarations") != plan.Text("generation") || record.Text("policy") != plan.Text("policyGeneration"))
            {
                throw new InvalidDataException("A sealed operation does not belong to the preview.");
            }
            invocationIds.Add(parent.GetProperty("invocation").GetGuid());
            if (record.GetProperty("assertion").ValueKind == JsonValueKind.Object)
            {
                assertions.Add(record.Clone());
                using var report = NativeJson.ReadSealed(new FileInfo(Path.Combine(path, "payload", "assertions.json")), result.Text("outputBinding"));
                Guid generation = report.RootElement.GetProperty("publicationGeneration").GetGuidFromCompactForm();
                if (!publications.Add(generation) || generation != result.GetProperty("assertion").GetProperty("publication").GetGuid())
                {
                    throw new InvalidDataException("Mismatched or reused original publication.");
                }
            }
            else if (record.GetProperty("discovery").ValueKind == JsonValueKind.Object)
            {
                discoveries.Add(id);
            }
            else
            {
                builds.Add(id);
            }

            JsonDocument Read(string name) =>
                NativeJson.ReadSealed(new FileInfo(Path.Combine(path, name + ".json")), seal.RootElement.Text(name));
        }

        if (invocationIds.Count != 1 || invocationIds.Contains(Guid.Empty) ||
            assertions.Count != edges.Count || builds.Count != edges.Count || discoveries.Count != edges.Count ||
            !assertions.Any(intent => intent.Text("run") == answer.Text("run")))
        {
            throw new InvalidDataException("Incomplete verification invocation.");
        }
        JsonElement? previous = null;
        foreach (JsonElement intent in assertions.OrderBy(record => record.Text("configuration"), StringComparer.Ordinal))
        {
            JsonElement batch = intent.GetProperty("assertion");
            JsonElement linkToPrior = batch.GetProperty("previous");
            if (previous is { } earlier)
            {
                string run = earlier.Text("run");
                using var prior = NativeJson.Read(new FileInfo(Path.Combine(records[run], "receipt.json")));
                if (linkToPrior.Text("run") != run || linkToPrior.Text("seal") != ComparisonFixture.Digest(Path.Combine(records[run], "seal.json")) ||
                    prior.RootElement.GetProperty("finished").GetDateTimeOffset() > intent.GetProperty("created").GetDateTimeOffset())
                {
                    throw new InvalidDataException("A batch lacks its actual successful predecessor.");
                }
            }
            else if (linkToPrior.ValueKind != JsonValueKind.Null)
            {
                throw new InvalidDataException("The first assertion borrowed another run.");
            }
            previous = intent;
            string source = batch.Text("discoveryRun");
            var peers = batch.GetProperty("frozenDiscoveries").EnumerateArray().ToArray();
            if (batch.Text("selection") != plan.Text("selectionRef") || !discoveries.Contains(source) ||
                peers.Length != discoveries.Count || !discoveries.SetEquals(peers.Select(peer => peer.Text("run"))) ||
                peers.Any(peer => peer.Text("digest") != ComparisonFixture.Digest(
                    Path.Combine(records[peer.Text("run")], "payload", "discovery.json"))))
            {
                throw new InvalidDataException("Incomplete frozen owner set.");
            }
            using var discovery = NativeJson.Read(new FileInfo(Path.Combine(records[source], "intent.json")));
            JsonElement module = discovery.RootElement;
            JsonElement link = module.GetProperty("discovery");
            string build = link.Text("buildRun");
            var owner = new DiscoveryOwner(Project: link.Text("module"), Framework: module.GetProperty("build").Text("framework"),
                Profile: module.Text("profile"), Provider: null, Runtime: null);
            if (!edges.Remove(owner, out var required) || !builds.Remove(build) || module.Text("selection") != intent.Text("selection"))
            {
                throw new InvalidDataException("An owner borrowed another configuration's receipt.");
            }
            using var built = NativeJson.Read(new FileInfo(Path.Combine(records[build], "intent.json")));
            if (built.RootElement.Text("selection") != intent.Text("selection"))
            {
                throw new InvalidDataException("A configured build was substituted.");
            }
            foreach (JsonElement record in new[] { intent, module, built.RootElement })
            {
                if (record.GetProperty("build").Text("module") != owner.Project)
                {
                    throw new InvalidDataException("A configured project disagrees with the required owner.");
                }
                var labels = record.GetProperty("obligations").EnumerateArray()
                    .Select(label => (label.Text("source"), label.Text("scenario"), label.Text("occurrence"))).ToArray();
                if (labels.Length != required.Length ||
                    !labels.ToHashSet().SetEquals(required.Select(edge => (edge.Text("source"), edge.Text("scenario"), edge.Text("occurrence")))))
                {
                    throw new InvalidDataException("Preview edges and sealed obligations differ.");
                }
            }
            using var rows = NativeJson.ReadSealed(new FileInfo(Path.Combine(records[source], "payload", "discovery.json")), batch.Text("discoveryDigest"));
            string[] requested = [.. required.Select(edge => edge.Text("occurrence")).Distinct(StringComparer.Ordinal)];
            string[] selected = [.. rows.RootElement.GetProperty("tests").EnumerateArray().Where(row =>
                requested.Contains(row.GetProperty("traits").EnumerateArray().Single(trait => trait.Text("key") == "case.occurrence").Text("value"),
                    StringComparer.Ordinal)).Select(row => row.Text("uid")).Order(StringComparer.Ordinal)];
            using var report = NativeJson.Read(new FileInfo(Path.Combine(records[intent.Text("run")], "payload", "assertions.json")));
            var actual = report.RootElement.GetProperty("groups").EnumerateArray().SelectMany(group => group.GetProperty("tests").EnumerateArray()).ToArray();
            if (selected.Length != requested.Length ||
                !selected.SequenceEqual(batch.GetProperty("uids").EnumerateArray().Select(uid => uid.GetString())) ||
                !selected.SequenceEqual(actual.Select(row => row.Text("id")).Order(StringComparer.Ordinal)) ||
                actual.Any(row => row.Text("status") != "passed" || row.TryGetProperty("attempts", out _)))
            {
                throw new InvalidDataException("Required observations did not match the original execution.");
            }
        }
        return invocationIds.Single();
    }

    private static Guid GetGuidFromCompactForm(this JsonElement value) =>
        Guid.TryParseExact(value.GetString(), "N", out var id) && id != Guid.Empty
            ? id : throw new InvalidDataException("Invalid publication identity.");
}
