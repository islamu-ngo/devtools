using System.Runtime.Versioning;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal sealed class VerificationDelivery(ComparisonFixture fixture, string entry)
{
    internal async Task VerifyAsync()
    {
        string clean = await RequireDeliveryFailureAsync("Passed", decision: 2);
        await RequireOriginalAsync(clean);
        VerificationFixture.SetAlpha(fixture, fail: true);
        fixture.Provision();
        await RequireDeliveryFailureAsync("AssertionFailed", decision: 1);
        VerificationFixture.SetAlpha(fixture);
        VerificationFixture.AddHook(fixture, "alpha", """
            [After(Test)]
            public void ExtraArtifact()
            {
                Directory.CreateDirectory("/tmp/results");
                File.WriteAllText("/tmp/results/extra.txt", "unexpected");
            }
            """);
        fixture.Provision();
        await RequireDeliveryFailureAsync("InvalidResponse", decision: 0);
        // A truthful incomplete receipt settles the child. Only the rehashed promotion must block admission.
        var comparison = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 4, "compare", "membership");
        if (comparison.Launches.Length != 4 || comparison.Answer.Text("outcome") != "unchanged")
        {
            throw new InvalidDataException("A settled transport failure prevented a fresh comparison.");
        }
    }

    private async Task<string> RequireDeliveryFailureAsync(string outcome, int decision)
    {
        Console.WriteLine($"Checking failed verification delivery after {outcome}.");
        var before = Directory.EnumerateDirectories(fixture.Store).ToHashSet(StringComparer.Ordinal);
        var start = SdkProbe.IsolatedHost(fixture.Checkout);
        start.Environment["HOME"] = fixture.Home;
        start.Environment["DOTNET_CLI_HOME"] = fixture.Home;
        string host = start.FileName;
        start.FileName = "/usr/bin/bash";
        foreach (string token in new[] { "-c", "exec \"$@\" >/dev/full", "delivery", host, entry,
            "verify", "alpha.login", "--format", "json" })
        {
            start.ArgumentList.Add(token);
        }
        var result = await SdkProbe.ObserveProcessAsync(start);
        string[] runs = [.. Directory.EnumerateDirectories(fixture.Store).Except(before)];
        if (result.ExitCode != 11 || result.StandardOutput.Length != 0 || result.StandardError.Length != 0 ||
            runs.Length != 3 || runs.Any(path => !File.Exists(Path.Combine(path, "launch.json")) ||
                !File.Exists(Path.Combine(path, "seal.json"))))
        {
            throw new InvalidDataException($"Delivery after {outcome}: exit {result.ExitCode}, {runs.Length} runs.");
        }

        string run = runs.Single(path => File.Exists(Path.Combine(path, "scratch", "body")));
        string note = Path.Combine(run, "delivery-failed.json");
        string report = Path.Combine(run, "payload", "assertions.json");
        string original = Directory.GetFiles(Path.Combine(run, "scratch", "results"), "*.tunit-report.json").Single();
        var seal = ComparisonFixture.Read(Path.Combine(run, "seal.json"));
        var receipt = ComparisonFixture.Read(Path.Combine(run, "receipt.json"));
        var body = File.ReadAllLines(Path.Combine(run, "scratch", "body")).Order(StringComparer.Ordinal).ToArray();
        if (body is not ["alpha-denial", "shared"] ||
            runs.Count(path => File.Exists(Path.Combine(path, "delivery-failed.json"))) != 1 || !File.Exists(note) ||
            File.ReadAllText(note) != """{"schemaVersion":1,"delivery":"failed"}""" ||
            seal["receipt"]!.ToString() != ComparisonFixture.Digest(Path.Combine(run, "receipt.json")) ||
            receipt["outcome"]!.ToString() != outcome || receipt["completion"]!.ToString() != "AssertionsInspected" ||
            receipt["assertion"]!["decision"]!.GetValue<int>() != decision ||
            receipt["outputBinding"]!.ToString() != ComparisonFixture.Digest(report) ||
            ComparisonFixture.Digest(report) != ComparisonFixture.Digest(original))
        {
            throw new InvalidDataException($"Failed delivery changed or lost the {outcome} assertion binding.");
        }
        string[] statuses = [.. ComparisonFixture.Read(original)["groups"]!.AsArray()
            .SelectMany(group => group!["tests"]!.AsArray()).Select(row => row!["status"]!.ToString()).Order(StringComparer.Ordinal)];
        if ((outcome == "AssertionFailed" ? statuses is not ["error", "passed"] : statuses is not ["passed", "passed"]) ||
            File.Exists(Path.Combine(run, "scratch", "results", "extra.txt")) != (outcome == "InvalidResponse"))
        {
            throw new InvalidDataException("Unexpected original assertion or transport fault.");
        }
        if (outcome == "InvalidResponse")
        {
            await DiscoveryRecovery.RequireRejectionAsync(run, "receipt", "promoted transport with extra result", record =>
            {
                record["assertion"]!["cleanTransport"] = true;
                record["assertion"]!["decision"] = 2;
                record["outcome"] = "Passed";
            }, RequireBlockedAsync);
        }
        return original;
    }

    private async Task RequireOriginalAsync(string original)
    {
        string held = Path.Combine(fixture.Home, "held-original.json");
        File.Move(original, held);
        try
        {
            await RequireBlockedAsync();
            File.Copy(held, original);
            File.AppendAllText(original, " ");
            await RequireBlockedAsync();
        }
        finally
        {
            File.Move(held, original, overwrite: true);
        }
    }

    private async Task RequireBlockedAsync()
    {
        var refusal = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 0, "compare", "membership");
        if (refusal.Launches.Length != 0 || refusal.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
        {
            throw new InvalidDataException("Contradictory assertion transport admitted new work.");
        }
    }
}
