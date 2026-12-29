using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;

namespace DevTools.Conformance.Suites;

[SupportedOSPlatform("linux")]
internal static class SuiteFixture
{
    internal static void SetAlpha(ComparisonFixture fixture, bool replaceFailure)
    {
        string body = replaceFailure
            ? """throw new InvalidOperationException("Synthetic original error");"""
            : "";
        string hook = replaceFailure
            ? """
              [After(Test)]
              public void ReplaceFailure(TestContext context) =>
                  context.Execution.OverrideResult(state: TestState.Passed, reason: "Synthetic override.");
              """
            : "";
        string source = $$"""
        using TUnit.Core;
        namespace Synthetic;
        public sealed class Access
        {
            [Test, Property("case.claim", "alpha.login"), Property("case.scenario", "alpha.accept"),
             Property("case.occurrence", "valid"), Property("case.secondary", "alpha.shared")]
            public void Allowed()
            {
                File.AppendAllText("/tmp/body", "shared\n");
                {{body}}
            }

            [Test, Property("case.claim", "alpha.login"), Property("case.scenario", "alpha.exclude"),
             Property("case.occurrence", "excluded")]
            public void Sentinel() => File.AppendAllText("/tmp/body", "sentinel\n");

            {{hook}}
        }
        """;
        SetSource(fixture, "alpha", source);
    }

    internal static void Configure(ComparisonFixture fixture)
    {
        fixture.Repository["configurations"]!.AsArray().Add(JsonNode.Parse("""
            {"id":"both","operation":"test","profile":"unit","project":"alpha","framework":"net11.0",
             "effects":["build","discover","assert"]}
            """));
        fixture.Host["permissions"]!.AsArray().Add(JsonNode.Parse("""
            {"configuration":"both","effects":["build","discover","assert"]}
            """));
        fixture.Approval["configurations"]!.AsArray().Add("both");
        JsonArray scenarios = fixture.Requirements["scenarios"]!.AsArray();
        scenarios.Add(JsonNode.Parse("""
            {"id":"alpha.shared","display":"Related","description":"Shared","owner":"team","outcome":"positive"}
            """));
        scenarios.Add(JsonNode.Parse("""
            {"id":"alpha.exclude","display":"Excluded","description":"Sentinel","owner":"team","outcome":"positive"}
            """));
        JsonArray claims = fixture.Requirements["claims"]!.AsArray();
        claims[0]!["alternatives"]![0]!["obligations"]!.AsArray().Add(JsonNode.Parse("""
            {"scenario":"alpha.exclude","module":"alpha","occurrence":"excluded"}
            """));
        claims.Add(JsonNode.Parse("""
            {"kind":"suite","id":"checks.access","display":"Access","description":"Focused suite","owner":"team","omissions":[],
             "alternatives":[{"configuration":"both","prerequisites":[],"members":[],"obligations":[
             {"scenario":"alpha.accept","module":"alpha","occurrence":"valid"},
             {"scenario":"alpha.shared","module":"alpha","occurrence":"valid"},
             {"scenario":"beta.accept","module":"beta","occurrence":"valid"}]}]}
            """));
        SetAlpha(fixture, replaceFailure: false);
        SetBeta(fixture, method: "Denied", retry: false);
    }

    internal static void SetBeta(ComparisonFixture fixture, string method, bool retry, bool wait = false)
    {
        string source = $$"""
            using TUnit.Core;
            using TUnit.Assertions;
            using TUnit.Assertions.Extensions;
            namespace Synthetic;
            public sealed partial class Access
            {
                [Test, {{(retry ? "Retry(1), " : "")}}Property("case.claim", "beta.login"), Property("case.scenario", "beta.accept"),
                 Property("case.occurrence", "valid")]
                public async Task {{method}}()
                {
                    File.AppendAllText("/tmp/body", "denial\n");
                    {{(wait ? """if (!SpinWait.SpinUntil(() => File.Exists("/tmp/release"), TimeSpan.FromSeconds(32))) throw new TimeoutException();""" : "")}}
                    await Assert.That(TestContext.Current!.Execution.CurrentRetryAttempt).IsEqualTo({{(retry ? 1 : 0)}});
                }
            }
            """;
        SetSource(fixture, "beta", source);
    }

    internal static void SetSource(ComparisonFixture fixture, string owner, string content)
    {
        string path = $"modules/{owner}/Access.cs";
        fixture.Write(path, content);
        JsonNode build = fixture.Host["executionHost"]!["builds"]!.AsArray()
            .Single(item => item!["configuration"]!.ToString() == owner + "-build")!;
        build["inputs"]![path] = ComparisonFixture.Digest(Path.Combine(fixture.Checkout, path));
    }
}
