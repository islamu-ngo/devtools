using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Suites;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal sealed class DamagedPublication(ComparisonFixture fixture, string entry)
{
    internal Task OverrideAsync(bool collision)
    {
        VerificationFixture.SetAlpha(fixture, fail: true);
        return ChallengeAsync(retry: false, collision: collision);
    }

    internal Task RetryAsync()
    {
        SuiteFixture.SetBeta(fixture, method: "Denied", retry: true);
        return ChallengeAsync(retry: true, collision: false);
    }

    private async Task ChallengeAsync(bool retry, bool collision)
    {
        // The synthetic producer keeps the intact companion outside results and publishes one damaged copy.
        VerificationFixture.AddHook(fixture, retry ? "beta" : "alpha", $$"""
            private static int _registered;

            [After(Test)]
            public void Publish(TestContext context)
            {
                {{(retry ? "" : """context.Execution.OverrideResult(state: TestState.Passed, reason: "Synthetic override.");""")}}
                if (Interlocked.Exchange(ref _registered, 1) != 0) return;
                AppDomain.CurrentDomain.ProcessExit += (_, _) =>
                {
                    string path = Directory.GetFiles("/tmp/results", "*.tunit-report.json").Single();
                    File.Move(path, "/tmp/intact.json");
                    var report = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllBytes("/tmp/intact.json"))!;
                    var spans = report["spans"]!.AsArray();
                    var parent = spans.Single(span => {{(retry
                        ? """span!["spanType"]!.ToString() == "test session" """
                        : """span!["spanType"]!.ToString() == "test body" && span["status"]!.ToString() == "Error" """)}});
                    var hook = parent!.DeepClone().AsObject();
                    hook.Remove("tags");
                    hook.Remove("events");
                    hook.Remove("status");
                    hook["name"] = "after";
                    hook["spanType"] = "hook";
                    hook["parentSpanId"] = parent["parentSpanId"]?.DeepClone() ?? parent["spanId"]!.DeepClone();
                    {{(collision ? "" : """hook["spanId"] = "malformed";""")}}
                    spans.Add(hook);
                    File.WriteAllText(path, report.ToJsonString());
                };
            }
            """);
        fixture.Provision();
        int starts = retry ? 6 : 5;
        var observed = await ObservedInvocation.CaptureAsync(fixture, entry, collision ? 8 : 5, starts, "verify", "shared.access");
        VerificationEvidence.RequireBodies(observed, retry ? ["shared", "alpha-denial", "denial", "denial"] : ["shared", "alpha-denial"]);
        string run = observed.Runs.Single(path => File.Exists(Path.Combine(path, "scratch", "intact.json")));
        string original = Path.Combine(run, "scratch", "intact.json");
        string published = Path.Combine(run, "payload", "assertions.json");
        if (observed.Launches.Length != starts || observed.Answer.Text("run") != Path.GetFileName(run) ||
            observed.Answer.Text("outcome") != (collision ? "incomplete" : "failed") ||
            observed.Answer.Text("settlement") != "unknown" || observed.Answer.Text("authority") != "none" ||
            observed.Answer.GetProperty("assertionBatches").GetInt32() != (retry ? 2 : 1) ||
            File.Exists(Path.Combine(run, "seal.json")) || File.Exists(Path.Combine(run, "delivery-failed.json")) ||
            ComparisonFixture.Digest(published) != ComparisonFixture.Digest(
                Directory.GetFiles(Path.Combine(run, "scratch", "results"), "*.tunit-report.json").Single()))
        {
            throw new InvalidDataException("A damaged publication lost its original decision or settled.");
        }
        RequireOriginal(original, published, retry, collision);
        var blocked = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 0, "compare", "membership");
        if (blocked.Launches.Length != 0 || blocked.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
        {
            throw new InvalidDataException("Unsettled assertion permitted new work.");
        }
        Console.WriteLine($"Damaged hook: retry={retry}, collision={collision}, {observed.Answer.Text("outcome")}, no seal.");
    }

    private static void RequireOriginal(string original, string published, bool retry, bool collision)
    {
        var intact = ComparisonFixture.Read(original);
        var changed = ComparisonFixture.Read(published);
        var spans = changed["spans"]!.AsArray();
        var hook = spans.Last()!;
        spans.RemoveAt(spans.Count - 1);
        var body = spans.Single(span => span!["spanType"]!.ToString() == "test body" && span["status"]!.ToString() == "Error")!;
        var parent = retry ? spans.Single(span => span!["spanType"]!.ToString() == "test session")! : body;
        var row = intact["groups"]![0]!["tests"]!.AsArray()
            .Single(test => test!["methodName"]!.ToString() == (retry ? "Denied" : "Allowed"))!;
        if (!JsonNode.DeepEquals(changed, intact) || row["status"]!.ToString() != "passed" ||
            !body["events"]!.AsArray().Any(item => item!["name"]!.ToString() == "exception") ||
            hook["traceId"]!.ToString() != parent["traceId"]!.ToString() || hook["status"] is not null ||
            hook["spanId"]!.ToString() != (collision ? body["spanId"]!.ToString() : "malformed") ||
            (retry && (row["attempts"]![0]!["status"]!.ToString() != "failed" || row["attempts"]![1]!["status"]!.ToString() != "passed")))
        {
            throw new InvalidDataException("The synthetic publication did not isolate the damaged hook.");
        }
    }
}
