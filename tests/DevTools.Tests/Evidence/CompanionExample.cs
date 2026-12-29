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
    internal JsonNode Allow => Rows[0]!;
    internal JsonNode Denial => Rows[1]!;
    internal JsonNode Session => Spans[0]!;
    internal JsonNode AllowCase => Spans[1]!;
    internal JsonNode AllowBody => Spans[2]!;
    internal JsonNode DenialCase => Spans[3]!;
    internal JsonNode DenialBody => Spans[4]!;
    internal JsonNode FirstCase => Spans[5]!;
    internal JsonNode FirstAttempt => Denial["attempts"]![0]!;
    internal JsonNode LastAttempt => Denial["attempts"]![1]!;

    internal static JsonNode Tag(JsonNode span, string key) =>
        span["tags"]!.AsArray().Single(tag => tag!["key"]!.ToString() == key)!;

    internal static JsonObject AfterHook(JsonNode parent)
    {
        var hook = parent.DeepClone().AsObject();
        hook.Remove("tags");
        hook["name"] = "after";
        hook["spanType"] = "hook";
        hook["parentSpanId"] = parent["spanId"]!.DeepClone();
        hook["spanId"] = "abc1234567890123";
        return hook;
    }

    internal CompanionInspection? Inspection { get; private set; }
    internal Guid Publication => Inspection?.Publication ?? Guid.Empty;
    internal bool RowsBound => Inspection?.Bound == true;

    internal static CompanionExample OverriddenPass()
    {
        var report = new CompanionExample();
        report.SetBodyException();
        return report;
    }

    private void SetBodyException()
    {
        DenialBody["status"] = "Error";
        DenialBody["events"] = JsonNode.Parse("""[{"name":"exception","timestampMs":3}]""");
    }

    internal static CompanionExample SingleError(string exceptionType)
    {
        var report = new CompanionExample();
        report.SetDenialError(exceptionType);
        return report;
    }

    private void SetDenialError(string exceptionType)
    {
        Denial["status"] = "error";
        Denial["exception"] = new JsonObject { ["type"] = exceptionType };
        DenialCase["status"] = "Error";
        Tag(DenialCase, "test.case.result.status")["value"] = "fail";
        SetBodyException();
        foreach (var owner in new[] { Report, Report["groups"]![0]! })
        {
            owner["summary"]!["passed"] = 1;
            owner["summary"]!["failed"] = 1;
            owner["summary"]!["flaky"] = 0;
        }
    }

    internal void UseFirstAttemptAsPrimary()
    {
        Denial["additionalTraceIds"] = new JsonArray(Denial["traceId"]!.DeepClone());
        Denial["traceId"] = FirstCase["traceId"]!.DeepClone();
        Denial["spanId"] = FirstCase["spanId"]!.DeepClone();
    }

    internal static CompanionExample RetryEndingInError(string? terminal, string? indexed, bool firstPrimary)
    {
        var report = FailedRetry();
        report.SetDenialError(terminal ?? "TUnit.Assertions.Exceptions.AssertionException");
        if (terminal is null)
        {
            report.Denial.AsObject().Remove("exception");
        }
        report.LastAttempt["status"] = "error";
        if (indexed is not null)
        {
            report.LastAttempt["exceptionType"] = indexed;
        }
        if (firstPrimary)
        {
            report.UseFirstAttemptAsPrimary();
        }
        return report;
    }

    internal static CompanionExample OverriddenRetry(string terminal, bool firstPrimary)
    {
        var report = FailedRetry();
        report.SetBodyException();
        report.Denial["exception"] = new JsonObject { ["type"] = terminal };
        if (firstPrimary)
        {
            report.UseFirstAttemptAsPrimary();
        }
        return report;
    }

    internal void SetFirstError(string type)
    {
        FirstAttempt["status"] = "error";
        FirstAttempt["exceptionType"] = type;
    }

    internal static CompanionExample FailedRetry()
    {
        var example = new CompanionExample();
        var row = example.Denial;
        row["retryAttempt"] = 1;
        row["attempts"] = JsonNode.Parse("""[{"status":"failed","durationMs":2},{"status":"passed","durationMs":1}]""");
        example.Report["summary"]!["flaky"] = 1;
        example.Report["groups"]![0]!["summary"]!["flaky"] = 1;
        // This layout names the last attempt as primary. The producer also emits the opposite layout.
        string first = new('c', 32);
        row["additionalTraceIds"] = new JsonArray(first);
        var test = example.DenialCase.DeepClone();
        var body = example.DenialBody.DeepClone();
        test["traceId"] = first;
        test["spanId"] = "cc34123412341234";
        body["traceId"] = first;
        body["parentSpanId"] = test["spanId"]!.DeepClone();
        test["status"] = "Error";
        body["status"] = "Error";
        body["events"] = JsonNode.Parse("""[{"name":"exception","timestampMs":3}]""");
        Tag(test, "test.case.result.status")["value"] = "fail";
        test["tags"]!.AsArray().Add(new JsonObject { ["key"] = "tunit.test.retry_attempt", ["value"] = "0" });
        example.DenialCase["tags"]!.AsArray().Add(new JsonObject { ["key"] = "tunit.test.retry_attempt", ["value"] = "1" });
        example.Spans.Add(test);
        example.Spans.Add(body);
        return example;
    }

    internal EvidenceDecision Decide(int exit = 0)
    {
        Inspection = CompanionReader.Read(
            bytes: Encoding.UTF8.GetBytes(Report.ToJsonString()), expected: _selected, mapping: _mapping, assembly: "Synthetic",
            started: new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero),
            finished: new DateTimeOffset(2026, 12, 22, 12, 0, 30, TimeSpan.Zero), exitCode: exit,
            publications: _seen);
        return Inspection.Decision;
    }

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
