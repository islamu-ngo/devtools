using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal sealed class VerificationCancellation(ComparisonFixture fixture, string entry, string aggregate)
{
    internal async Task CancelDiscoveryAsync()
    {
        var before = Directory.EnumerateDirectories(fixture.Store).ToHashSet(StringComparer.Ordinal);
        string? active = null;
        var result = await SdkProbe.ObserveControlledAsync(VerificationFixture.Start(fixture, entry, aggregate, "json"), async (cli, deadline) =>
        {
            while (!cli.HasExited)
            {
                string[] paths = NewRuns();
                if (paths.Length == 3)
                {
                    active = paths.Single(run => !File.Exists(Path.Combine(run, "seal.json")));
                    string payload = Path.Combine(active, "payload");
                    if (Directory.Exists(payload))
                    {
                        using var watch = new FileSystemWatcher(payload, "discovery.json");
                        if (watch.WaitForChanged(WatcherChangeTypes.Created | WatcherChangeTypes.Renamed, 10000).TimedOut)
                        {
                            throw new InvalidDataException("Discovery publication not observed.");
                        }
                        cli.Signal(PosixSignal.SIGTERM);
                        return;
                    }
                }
                await Task.Delay(TimeSpan.FromMilliseconds(5), deadline);
            }
        });
        using var document = NativeJson.Parse(result.StandardOutput);
        var answer = document.RootElement;
        string[] runs = NewRuns();
        Console.WriteLine($"Discovery review: exit {result.ExitCode}, {runs.Length} directories, {answer.Text("settlement")}.");
        if (active is null || result.ExitCode != 7 || result.StandardError.Length != 0 || runs.Length != 3 ||
            runs.Any(run => !File.Exists(Path.Combine(run, "seal.json")) || File.Exists(Path.Combine(run, "scratch", "body"))) ||
            answer.GetProperty("operationsStarted").GetInt32() != 3 || answer.GetProperty("assertionBatches").GetInt32() != 0 ||
            answer.Text("authority") != "none" || answer.Text("settlement") != "settled" ||
            answer.GetProperty("reasons")[0].GetString() != "cancelled" || answer.Text("run") != Path.GetFileName(active))
        {
            throw new InvalidDataException("Cancellation lost a published discovery or started another operation.");
        }
        using var seal = NativeJson.Read(new FileInfo(Path.Combine(active, "seal.json")));
        using var receipt = NativeJson.ReadSealed(new FileInfo(Path.Combine(active, "receipt.json")), seal.RootElement.Text("receipt"));
        string digest = ComparisonFixture.Digest(Path.Combine(active, "payload", "discovery.json"));
        if (receipt.RootElement.Text("completion") != "CallerCancelled" || receipt.RootElement.Text("outcome") != "Cancelled" ||
            receipt.RootElement.Text("outputBinding") != digest || receipt.RootElement.GetProperty("discovery").Text("nativeDigest") != digest)
        {
            throw new InvalidDataException("Cancelled discovery lost its original binding.");
        }
        await VerificationPrefix.RequireDistinctAsync(fixture, entry, aggregate, runs);

        string[] NewRuns() => [.. Directory.EnumerateDirectories(fixture.Store).Except(before)];
    }

    internal async Task CancelBeforeIntentAsync()
    {
        var before = Directory.EnumerateDirectories(fixture.Store).ToHashSet(StringComparer.Ordinal);
        bool signalled = false;
        var result = await SdkProbe.ObserveControlledAsync(VerificationFixture.Start(fixture, entry, aggregate, "json"), async (cli, deadline) =>
        {
            while (!cli.HasExited)
            {
                string[] paths = NewRuns();
                if (paths.Length == 4)
                {
                    // The first sealed discovery is read once by store reconciliation, then by the live freeze.
                    string first = paths.Single(run => File.Exists(Path.Combine(run, "payload", "discovery.json")));
                    using var watch = new FileSystemWatcher(first, "intent.json") { NotifyFilter = NotifyFilters.LastAccess };
                    for (int i = 0; i < 2; i++)
                    {
                        if (watch.WaitForChanged(WatcherChangeTypes.Changed, 10000).TimedOut)
                        {
                            throw new InvalidDataException("Pre-dispatch review not observed.");
                        }
                    }
                    cli.Signal(PosixSignal.SIGTERM);
                    signalled = true;
                    return;
                }
                await Task.Delay(TimeSpan.FromMilliseconds(10), deadline);
            }
        });
        using var document = NativeJson.Parse(result.StandardOutput);
        var answer = document.RootElement;
        string[] runs = NewRuns();
        Console.WriteLine($"Signal during freeze: exit {result.ExitCode}, {runs.Length} directories, {answer.Text("settlement")}.");
        if (!signalled || result.ExitCode != 7 || result.StandardError.Length != 0 || runs.Length != 4 ||
            runs.Any(run => !File.Exists(Path.Combine(run, "seal.json")) || File.Exists(Path.Combine(run, "scratch", "body"))) ||
            answer.GetProperty("operationsStarted").GetInt32() != 4 || answer.GetProperty("assertionBatches").GetInt32() != 0 ||
            answer.Text("authority") != "none" || answer.GetProperty("reasons")[0].GetString() != "cancelled")
        {
            throw new InvalidDataException("Cancellation during validation left an assertion intent or lost its cause.");
        }

        string[] NewRuns() => [.. Directory.EnumerateDirectories(fixture.Store).Except(before)];
    }
}
