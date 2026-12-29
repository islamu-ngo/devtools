using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;
using DevTools.Conformance.Suites;

namespace DevTools.Conformance.Verification;

/// <summary>Hold the first owner at a real body entry. Disturb only this request's synthetic worker.</summary>
[SupportedOSPlatform("linux")]
internal sealed class VerificationInterruption(ComparisonFixture fixture, string entry, string aggregate)
{
    internal async Task VerifyAsync()
    {
        VerificationFixture.SetAlpha(fixture, wait: true);
        fixture.Provision();
        await InterruptAsync(cancel: true);
        await InterruptAsync(cancel: false);
    }

    internal async Task ChallengeAsync(VerificationFault fault)
    {
        if (fault == VerificationFault.SignalAfterReport)
        {
            VerificationFixture.SetAlpha(fixture, fail: true, holdExit: true);
            fixture.Provision();
            var (observed, run, paths) = await ObserveAsync(VerificationSignal.AfterReport, "published");
            VerificationSignal.RequireFailure(observed, run, paths);
            return;
        }
        if (fault == VerificationFault.LostOriginal)
        {
            SuiteFixture.SetBeta(fixture, method: "Denied", retry: false, wait: true);
            fixture.Provision();
            await LoseOriginalAsync();
            return;
        }
        if (fault == VerificationFault.BeforeRelease)
        {
            await CancelLauncherAsync();
            return;
        }
        if (fault == VerificationFault.CancelledParent)
        {
            VerificationFixture.SetAlpha(fixture, wait: true);
            fixture.Provision();
            var (cancelled, prefix) = await InterruptAsync(cancel: true);
            await VerificationPeers.RequireMaterializedAsync(prefix, RequireBlockedAsync);
            var (later, _, paths) = await ObserveAsync((_, run, _) =>
                File.WriteAllText(Path.Combine(run, "scratch", "release"), "continue"));
            if (later.ExitCode != 0 || paths.Length != 6)
            {
                throw new InvalidDataException("Expected a second complete verification.");
            }
            await VerificationChallenges.CrossParentAsync(cancelled, paths, RequireBlockedAsync);
            await VerificationPrefix.WithPendingReportAsync(paths, RequireBlockedAsync);
            await new VerificationProvenance(fixture, entry).RequireLocalFreezeAsync(cancelled, paths);
            return;

            async Task RequireBlockedAsync()
            {
                var refusal = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 0, "compare", "membership");
                if (refusal.Launches.Length != 0 || refusal.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
                {
                    throw new InvalidDataException("A contradictory verification store allowed new work.");
                }
            }
        }
        bool timeout = fault == VerificationFault.Deadline;
        VerificationFixture.SetAlpha(fixture, wait: true, fail: !timeout);
        fixture.Provision();
        var plan = (await ObservedInvocation.CaptureAsync(fixture, entry, 0, 0, "verify", aggregate, "--plan")).Answer;
        var (result, active, runs) = await ObserveAsync((_, run, _) =>
        {
            switch (fault)
            {
                case VerificationFault.MissingInput:
                    File.Move(Path.Combine(fixture.Checkout, "modules", "beta", "Access.cs"), Path.Combine(fixture.Home, "held-input"));
                    break;
                case VerificationFault.ReceiptCollision:
                    Directory.CreateDirectory(Path.Combine(run, "receipt.json"));
                    break;
                case VerificationFault.PayloadCollision:
                    Directory.CreateDirectory(Path.Combine(run, "payload", "assertions.json.pending"));
                    break;
                case VerificationFault.Deadline:
                    return;
                default:
                    throw new InvalidDataException("Unknown interruption.");
            }
            File.WriteAllText(Path.Combine(run, "scratch", "release"), "continue");
        });
        using var document = NativeJson.Parse(result.StandardOutput);
        var answer = document.RootElement;
        bool scope = answer.TryGetProperty("selectionRef", out var pin) && pin.GetString() == plan.Text("selectionRef") &&
            answer.Text("scope") == aggregate && answer.Text("declarations") == plan.Text("generation") &&
            answer.Text("policy") == plan.Text("policyGeneration") &&
            answer.GetProperty("requiredObservations").GetInt32() == plan.GetProperty("requiredObservations").GetInt32() &&
            answer.GetProperty("requiredRows").EnumerateArray().Select(id => id.GetString())
                .SequenceEqual(plan.GetProperty("requiredRows").EnumerateArray().Select(row => row.Text("id")));
        int batches = answer.GetProperty("assertionBatches").GetInt32();
        bool sealedRun = File.Exists(Path.Combine(active, "seal.json"));
        if (!timeout)
        {
            string payload = Path.Combine(active, "payload", "assertions.json");
            string original = Directory.GetFiles(Path.Combine(active, "scratch", "results"), "*.tunit-report.json").Single();
            if (fault == VerificationFault.PayloadCollision ? File.Exists(payload) :
                ComparisonFixture.Digest(original) != ComparisonFixture.Digest(payload))
            {
                throw new InvalidDataException("Unexpected original publication.");
            }
            using var report = NativeJson.Read(new FileInfo(original));
            if (report.RootElement.GetProperty("summary").GetProperty("failed").GetInt32() != 1)
            {
                throw new InvalidDataException("Missing original Alpha failure.");
            }
        }
        if (!scope || result.ExitCode != (timeout ? 8 : 5) || result.StandardError.Length != 0 ||
            answer.Text("outcome") != (timeout ? "incomplete" : "failed") || answer.Text("authority") != "none" ||
            answer.GetProperty("reasons")[0].GetString() != (timeout ? "timed-out" : "assertion-failed") ||
            answer.GetProperty("complete").GetBoolean() || answer.Text("run") != Path.GetFileName(active) ||
            batches != 1 || runs.Length != 5 || answer.GetProperty("operationsStarted").GetInt32() != 5 ||
            answer.Text("settlement") != (sealedRun ? "settled" : "unknown") ||
            sealedRun != (fault is not (VerificationFault.ReceiptCollision or VerificationFault.PayloadCollision)))
        {
            throw new InvalidDataException($"exit {result.ExitCode}, parent {scope}, batches {batches}, sealed {sealedRun}.");
        }
        Console.WriteLine($"{fault}: parent scope, outcome and independent settlement confirmed.");
    }

