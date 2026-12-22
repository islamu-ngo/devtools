using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Membership;

[SupportedOSPlatform("linux")]
internal sealed class ComparisonTrial(ComparisonFixture fixture, string entry)
{
    internal static async Task VerifyAsync(RepositoryLayout layout, QualificationBaseline baseline, string entry)
    {
        var fixture = new ComparisonFixture(layout, baseline);
        await fixture.BindAsync();
        var trial = new ComparisonTrial(fixture, entry);
        await trial.InvokeAsync(exit: 2, launches: 0, "compare", "membership", "--project", "alpha");
        await trial.InvokeAsync(exit: 2, launches: 0, "verify", "alpha.login", "--plan", "--compare-membership");
        JsonElement initial = await trial.CompareAsync(exit: 3, state: "initial");
        string expected = trial.Expected();
        trial.RequireProposal(initial, expected, added: 2, removed: 0);
        if (File.Exists(fixture.Candidate) || File.Exists(fixture.Reference) || initial.GetProperty("complete").GetBoolean())
        {
            throw new InvalidDataException("Initial comparison approved itself.");
        }
        Console.WriteLine("Initial comparison discovered both modules without assertions or baseline writes.");
        await DiscoveryRecovery.VerifyAsync(store: fixture.Store, finalRun: initial.Text("run"),
            requireBlocked: trial.RequireBlockedAsync);

        fixture.Private("membership.json", expected);
        File.WriteAllText(fixture.Candidate, expected);
        fixture.Provision();
        JsonElement unchanged = await trial.CompareAsync(exit: 0, state: "unchanged");
        trial.RequireProposal(unchanged, expected, added: 0, removed: 0);
        JsonElement preview = await trial.InvokeAsync(exit: 0, launches: 0, "verify", "alpha.login", "--plan");
        if (preview.GetProperty("reasons")[0].GetString() != "membership-reviewed" ||
            preview.GetProperty("owners").GetArrayLength() != 1)
        {
            throw new InvalidDataException("Static review lost its membership or widened the focus.");
        }
        string extra = "modules/extra/New.csproj";
        fixture.Write(extra, "<Project />");
        await trial.InvokeAsync(exit: 3, launches: 0, "compare", "membership");
        File.Delete(Path.Combine(fixture.Checkout, extra));
        string alias = "modules/alpha/ALPHA.csproj";
        fixture.Write(alias, "<Project />");
        await trial.InvokeAsync(exit: 3, launches: 0, "compare", "membership");
        File.Delete(Path.Combine(fixture.Checkout, alias));
        string redirect = Path.Combine(fixture.Checkout, "modules", "redirect");
        Directory.CreateSymbolicLink(redirect, fixture.Policy);
        await trial.InvokeAsync(exit: 3, launches: 0, "compare", "membership");
        Directory.Delete(redirect);
        File.AppendAllText(fixture.Reference, " ");
        await trial.InvokeAsync(exit: 3, launches: 0, "compare", "membership");
        File.Delete(fixture.Reference);
        await trial.InvokeAsync(exit: 3, launches: 0, "compare", "membership");

        // The independent base has only Alpha, including a denial missing from both current inputs.
        string previous = PreviousReference();
        fixture.Private("membership.json", previous);
        fixture.Provision();
        JsonElement changed = await trial.CompareAsync(exit: 9, state: "changed");
        trial.RequireProposal(changed, expected, added: 1, removed: 1);
        var delta = ComparisonFixture.Read(Path.Combine(fixture.Store, changed.Text("run"), "payload", "changes.json"));
        if (delta["removed"]![0]!["scenario"]!.ToString() != "alpha.deny" ||
            delta["added"]![0]!["scenario"]!.ToString() != "beta.accept" ||
            delta["previousClaims"]![0]!["obligations"]![1]!["outcome"]!.ToString() != "denial" ||
            delta["previousClaims"]![0]!["omissions"]![0]!.ToString() != "ui" ||
            delta["previousClaims"]![0]!["ambiguous"]!.GetValue<bool>() ||
            !delta["currentClaims"]![0]!["ambiguous"]!.GetValue<bool>() ||
            !delta["previousClaims"]![0]!["isDefault"]!.GetValue<bool>() ||
            delta["currentClaims"]![0]!["isDefault"]!.GetValue<bool>() ||
            File.ReadAllText(fixture.Reference) != previous || File.ReadAllText(fixture.Candidate) != expected)
        {
            throw new InvalidDataException("A simultaneous reduction hid an independently required denial.");
        }
        await trial.RequireCustodyAsync(changed);
        Console.WriteLine("Independent denial, new owner, missing reference, stable bytes, sealed deltas and static focus verified.");
    }

