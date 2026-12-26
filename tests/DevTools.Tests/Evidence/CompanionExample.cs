using System.Text;
using System.Text.Json.Nodes;
using DevTools.Core.Catalog;
using DevTools.Core.Evidence;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Evidence;
using DevTools.Execution.Membership;
using DevTools.Tests.Catalog;

namespace DevTools.Tests.Evidence;

internal sealed class CompanionExample
{
    private static readonly TraitMapping _mapping = new() { Claim = "claim", Scenario = "scenario", Occurrence = "example" };
    private readonly HashSet<Guid> _seen = [];
    private readonly DiscoveredOccurrence[] _selected;

    internal CompanionExample()
    {
        ConfiguredModule owner = new CatalogExample().Rows.First(row => row.Key.Value == "alpha-unit").Obligations[0].Module;
        _selected = [Case("u1", "Allow", "alpha.accept", "allow"), Case("u2", "Deny", "alpha.deny", "deny")];
        Report = JsonNode.Parse("""
            {"schemaVersion":1,"assemblyName":"Synthetic","tunitVersion":"1.95.8.0","runtimeVersion":".NET 11.0.1",
            "publicationGeneration":"1234567890abcdef1234567890abcdef","timestamp":"22 Dec 2026, 12:00:00 UTC",
            "machineName":"local","operatingSystem":"Linux","totalDurationMs":12,
            "summary":{"total":2,"passed":2,"failed":0,"skipped":0,"cancelled":0,"timedOut":0,"flaky":0},
            "groups":[{"namespace":"Example","className":"Access",
              "summary":{"total":2,"passed":2,"failed":0,"skipped":0,"cancelled":0,"timedOut":0,"flaky":0},
              "tests":[]}],
            "spans":[{"traceId":"eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee","spanId":"eeeeeeeeeeeeeeee","spanType":"test session",
              "name":"session","kind":"Internal","source":"TUnit","status":"Unset","startTimeMs":1,"durationMs":10,
              "tags":[{"key":"tunit.session.id","value":"12345678-1234-1234-1234-123456789abc"},
              {"key":"tunit.filter","value":"u1,u2"},{"key":"tunit.test.count","value":"2"}]}]}
            """)!.AsObject();
        Append("u1", "Allow", "alpha.accept", "allow", new string('a', 32));
        Append("u2", "Deny", "alpha.deny", "deny", new string('b', 32));

        DiscoveredOccurrence Case(string id, string method, string scenario, string occurrence) =>
            new(Uid: id, Display: "same", Binding: NativeBinding.Bind(module: owner,
                method: new MethodIdentity("Example", "Access", method), mapping: _mapping,
                traits: [new("claim", "alpha.login"), new("scenario", scenario), new("example", occurrence)]));
    }

    internal JsonObject Report { get; }
    internal JsonArray Rows => Report["groups"]![0]!["tests"]!.AsArray();
    internal JsonArray Spans => Report["spans"]!.AsArray();

    internal EvidenceDecision Decide(int exit = 0) => CompanionReader.Read(
        bytes: Encoding.UTF8.GetBytes(Report.ToJsonString()), expected: _selected, mapping: _mapping, assembly: "Synthetic",
        started: new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero),
        finished: new DateTimeOffset(2026, 12, 22, 12, 0, 30, TimeSpan.Zero), exitCode: exit,
        publications: _seen, publication: out _);

    private void Append(string id, string method, string scenario, string occurrence, string trace)
    {
        Rows.Add(JsonNode.Parse($$"""
            {"id":"{{id}}","displayName":"same","className":"Access","methodName":"{{method}}","status":"passed",
            "customProperties":[{"key":"scenario","value":"{{scenario}}"},{"key":"example","value":"{{occurrence}}"},{"key":"claim","value":"alpha.login"}],
            "durationMs":2,"startTime":"2026-12-22T12:00:01Z","endTime":"2026-12-22T12:00:02Z",
            "traceId":"{{trace}}","spanId":"1234123412341234"}
            """));
        Spans.Add(JsonNode.Parse($$"""
            {"traceId":"{{trace}}","spanId":"1234123412341234","spanType":"test case","name":"{{method}}","kind":"Internal",
            "source":"TUnit","status":"Unset","startTimeMs":2,"durationMs":2,"tags":[
            {"key":"tunit.test.node_uid","value":"{{id}}"},{"key":"tunit.test.method","value":"{{method}}"},
            {"key":"tunit.assembly.name","value":"Synthetic"},{"key":"tunit.session.id","value":"12345678-1234-1234-1234-123456789abc"},
            {"key":"test.case.result.status","value":"pass"}]}
            """));
        Spans.Add(JsonNode.Parse($$"""
            {"traceId":"{{trace}}","spanId":"5678567856785678","parentSpanId":"1234123412341234","spanType":"test body",
            "name":"body","kind":"Internal","source":"TUnit","status":"Unset","startTimeMs":3,"durationMs":1}
            """));
    }
}