    private async Task LoseOriginalAsync()
    {
        var (result, active, runs) = await ObserveAsync((_, run, paths) =>
        {
            string prior = paths.Single(path => File.Exists(Path.Combine(path, "payload", "assertions.json")));
            string report = Path.Combine(prior, "payload", "assertions.json");
            var receipt = ComparisonFixture.Read(Path.Combine(prior, "receipt.json"));
            if (receipt["outcome"]!.ToString() != "Passed" || receipt["outputBinding"]!.ToString() != ComparisonFixture.Digest(report) ||
                !File.Exists(Path.Combine(prior, "seal.json")))
            {
                throw new InvalidDataException("No sealed Alpha success.");
            }
            File.Move(report, Path.Combine(fixture.Home, "held-original"));
            File.WriteAllText(Path.Combine(run, "scratch", "release"), "continue");
        }, marker: "denial");
        using var document = NativeJson.Parse(result.StandardOutput);
        var answer = document.RootElement;
        if (result.ExitCode != 8 || result.StandardError.Length != 0 || answer.Text("authority") != "none" ||
            answer.GetProperty("complete").GetBoolean() || answer.Text("settlement") != "unknown" ||
            answer.GetProperty("reasons")[0].GetString() != "unresolved" || answer.Text("run") != Path.GetFileName(active) ||
            runs.Length != 6 || answer.GetProperty("assertionBatches").GetInt32() != 2 ||
            answer.GetProperty("operationsStarted").GetInt32() != 6)
        {
            throw new InvalidDataException($"Lost original: exit {result.ExitCode}, authority {answer.Text("authority")}.");
        }
        Console.WriteLine("Missing earlier original prevented aggregate success.");
    }

    private async Task CancelLauncherAsync()
    {
        var (result, active, runs) = await ObserveAsync((cli, _, _) => cli.Signal(PosixSignal.SIGTERM), marker: null);
        VerificationSignal.RequireCancelled(result, active, runs);
    }