    private static string PreviousReference() => """
        {"schemaVersion":1,"repository":"sample","generation":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","producer":"native-tests",
        "claims":[{"configuration":"alpha-verify","kind":"capability","claim":"alpha.login","isDefault":true,"ambiguous":false,
        "omissions":["ui"],"prerequisites":[],"members":[],"obligations":[
        {"scenario":"alpha.accept","outcome":"positive","project":"alpha","framework":"net11.0","profile":"unit","occurrence":"valid"},
        {"scenario":"alpha.deny","outcome":"denial","project":"alpha","framework":"net11.0","profile":"unit","occurrence":"denied"}]}],
        "members":[
        {"project":"alpha","framework":"net11.0","profile":"unit","claim":"alpha.login","scenario":"alpha.deny","occurrence":"denied","namespace":"Synthetic","type":"Access","method":"Denied","secondary":false},
        {"project":"alpha","framework":"net11.0","profile":"unit","claim":"alpha.login","scenario":"alpha.accept","occurrence":"valid","namespace":"Synthetic","type":"Access","method":"Allowed","secondary":false}]}
        """.ReplaceLineEndings("") + "\n";

    private async Task RequireCustodyAsync(JsonElement answer)
    {
        string payload = Path.Combine(fixture.Store, answer.Text("run"), "payload");
        foreach (string file in new[] { "membership.json", "changes.json", "discovery.json" })
        {
            string path = Path.Combine(payload, file);
            byte[] original = File.ReadAllBytes(path);
            File.AppendAllText(path, " ");
            await RequireBlockedAsync();
            File.WriteAllBytes(path, original);
        }
    }

    private async Task RequireBlockedAsync()
    {
        JsonElement refusal = await InvokeAsync(exit: 8, launches: 0, "compare", "membership");
        if (refusal.GetProperty("reasons")[0].GetString() != "unresolved")
        {
            throw new InvalidDataException("Contradictory recovery evidence did not block comparison.");
        }
    }

    private string Expected()
    {
        string metadata = Path.Combine(fixture.Checkout, ".islamu", "devtools");
        string inputs = ComparisonFixture.Digest(Path.Combine(metadata, "repository.json")) +
            ComparisonFixture.Digest(Path.Combine(metadata, "requirements.json"));
        string generation = ComparisonFixture.Hash(Convert.FromHexString(inputs));
        return $$"""
            {"schemaVersion":1,"repository":"sample","generation":"{{generation}}","producer":"native-tests","claims":[
            {"configuration":"alpha-verify","kind":"capability","claim":"alpha.login","isDefault":false,"ambiguous":true,"omissions":[],"prerequisites":[],"members":[],"obligations":[
            {"scenario":"alpha.accept","outcome":"positive","project":"alpha","framework":"net11.0","profile":"unit","occurrence":"valid"}]},
            {"configuration":"beta-verify","kind":"capability","claim":"beta.login","isDefault":false,"ambiguous":true,"omissions":[],"prerequisites":[],"members":[],"obligations":[
            {"scenario":"beta.accept","outcome":"positive","project":"beta","framework":"net11.0","profile":"unit","occurrence":"valid"}]}],"members":[
            {"project":"alpha","framework":"net11.0","profile":"unit","claim":"alpha.login","scenario":"alpha.accept","occurrence":"valid","namespace":"Synthetic","type":"Access","method":"Allowed","secondary":false},
            {"project":"beta","framework":"net11.0","profile":"unit","claim":"beta.login","scenario":"beta.accept","occurrence":"valid","namespace":"Synthetic","type":"Access","method":"Allowed","secondary":false}]}
            """.ReplaceLineEndings("") + "\n";
    }

