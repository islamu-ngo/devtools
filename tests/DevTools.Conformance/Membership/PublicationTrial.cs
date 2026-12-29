using System.Runtime.Versioning;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Suites;
using DevTools.Conformance.Verification;

namespace DevTools.Conformance.Membership;

[SupportedOSPlatform("linux")]
internal sealed class PublicationTrial(ComparisonFixture fixture, string entry)
{
    internal static async Task VerifyAsync(RepositoryLayout layout, QualificationBaseline baseline, string entry)
    {
        List<string> failures = [];
        await CheckAsync("live missing UID", trial => trial.LiveAsync());
        await CheckAsync("sealed missing UID", trial => trial.MissingUidAsync());
        await CheckAsync("cancelled comparison mapping", trial => trial.CancelledAsync(owners: 1), includeBeta: false);
        await CheckAsync("cancelled comparison peers", trial => trial.CancelledAsync(owners: 2));
        await CheckAsync("comparison permissions", trial => trial.ComparisonAsync());
        await CheckAsync("assertion permissions", trial => trial.AssertionAsync());
        await CheckAsync("unrelated broken hook", trial => trial.OverrideAsync(collision: false));
        await CheckAsync("colliding broken hook", trial => trial.OverrideAsync(collision: true));
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }

        async Task CheckAsync(string label, Func<PublicationTrial, Task> check, bool includeBeta = true)
        {
            Console.WriteLine($"Checking {label}.");
            try
            {
                await check(new PublicationTrial(new ComparisonFixture(layout, baseline, includeBeta), entry));
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{label}: {error.Message}");
            }
        }
    }

    private async Task LiveAsync()
    {
        SuiteFixture.SetSource(fixture, "alpha", """
            using TUnit.Core;
            namespace Synthetic;
            public sealed class Access
            {
                [System.Runtime.CompilerServices.ModuleInitializer]
                public static void Publish()
                {
                    Directory.CreateDirectory("/tmp/results");
                    Console.WriteLine("{\"schemaVersion\":1,\"tests\":[{}]}");
                    Environment.Exit(0);
                }

                [Test]
                public void Allowed() => File.WriteAllText("/tmp/body", "entered");
            }
            """);
        await fixture.BindAsync();
        var result = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 3, "compare", "membership");
        if (result.Launches.Length != 3 || !result.Launches[2].Contains("\"--list-tests\"", StringComparison.Ordinal) ||
            result.Answer.Text("settlement") != "unknown" || result.Answer.GetProperty("complete").GetBoolean() ||
            result.Runs.Count(run => File.Exists(Path.Combine(run, "seal.json"))) != 2 ||
            result.Runs.Any(run => File.Exists(Path.Combine(run, "scratch", "body"))))
        {
            throw new InvalidDataException("Malformed discovery lost launch facts or released a successor.");
        }
        await RequireBlockedAsync();
    }

    private async Task<string> InitialAsync()
    {
        await fixture.BindAsync();
        var initial = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 4, "compare", "membership");
        if (initial.Answer.Text("outcome") != "initial" || initial.Launches.Length != 4)
        {
            throw new InvalidDataException("Missing initial comparison.");
        }
        return Path.Combine(fixture.Store, initial.Answer.Text("run"));
    }

    private async Task CancelledAsync(int owners)
    {
        await fixture.BindAsync();
        var initial = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 2 * owners, "compare", "membership");
        string run = Path.Combine(fixture.Store, initial.Answer.Text("run"));
        string payload = Path.Combine(run, "payload");
        string receipt = Path.Combine(run, "receipt.json");
        string seal = Path.Combine(run, "seal.json");
        byte[] originalReceipt = File.ReadAllBytes(receipt);
        byte[] originalSeal = File.ReadAllBytes(seal);
        var stopped = ComparisonFixture.Read(receipt);
        var binding = ComparisonFixture.Read(seal);
        var intent = ComparisonFixture.Read(Path.Combine(run, "intent.json"));
        if (initial.Answer.Text("outcome") != "initial" || intent["discovery"]!["priorDiscoveries"]?.AsArray().Count != owners - 1 ||
            intent["discovery"]!["mapping"]!["occurrence"]!.ToString() != "case.occurrence" ||
            !File.Exists(Path.Combine(payload, "repository.json")))
        {
            throw new InvalidDataException("Expected one final comparison discovery and its captured declarations.");
        }
        // Hold out the publications; retain declarations, launch, inputs and every other seal component.
        var held = Directory.CreateTempSubdirectory("comparison-");
        try
        {
            foreach (string name in new[] { "discovery.json", "changes.json", "membership.json" })
            {
                File.Move(Path.Combine(payload, name), Path.Combine(held.FullName, name));
            }
            stopped["completion"] = "CallerCancelled";
            stopped["outcome"] = "Cancelled";
            stopped["outputBinding"] = null;
            stopped["discovery"] = null;
            File.WriteAllText(receipt, stopped.ToJsonString());
            binding["receipt"] = ComparisonFixture.Digest(receipt);
            File.WriteAllText(seal, binding.ToJsonString());
            await RequireAllowedAsync();
            if (owners == 1)
            {
                await DiscoveryRecovery.RequireRejectionAsync(run, "intent", "undeclared occurrence key",
                    record => record["discovery"]!["mapping"]!["occurrence"] = "other.occurrence", RequireBlockedAsync);
                await DiscoveryRecovery.RequireDomainAsync(run, RequireAllowedAsync, RequireBlockedAsync);
            }
            else
            {
                await DiscoveryRecovery.RequireDeclaredPeerAsync(initial.Runs, RequireBlockedAsync);
                await DiscoveryRecovery.RequirePrefixAsync(run, RequireBlockedAsync);
            }
        }
        finally
        {
            File.WriteAllBytes(receipt, originalReceipt);
            File.WriteAllBytes(seal, originalSeal);
            foreach (var file in held.EnumerateFiles())
            {
                file.MoveTo(Path.Combine(payload, file.Name));
            }
            held.Delete();
        }

        async Task RequireAllowedAsync()
        {
            var valid = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 2 * owners, "compare", "membership");
            if (valid.Answer.Text("outcome") != "initial")
            {
                throw new InvalidDataException("Intact cancelled history blocked a fresh comparison.");
            }
        }
    }

    private async Task MissingUidAsync()
    {
        string run = await InitialAsync();
        string path = Path.Combine(run, "payload", "discovery.json");
        byte[] original = File.ReadAllBytes(path);
        var document = ComparisonFixture.Read(path);
        try
        {
            await WithPublicationAsync("missing native UID", RequireBlockedAsync, removeUid: true);
            await WithPublicationAsync("intact native UID", async () =>
            {
                var accepted = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 4, "compare", "membership");
                if (accepted.Answer.Text("outcome") != "initial")
                {
                    throw new InvalidDataException("Reformatted discovery blocked an intact comparison.");
                }
            }, removeUid: false);
        }
        finally
        {
            File.WriteAllBytes(path, original);
        }

        async Task WithPublicationAsync(string label, Func<Task> observe, bool removeUid)
        {
            var copy = document.DeepClone();
            if (removeUid && !copy["tests"]![0]!.AsObject().Remove("uid"))
            {
                throw new InvalidDataException("Missing positive UID.");
            }
            File.WriteAllText(path, " " + copy.ToJsonString());
            string digest = ComparisonFixture.Digest(path);
            await DiscoveryRecovery.RequireRejectionAsync(run, "receipt", label, receipt =>
            {
                var discovery = receipt["discovery"]!;
                if (discovery["nativeDigest"]!.ToString() != ComparisonFixture.Hash(original) ||
                    discovery["nativeDigest"]!.ToString() == digest)
                {
                    throw new InvalidDataException("Expected a distinct replacement for the final discovery.");
                }
                discovery["nativeDigest"] = digest;
            }, observe);
        }
    }

    private async Task ComparisonAsync()
    {
        string run = await InitialAsync();
        foreach (string file in new[] { "discovery.json", "changes.json", "membership.json" })
        {
            await RequirePrivateAsync(Path.Combine(run, "payload", file));
        }
    }

    private async Task AssertionAsync()
    {
        VerificationFixture.Configure(fixture);
        await fixture.BindAsync();
        await new VerificationTrial(fixture, entry).ProvisionAsync();
        var passed = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 6, "verify", "shared.access");
        VerificationEvidence.RequireBodies(passed, ["shared", "alpha-denial", "denial"]);
        await RequirePrivateAsync(Path.Combine(fixture.Store, passed.Answer.Text("run"), "payload", "assertions.json"));
        await new VerificationDelivery(fixture, entry).VerifyAsync();
    }

    private async Task OverrideAsync(bool collision)
    {
        VerificationFixture.Configure(fixture);
        await fixture.BindAsync();
        await new VerificationTrial(fixture, entry).ProvisionAsync();
        await new DamagedPublication(fixture, entry).OverrideAsync(collision);
    }

    private async Task RequirePrivateAsync(string path)
    {
        string digest = ComparisonFixture.Digest(path);
        UnixFileMode mode = File.GetUnixFileMode(path);
        try
        {
            File.SetUnixFileMode(path, mode | UnixFileMode.GroupRead);
            if (mode != (UnixFileMode.UserRead | UnixFileMode.UserWrite) || ComparisonFixture.Digest(path) != digest)
            {
                throw new InvalidDataException("Expected private original and identical publication bytes.");
            }
            Console.WriteLine($"Checking group-readable {Path.GetFileName(path)}.");
            await RequireBlockedAsync();
        }
        finally
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    private async Task RequireBlockedAsync()
    {
        var refusal = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 0, "compare", "membership");
        if (refusal.Launches.Length != 0 || refusal.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
        {
            throw new InvalidDataException("Damaged history did not block comparison.");
        }
    }
}