    private async Task<(SdkObservation Result, string Active, string[] Runs)> ObserveAsync(
        Action<System.Diagnostics.Process, string, string[]> atEntry, string? marker = "shared")
    {
        var before = Directory.EnumerateDirectories(fixture.Store).ToHashSet(StringComparer.Ordinal);
        var start = SdkProbe.IsolatedHost(fixture.Checkout);
        start.Environment["HOME"] = fixture.Home;
        start.Environment["DOTNET_CLI_HOME"] = fixture.Home;
        foreach (string token in new[] { entry, "verify", aggregate, "--format", "json" })
        {
            start.ArgumentList.Add(token);
        }
        string? active = null;
        var result = await SdkProbe.ObserveControlledAsync(start, async (cli, deadline) =>
        {
            while (!cli.HasExited)
            {
                active = NewRuns().SingleOrDefault(run => marker is null
                    ? File.Exists(Path.Combine(run, "launch.json")) &&
                        ComparisonFixture.Read(Path.Combine(run, "intent.json"))["assertion"] is not null
                    : File.Exists(Path.Combine(run, "scratch", "body")) &&
                        File.ReadAllLines(Path.Combine(run, "scratch", "body")).Contains(marker, StringComparer.Ordinal));
                if (active is not null)
                {
                    atEntry(cli, active, NewRuns());
                    return;
                }
                await Task.Delay(TimeSpan.FromMilliseconds(marker is null ? 1 : 15), deadline);
            }
        });
        return (result, active ?? throw new InvalidDataException($"No expected entry before exit {result.ExitCode}."), NewRuns());

        string[] NewRuns() => [.. Directory.EnumerateDirectories(fixture.Store).Except(before)];
    }

    internal async Task<string?> CancelAtReviewAsync()
    {
        var (result, active, runs) = await ObserveAsync((cli, run, _) =>
        {
            using var review = new FileSystemWatcher(fixture.Policy, "host.json") { NotifyFilter = NotifyFilters.LastAccess };
            File.WriteAllText(Path.Combine(run, "scratch", "release"), "continue");
            if (review.WaitForChanged(WatcherChangeTypes.Changed, 10000).TimedOut)
            {
                throw new InvalidDataException("Final policy review not observed.");
            }
            cli.Signal(PosixSignal.SIGTERM);
        }, marker: "denial");
        using var document = NativeJson.Parse(result.StandardOutput);
        var answer = document.RootElement;
        using var seal = NativeJson.Read(new FileInfo(Path.Combine(active, "seal.json")));
        using var receipt = NativeJson.ReadSealed(new FileInfo(Path.Combine(active, "receipt.json")), seal.RootElement.Text("receipt"));
        var observed = receipt.RootElement;
        Console.WriteLine($"Signal during final review: exit {result.ExitCode}, {observed.Text("completion")}, {observed.Text("outcome")}.");
        return result.ExitCode == 7 && result.StandardError.Length == 0 && runs.Length == 6 &&
            answer.Text("authority") == "none" && answer.GetProperty("reasons")[0].GetString() == "cancelled" &&
            observed.Text("completion") == "CallerCancelled" && observed.Text("outcome") == "Cancelled" &&
            observed.GetProperty("assertion").GetProperty("decision").GetInt32() == 2 ? null : "Final review missed cancellation.";
    }

    private async Task<(string Active, string[] Runs)> InterruptAsync(bool cancel)
    {
        var (result, active, runs) = await ObserveAsync((cli, run, observedRuns) =>
        {
            if (cancel)
            {
                cli.Signal(PosixSignal.SIGTERM);
                return;
            }
            VerificationFixture.ChangeRuntime(observedRuns);
            File.WriteAllText(Path.Combine(run, "scratch", "release"), "continue");
        });
        using var document = NativeJson.Parse(result.StandardOutput);
        var answer = document.RootElement;
        if (result.ExitCode != (cancel ? 7 : 9) || result.StandardError.Length != 0 ||
            answer.GetProperty("complete").GetBoolean() || answer.Text("settlement") != "settled" ||
            answer.GetProperty("reasons")[0].GetString() != (cancel ? "cancelled" : "drift") ||
            answer.GetProperty("assertionBatches").GetInt32() != 1 || answer.GetProperty("operationsStarted").GetInt32() != 5 ||
            answer.Text("run") != Path.GetFileName(active) || runs.Length != 5 ||
            runs.Any(run => !File.Exists(Path.Combine(run, "seal.json")) ||
                (run != active && File.Exists(Path.Combine(run, "scratch", "body")))))
        {
            throw new InvalidDataException($"Interrupted verification did not stop at Alpha; exit {result.ExitCode}.");
        }
        VerificationEvidence.RequireInterruption(active, cancel);
        Console.WriteLine(cancel ? "Caller cancellation settled without an original report." :
            "Changed peer runtime stopped the second assertion despite a clean first report.");
        return (active, runs);
    }

}