    private void RequireProposal(JsonElement reply, string expected, int added, int removed)
    {
        string key = reply.Text("run");
        if (!Guid.TryParseExact(key, "N", out _))
        {
            throw new InvalidDataException("Invalid comparison run.");
        }
        string run = Path.Combine(fixture.Store, key);
        string path = Path.Combine(run, "payload", "membership.json");
        JsonObject receipt = ComparisonFixture.Read(Path.Combine(run, "receipt.json"));
        JsonObject seal = ComparisonFixture.Read(Path.Combine(run, "seal.json"));
        if (File.ReadAllText(path) != expected || ComparisonFixture.Digest(path) != reply.Text("proposalDigest") ||
            seal["receipt"]!.ToString() != ComparisonFixture.Digest(Path.Combine(run, "receipt.json")) ||
            receipt["outputBinding"]!.ToString() != reply.Text("proposalDigest") ||
            receipt["discovery"]!["nativeDigest"]!.ToString() != ComparisonFixture.Digest(Path.Combine(run, "payload", "discovery.json")) ||
            receipt["discovery"]!["changesDigest"]!.ToString() != ComparisonFixture.Digest(Path.Combine(run, "payload", "changes.json")) ||
            reply.GetProperty("added").GetInt32() != added || reply.GetProperty("removed").GetInt32() != removed ||
            !reply.GetProperty("obligationsMatch").GetBoolean())
        {
            throw new InvalidDataException("Incorrect comparison projection or private digest.");
        }
    }

    private async Task<JsonElement> CompareAsync(int exit, string state)
    {
        JsonElement reply = await InvokeAsync(exit, launches: 4, "compare", "membership");
        if (reply.Text("purpose") != "compare-membership" || reply.Text("strength") != "comparison-only" ||
            reply.Text("outcome") != state || reply.Text("settlement") != "settled")
        {
            throw new InvalidDataException("Comparison strength or state changed.");
        }
        return reply;
    }

    private async Task<JsonElement> InvokeAsync(int exit, int launches, params string[] arguments)
    {
        var start = SdkProbe.IsolatedHost(fixture.Checkout);
        start.Environment["HOME"] = fixture.Home;
        start.Environment["DOTNET_CLI_HOME"] = fixture.Home;
        string trace = Path.Combine(fixture.Home, Guid.NewGuid().ToString("N") + ".trace");
        string host = start.FileName;
        start.FileName = "/usr/bin/strace";
        foreach (string token in new[] { "-f", "-s", "4096", "-e", "trace=execve", "-o", trace, "--", host, entry }
            .Concat(arguments).Append("--format").Append("json"))
        {
            start.ArgumentList.Add(token);
        }
        int before = Directory.EnumerateDirectories(fixture.Store).Count();
        SdkObservation result = await SdkProbe.ObserveProcessAsync(start);
        string[] lines = [.. File.ReadLines(trace).Where(line => line.Contains("execve(\"/runtime/dotnet\"", StringComparison.Ordinal))];
        using JsonDocument document = NativeJson.Parse(result.StandardOutput);
        JsonElement answer = document.RootElement;
        if (result.ExitCode != exit || result.StandardError.Length != 0 ||
            answer.GetProperty("operationsStarted").GetInt32() != launches ||
            Directory.EnumerateDirectories(fixture.Store).Count() != before + launches ||
            result.StandardOutput.Contains(fixture.Home, StringComparison.Ordinal) ||
            Directory.EnumerateDirectories(fixture.Store).Any(run => File.Exists(Path.Combine(run, "scratch", "body"))))
        {
            throw new InvalidDataException($"Comparison expected exit {exit} with {launches} starts; saw {result.ExitCode} and {lines.Length} runtime entries.");
        }
        string[] discoveries = [.. lines.Where(line => line.Contains("\"/module/", StringComparison.Ordinal))];
        if (lines.Count(line => line.Contains("\"msbuild\"", StringComparison.Ordinal)) != launches / 2 ||
            discoveries.Length != launches / 2 || discoveries.Any(line =>
                !line.Contains("\"--list-tests\", \"json\", \"--no-banner\", \"--config-file\", \"/settings/isolated.json\", \"--results-directory\", \"/tmp/results\"]", StringComparison.Ordinal)))
        {
            throw new InvalidDataException("Unexpected launch or non-isolated native discovery.");
        }
        if (launches != 0 && (discoveries.Count(line => line.Contains("\"/module/alpha.dll\"", StringComparison.Ordinal)) != 1 ||
            discoveries.Count(line => line.Contains("\"/module/beta.dll\"", StringComparison.Ordinal)) != 1 ||
            !lines.Take(2).All(line => line.Contains("\"msbuild\"", StringComparison.Ordinal))))
        {
            throw new InvalidDataException("Discovery missed an owner or started before both builds.");
        }
        return answer.Clone();
    }
}
