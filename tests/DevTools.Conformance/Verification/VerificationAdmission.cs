using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal sealed class VerificationAdmission(ComparisonFixture fixture, string entry, string aggregate)
{
    private enum Prerequisite { Approval, Registration, Declaration }

    internal async Task RequireHostAndHistoryAsync()
    {
        List<string> failures = [];
        await RequireMetadataRefusalAsync(failures);
        await VerificationHistory.RequireComparisonAsync(fixture, entry, failures);
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }
    }

    private async Task RequireMetadataRefusalAsync(List<string> failures)
    {
        var registration = fixture.Host["executionHost"]!["builds"]![0]!;
        foreach (var (field, value) in new[] { ("sdkVersion", "11.0"), ("frameworkMoniker", "invalid") })
        {
            string original = registration[field]!.ToString();
            try
            {
                registration[field] = value;
                fixture.Provision();
                Console.WriteLine($"Checking malformed {field} before admission.");
                var plan = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", aggregate, "--plan");
                var doctor = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "doctor", "verify", aggregate);
                var direct = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", aggregate);
                foreach (var refusal in new[] { plan, doctor, direct })
                {
                    if (refusal.Launches.Length != 0 || refusal.Answer.Text("authority") != "none" ||
                        refusal.Answer.GetProperty("reasons")[0].GetString() !=
                            (refusal == direct ? "unavailable" : "invalid-catalog"))
                    {
                        throw new InvalidDataException("Malformed host was not classified as invalid input.");
                    }
                }
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{field}: {error.Message}");
            }
            finally
            {
                registration[field] = original;
                fixture.Provision();
            }
        }
    }

    internal async Task RequireBootstrapPrecedenceAsync()
    {
        var host = fixture.Host["executionHost"]!.AsObject();
        var comparison = host["comparison"] ?? throw new InvalidDataException("Expected initial comparison.");
        var builds = host["builds"]!.AsArray();
        var beta = builds.Single(row => row!["configuration"]!.ToString() == "beta-build");
        int position = builds.IndexOf(beta);
        try
        {
            host.Remove("comparison");
            fixture.Provision();
            var preview = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 0, "verify", aggregate, "--plan");
            var doctor = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 0, "doctor", "verify", aggregate);
            foreach (var result in new[] { preview, doctor })
            {
                if (result.Answer.Text("readiness") != "unknown" ||
                    result.Answer.GetProperty("reasons")[0].GetString() != "membership-unknown")
                {
                    throw new InvalidDataException("Eligible builds alone cannot establish membership.");
                }
            }
            await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", aggregate);
            builds.RemoveAt(position);
            await RequireMissingBuildAsync();
            host["comparison"] = comparison;
            await RequireMissingBuildAsync();
        }
        finally
        {
            if (comparison.Parent is null)
            {
                host["comparison"] = comparison;
            }
            if (!builds.Contains(beta))
            {
                builds.Insert(position, beta);
            }
            fixture.Provision();
        }

        async Task RequireMissingBuildAsync()
        {
            fixture.Provision();
            var direct = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", aggregate);
            var answer = direct.Answer;
            string? reason = answer.GetProperty("reasons")[0].GetString();
            Console.WriteLine($"Missing Beta build, comparison registered={host.ContainsKey("comparison")}: {reason}.");
            await RequireDiagnosisAsync("unregistered-build", "beta-build");
            if (direct.Launches.Length != 0 || reason != "unregistered-build" ||
                answer.Text("scope") != aggregate || answer.Text("blockedConfiguration") != "beta-build" ||
                answer.GetProperty("requiredRows").EnumerateArray().Select(row => row.GetString()).Order(StringComparer.Ordinal)
                    .ToArray() is not ["alpha-verify", "beta-verify", "both"])
            {
                throw new InvalidDataException($"Membership masked the missing Beta build: {reason}.");
            }
        }
    }

    internal async Task RequirePrerequisitesAsync()
    {
        await ChallengeAsync(Prerequisite.Approval, "beta-verify", "unapproved-configuration");
        await ChallengeAsync(Prerequisite.Approval, "beta-build", "unapproved-configuration");
        await ChallengeAsync(Prerequisite.Registration, "beta-build", "unregistered-build");
        await UnsupportedAsync(build => build["outputType"] = "Library");
        await UnsupportedAsync(build =>
            build["inputs"]!["global.json"] = build["inputs"]!["NuGet.Config"]!.DeepClone());
        await UnsupportedAsync(build =>
        {
            if (!build["inputs"]!.AsObject().Remove("global.json"))
            {
                throw new InvalidDataException("Expected SDK registration.");
            }
        });
        await ChallengeAsync(Prerequisite.Declaration, "beta-build", "missing-build");

        Task UnsupportedAsync(Action<JsonNode> mutate) =>
            ChallengeAsync(Prerequisite.Registration, "beta-build", "unsupported-build", mutate);
    }

    private async Task ChallengeAsync(Prerequisite prerequisite, string key, string reason, Action<JsonNode>? mutate = null)
    {
        (JsonArray records, string? field) = prerequisite switch
        {
            Prerequisite.Approval => (fixture.Approval["configurations"]!.AsArray(), null),
            Prerequisite.Registration => (fixture.Host["executionHost"]!["builds"]!.AsArray(), "configuration"),
            Prerequisite.Declaration => (fixture.Repository["configurations"]!.AsArray(), "id"),
            _ => throw new ArgumentOutOfRangeException(nameof(prerequisite)),
        };
        var missing = records.Single(item => (field is null ? item : item![field])!.ToString() == key);
        int position = records.IndexOf(missing);
        records.RemoveAt(position);
        if (mutate is not null)
        {
            var replacement = missing!.DeepClone();
            mutate(replacement);
            records.Insert(position, replacement);
        }
        fixture.Provision();
        string configuration = prerequisite == Prerequisite.Declaration ? "beta-verify" : key;
        var blocked = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", aggregate);
        var answer = blocked.Answer;
        var before = Directory.EnumerateDirectories(fixture.Store).ToHashSet(StringComparer.Ordinal);
        var plain = await SdkProbe.ObserveProcessAsync(VerificationFixture.Start(fixture, entry, aggregate, "plain"));
        if (blocked.Launches.Length != 0 || !before.SetEquals(Directory.EnumerateDirectories(fixture.Store)) ||
            plain.ExitCode != 3 || plain.StandardError.Length != 0 || plain.StandardOutput.Contains(fixture.Home, StringComparison.Ordinal))
        {
            throw new InvalidDataException("A blocked aggregate was not safely refused.");
        }
        bool jsonScope = answer.Text("authority") == "none" && !answer.GetProperty("complete").GetBoolean() &&
            answer.Text("settlement") == "not-started" && answer.GetProperty("reasons")[0].GetString() == reason &&
            answer.Text("scope") == aggregate && answer.Text("blockedConfiguration") == configuration &&
            answer.GetProperty("requiredObservations").GetInt32() == 3 &&
            answer.GetProperty("requiredRows").EnumerateArray().Select(id => id.GetString()).Order(StringComparer.Ordinal).ToArray()
                is ["alpha-verify", "beta-verify", "both"];
        bool plainScope = new[] { aggregate, "Blocked configuration: " + configuration, reason, "Operations started: 0" }
            .All(value => plain.StandardOutput.Contains(value, StringComparison.Ordinal));
        if (!jsonScope || !plainScope)
        {
            throw new InvalidDataException($"Missing refusal scope for {configuration} ({reason}): JSON {jsonScope}, plain {plainScope}.");
        }
        await RequireDiagnosisAsync(reason, configuration);
        if (prerequisite == Prerequisite.Declaration)
        {
            // Removing a declaration invalidates the entire reviewed membership generation.
            var stale = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", "alpha.login");
            if (stale.Launches.Length != 0 || !before.SetEquals(Directory.EnumerateDirectories(fixture.Store)))
            {
                throw new InvalidDataException("Stale membership must not start an independent owner.");
            }
            records.Insert(position, missing);
            fixture.Provision();
        }
        await RequireIndependentOwnerAsync();
        if (prerequisite != Prerequisite.Declaration)
        {
            if (mutate is not null)
            {
                records.RemoveAt(position);
            }
            records.Insert(position, missing);
            fixture.Provision();
        }
        Console.WriteLine($"Mandatory refusal {configuration} ({reason}); independent Alpha passed.");
    }

    private async Task RequireIndependentOwnerAsync()
    {
        var plan = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 0, "verify", "alpha.login", "--plan");
        var focus = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 3, "verify", "alpha.login");
        VerificationEvidence.Reconcile(plan.Answer, focus);
        if (focus.Launches.Length != 3 || focus.Answer.GetProperty("passedObservations").GetInt32() != 2 ||
            focus.Runs.Select(run => Path.Combine(run, "scratch", "body")).Where(File.Exists)
                .SelectMany(File.ReadLines).Order(StringComparer.Ordinal).ToArray() is not ["alpha-denial", "shared"])
        {
            throw new InvalidDataException("Independent Alpha was not verified.");
        }
    }

    internal async Task RequireLocalMembershipAsync()
    {
        string path = fixture.Candidate;
        string held = Path.Combine(fixture.Home, "held-membership");
        File.Move(path, held);
        try
        {
            await RequireMissingMembershipAsync();
        }
        finally
        {
            File.Move(held, path);
        }
    }

    internal async Task RequireMissingMembershipAsync()
    {
        var direct = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", aggregate);
        if (direct.Launches.Length != 0 || direct.Answer.Text("authority") != "none")
        {
            throw new InvalidDataException("Verification requires reviewed membership.");
        }
        await RequireDiagnosisAsync("membership-unavailable");
    }

    internal async Task RequireDiagnosisAsync(string reason, string? configuration = null)
    {
        var before = Directory.EnumerateDirectories(fixture.Store).ToHashSet(StringComparer.Ordinal);
        var preview = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 0, "verify", aggregate, "--plan");
        var doctor = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "doctor", "verify", aggregate);
        foreach (var inspection in new[] { preview, doctor })
        {
            var answer = inspection.Answer;
            if (inspection.Launches.Length != 0 || answer.Text("readiness") != "blocked" ||
                answer.GetProperty("reasons")[0].GetString() != reason ||
                answer.Text("scope") != aggregate ||
                answer.GetProperty("requiredRows").EnumerateArray().Select(row => row.Text("id")).Order(StringComparer.Ordinal)
                    .ToArray() is not ["alpha-verify", "beta-verify", "both"] ||
                (configuration is not null && answer.Text("blockedConfiguration") != configuration) ||
                !before.SetEquals(Directory.EnumerateDirectories(fixture.Store)))
            {
                throw new InvalidDataException($"Expected blocked inspection: {reason} {configuration}.");
            }
        }
    }

}
