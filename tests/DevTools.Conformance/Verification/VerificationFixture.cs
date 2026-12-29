using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Builds;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;
using DevTools.Conformance.Suites;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal static class VerificationFixture
{
    internal static System.Diagnostics.ProcessStartInfo Start(ComparisonFixture fixture, string entry, string aggregate, string format)
    {
        var start = SdkProbe.IsolatedHost(fixture.Checkout);
        start.Environment["HOME"] = fixture.Home;
        start.Environment["DOTNET_CLI_HOME"] = fixture.Home;
        foreach (string token in new[] { entry, "verify", aggregate, "--format", format })
        {
            start.ArgumentList.Add(token);
        }
        return start;
    }

    internal static async Task RequireEffectBoundaryAsync(ComparisonFixture fixture, string entry)
    {
        Configure(fixture);
        const string Key = "both";
        const string Claim = "shared.access";
        fixture.Repository["configurations"]!.AsArray().Single(row => row!["id"]!.ToString() == Key)!["effects"]!.AsArray().Add("audit");
        fixture.Host["permissions"]!.AsArray().Single(row => row!["configuration"]!.ToString() == Key)!["effects"]!.AsArray().Add("audit");
        await fixture.BindAsync();
        await new VerificationTrial(fixture, entry).ProvisionAsync();
        var direct = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", Claim);
        await new VerificationAdmission(fixture, entry, Claim).RequireDiagnosisAsync("effect-denied", Key);
        if (direct.Launches.Length != 0 || direct.Answer.Text("authority") != "none" ||
            direct.Answer.Text("blockedConfiguration") != Key || direct.Answer.GetProperty("reasons")[0].GetString() != "effect-denied")
        {
            throw new InvalidDataException("A host permission cannot extend verification effects.");
        }
    }

    internal static void ChangeRuntime(string[] runs)
    {
        string build = runs.Single(run => File.Exists(Path.Combine(run, "scratch", "evaluation.json")) &&
            ComparisonFixture.Read(Path.Combine(run, "intent.json"))["build"]!["module"]!.ToString() == "beta");
        string scratch = Path.Combine(build, "scratch");
        using var evaluation = NativeJson.Read(new FileInfo(Path.Combine(scratch, "evaluation.json")));
        string target = evaluation.RootElement.GetProperty("Properties").Text("TargetPath");
        DirectoryInfo directory = NativeTrial.RuntimeDirectory(scratch: scratch, target: target);
        string original = new RuntimeDigest(directory).Hex;
        if (ComparisonFixture.Read(Path.Combine(build, "receipt.json"))["outputBinding"]!.ToString() != original)
        {
            throw new InvalidDataException("Unexpected pre-existing Beta drift.");
        }
        using (var added = File.Open(Path.Combine(directory.FullName, "changed.txt"), FileMode.CreateNew, FileAccess.Write))
        {
            added.Write("changed"u8);
        }
        if (new RuntimeDigest(directory).Hex == original)
        {
            throw new InvalidDataException("Beta's runtime did not change.");
        }
    }

    internal static void Configure(ComparisonFixture fixture)
    {
        JsonArray claims = fixture.Requirements["claims"]!.AsArray();
        JsonArray scenarios = fixture.Requirements["scenarios"]!.AsArray();
        scenarios[1]!["outcome"] = "denial";
        scenarios.Add(JsonNode.Parse("""
            {"id":"alpha.deny","display":"Deny","description":"Deny","owner":"team","outcome":"denial"}
            """));
        scenarios.Add(JsonNode.Parse("""
            {"id":"alpha.shared","display":"Shared","description":"Shared","owner":"team","outcome":"positive"}
            """));
        scenarios.Add(JsonNode.Parse("""
            {"id":"alpha.exclude","display":"Excluded","description":"Excluded","owner":"team","outcome":"positive"}
            """));
        claims[0]!["alternatives"]![0]!["obligations"]!.AsArray().Add(JsonNode.Parse("""
            {"scenario":"alpha.deny","module":"alpha","occurrence":"denied"}
            """));
        claims[1]!["alternatives"]![0]!["obligations"]!.AsArray().Add(JsonNode.Parse("""
            {"scenario":"alpha.shared","module":"alpha","occurrence":"valid"}
            """));
        Add("both", """{"id":"both","operation":"verify","profile":"unit","effects":["build","discover","assert"]}""",
            """
            {"kind":"capability","id":"shared.access","display":"Combined","description":"Both","owner":"team","omissions":[],
             "alternatives":[{"configuration":"both","members":["alpha-verify","beta-verify"],"prerequisites":[],"obligations":[]}]}
            """);
        Add("excluded", """
            {"id":"excluded","operation":"test","project":"alpha","profile":"unit","framework":"net11.0","effects":["build","discover","assert"]}
            """, """
            {"kind":"suite","id":"separate.check","display":"Other","description":"Other","owner":"team","omissions":[],
             "alternatives":[{"configuration":"excluded","members":[],"prerequisites":[],
             "obligations":[{"scenario":"alpha.exclude","module":"alpha","occurrence":"excluded"}]}]}
            """);
        SetAlpha(fixture);
        SuiteFixture.SetBeta(fixture, method: "Denied", retry: false);

        void Add(string id, string configuration, string claim)
        {
            fixture.Repository["configurations"]!.AsArray().Add(JsonNode.Parse(configuration));
            fixture.Host["permissions"]!.AsArray().Add(new JsonObject
            {
                ["configuration"] = id, ["effects"] = new JsonArray("build", "discover", "assert"),
            });
            fixture.Approval["configurations"]!.AsArray().Add(id);
            claims.Add(JsonNode.Parse(claim));
        }
    }

    internal static async Task RequireUnsealedAsync(ComparisonFixture fixture, string entry, string aggregate)
    {
        SetAlpha(fixture, malformed: true);
        fixture.Provision();
        var observed = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 5, "verify", aggregate);
        string run = observed.Runs.Single(path => File.Exists(Path.Combine(path, "scratch", "body")));
        string report = Path.Combine(run, "scratch", "results", "alpha-linux-net11.0.tunit-report.json");
        bool sealedRun = File.Exists(Path.Combine(run, "seal.json"));
        Console.WriteLine($"Malformed publication: settlement {observed.Answer.Text("settlement")}, sealed {sealedRun}.");
        if (File.ReadAllText(report) != "{}" || observed.Launches.Length != 5 || sealedRun ||
            observed.Answer.Text("settlement") != "unknown" || observed.Answer.Text("authority") != "none" ||
            observed.Answer.GetProperty("assertionBatches").GetInt32() != 1 || observed.Answer.GetProperty("complete").GetBoolean())
        {
            throw new InvalidDataException("Malformed publication must not settle or release a successor.");
        }
        var blocked = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 0, "compare", "membership");
        if (blocked.Launches.Length != 0 || blocked.Answer.GetProperty("reasons")[0].GetString() != "unresolved")
        {
            throw new InvalidDataException("Malformed original did not block later admission.");
        }
    }

    internal static void SetAlpha(ComparisonFixture fixture, bool wait = false, bool fail = false, bool malformed = false,
        bool holdExit = false)
    {
        const string Hold = """
            AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            {
                File.AppendAllText("/tmp/body", "published\n");
                Thread.Sleep(TimeSpan.FromSeconds(12));
            };
            """;
        const string Damaged = """
            Directory.CreateDirectory("/tmp/results");
            File.WriteAllText("/tmp/results/alpha-linux-net11.0.tunit-report.json", "{}");
            Environment.Exit(0);
            """;
        string source = $$"""
            using TUnit.Core;
            using TUnit.Assertions;
            using TUnit.Assertions.Extensions;
            namespace Synthetic;
            public sealed partial class Access
            {
                [Test, Property("case.claim", "alpha.login"), Property("case.scenario", "alpha.accept"),
                 Property("case.secondary", "alpha.shared"), Property("case.occurrence", "valid")]
                public async Task Allowed()
                {
                    File.AppendAllText("/tmp/body", "shared\n");
                    {{(holdExit ? Hold : "")}}
                    {{(malformed ? Damaged : "")}}
                    {{(wait ? """if (!SpinWait.SpinUntil(() => File.Exists("/tmp/release"), TimeSpan.FromSeconds(32))) throw new TimeoutException();""" : "")}}
                    await Assert.That(File.Exists("/tmp/body")).{{(fail ? "IsFalse" : "IsTrue")}}();
                }

                [Test, Property("case.claim", "alpha.login"), Property("case.scenario", "alpha.deny"), Property("case.occurrence", "denied")]
                public void Denied() => File.AppendAllText("/tmp/body", "alpha-denial\n");

                [Test, Property("case.claim", "separate.check"), Property("case.scenario", "alpha.exclude"), Property("case.occurrence", "excluded")]
                public void Sentinel() => File.AppendAllText("/tmp/body", "sentinel\n");
            }
            """;
        SuiteFixture.SetSource(fixture, "alpha", source);
    }

    internal static void AddHook(ComparisonFixture fixture, string owner, string hook)
    {
        string source = File.ReadAllText(Path.Combine(fixture.Checkout, "modules", owner, "Access.cs"));
        SuiteFixture.SetSource(fixture, owner, source + "\npublic sealed partial class Access\n{\n" + hook + "\n}\n");
    }
}
