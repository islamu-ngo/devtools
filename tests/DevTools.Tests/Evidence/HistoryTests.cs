using System.Text.Json.Nodes;
using DevTools.Core.Evidence;
using DevTools.Core.Execution;
using DevTools.Execution.Evidence;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Evidence;

[NotInParallel]
public sealed class HistoryTests
{
    [Test, Property("Case", "history-first")]
    public async Task OriginalFailureSurvivesFinalPassAsync()
    {
        var example = new CompanionExample();
        JsonNode row = example.Denial;
        row["retryAttempt"] = 1;
        row["attempts"] = JsonNode.Parse("""[{"status":"failed","durationMs":2},{"status":"passed","durationMs":1}]""");
        example.Report["summary"]!["flaky"] = 1;
        example.Report["groups"]![0]!["summary"]!["flaky"] = 1;
        await Assert.That(example.Decide()).IsEqualTo(EvidenceDecision.OriginalFailure);
        var observed = new Settlement
        {
            ExitCode = 0, StandardOutputClosed = true, StandardErrorClosed = true, Contained = true,
            Assertions = EvidenceDecision.OriginalFailure, OutputBinding = Core.Identity.Sha256Digest.Compute("original"u8),
        };
        await Assert.That(observed.Decide(ExecutionCompletion.DeadlineExpired)).IsEqualTo(ExecutionOutcome.AssertionFailed);
        await Assert.That((observed with { Contained = false }).Decide(ExecutionCompletion.AssertionsInspected))
            .IsEqualTo(ExecutionOutcome.Unresolved);
        await AttemptScenarios.RequireIndependentFailuresAsync();
        await RequireSingleErrorsAsync();
    }

    [Test, Property("Case", "history-pairing")]
    public async Task SameIdentifiersWithSwappedObligationsCannotPassAsync()
    {
        var example = new CompanionExample();
        JsonNode first = example.Allow["customProperties"]!.DeepClone();
        example.Allow["customProperties"] = example.Denial["customProperties"]!.DeepClone();
        example.Denial["customProperties"] = first;
        await Assert.That(example.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        var reordered = new CompanionExample();
        JsonNode last = reordered.Denial;
        reordered.Rows.RemoveAt(1);
        reordered.Rows.Insert(0, last);
        await Assert.That(reordered.Decide()).IsEqualTo(EvidenceDecision.Clean);
        await Assert.That(reordered.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        await CompanionIsolation.RequireSiblingsAsync();
    }

    [Test, Property("Case", "history-override")]
    public async Task OriginalBodyExceptionOutranksOverriddenPassAsync()
    {
        var example = CompanionExample.OverriddenPass();
        await Assert.That(example.Decide()).IsEqualTo(EvidenceDecision.OriginalFailure);
        var missing = new CompanionExample();
        missing.Spans.RemoveAt(4);
        await Assert.That(missing.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        var duplicate = new CompanionExample();
        duplicate.Spans.Add(duplicate.DenialBody.DeepClone());
        await RequireDefectAsync(duplicate, CompanionDefect.AmbiguousTrace);
        await CompanionIsolation.RequireTraceLinksAsync();
        await AttemptScenarios.RequireMissingHistoryAsync();
        await RetryEvidence.RequireIndependentPositionsAsync();
        await RequireHookAddressesAsync();
        await RequireUniqueAttemptRolesAsync();
        await RequireUniqueCaseTagsAsync();
        await PublicationDiagnostics.RequireDiagnosticIsolationAsync();
    }

    private static async Task RequireUniqueCaseTagsAsync()
    {
        List<string> errors = [];
        foreach (string key in new[] { "tunit.test.node_uid", "tunit.test.method", "tunit.assembly.name",
            "tunit.session.id", "test.case.result.status", "diagnostic", "tunit.test.retry_attempt" })
        foreach (bool first in new[] { false, true })
        foreach (string damage in new[] { "missing", "null", "number", "unknown" })
        {
            var report = CompanionExample.OverriddenPass();
            var tags = report.DenialCase["tags"]!.AsArray();
            var extra = new JsonObject { ["key"] = key };
            switch (damage)
            {
                case "null": extra["value"] = null; break;
                case "number": extra["value"] = 1; break;
                case "unknown":
                    extra["value"] = "different";
                    extra["unexpected"] = true;
                    break;
            }
            tags.Insert(first ? 0 : tags.Count, extra);
            var expected = key is "diagnostic" or "tunit.test.retry_attempt"
                ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete;
            var decision = report.Decide();
            if (decision != expected || report.RowsBound || !report.Inspection!.Publication.HasValue)
            {
                errors.Add($"{key}, first={first}, {damage}: {decision}");
            }
        }
        await Assert.That(errors).IsEmpty();
    }

    private static async Task RequireUniqueAttemptRolesAsync()
    {
        List<string> errors = [];
        foreach (bool first in new[] { false, true })
        foreach (bool unrelated in new[] { false, true })
        foreach (bool body in new[] { true, false })
        foreach (string damage in new[] { "missing", "null", "number", "malformed" })
        {
            var report = new CompanionExample();
            var competing = (body ? report.DenialBody : report.DenialCase).DeepClone().AsObject();
            report.DenialBody["status"] = "Error";
            report.DenialBody["events"] = JsonNode.Parse("""[{"name":"exception","timestampMs":3}]""");
            if (unrelated)
            {
                competing["traceId"] = report.AllowCase["traceId"]!.DeepClone();
            }
            switch (damage)
            {
                case "missing": competing.Remove("spanId"); break;
                case "null": competing["spanId"] = null; break;
                case "number": competing["spanId"] = 1; break;
                default: competing["spanId"] = "bad"; break;
            }
            report.Spans.Insert(first ? 0 : report.Spans.Count, competing);
            var decision = report.Decide();
            if (decision != (unrelated ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete) ||
                report.RowsBound || !report.Inspection!.Publication.HasValue)
            {
                errors.Add($"body={body}, first={first}, unrelated={unrelated}, {damage}: {decision}");
            }
        }
        await Assert.That(errors).IsEmpty();
    }

    private static async Task RequireHookAddressesAsync()
    {
        List<string> errors = [];
        foreach (bool first in new[] { true, false })
        foreach (string target in new[] { "distinct", "case", "body", "session" })
        foreach (string damage in new[] { "status", "wrong type", "spanType", "unknown" })
        {
            var report = CompanionExample.OverriddenPass();
            var parent = target == "session" ? report.Session : report.DenialCase;
            var hook = CompanionExample.AfterHook(parent);
            if (target != "distinct")
            {
                var span = target == "body" ? report.DenialBody : parent;
                hook["spanId"] = span["spanId"]!.DeepClone();
            }
            switch (damage)
            {
                case "wrong type": hook["status"] = true; break;
                case "unknown": hook["unexpected"] = 1; break;
                default: hook.Remove(damage); break;
            }
            report.Spans.Insert(first ? 0 : report.Spans.Count, hook);
            var expected = target == "distinct" ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete;
            var decision = report.Decide();
            if (decision != expected || report.RowsBound || report.Inspection!.Publication.HasValue != (target != "session"))
            {
                errors.Add($"{target}, {damage}, first={first}: {decision}");
            }
        }
        await Assert.That(errors).IsEmpty();
    }

    [Test, Property("Case", "history-contract")]
    public async Task ZeroExitCannotReplaceFreshCompleteEvidenceAsync()
    {
        foreach (string key in new[] { "tunit.session.id", "tunit.filter" })
        {
            var invalid = CompanionExample.FailedRetry();
            var tag = invalid.Session["tags"]!.AsArray().Single(item => item!["key"]!.ToString() == key)!;
            tag["value"] = "wrong";
            await RequireDefectAsync(invalid, CompanionDefect.Session);
            await Assert.That(invalid.Inspection!.Publication.HasValue).IsFalse();
        }
        Action<CompanionExample>[] damage =
        [
            example => example.Report["schemaVersion"] = 2,
            example => example.Report["assemblyName"] = "Other",
            example => example.Report["publicationGeneration"] = "00000000000000000000000000000000",
            example => example.Rows.RemoveAt(0),
            example => example.Rows.Add(example.Allow.DeepClone()),
            example => example.Denial["startTime"] = "2026-12-20T12:00:00Z",
            example => example.Denial["status"] = "skipped",
            example => example.Denial["status"] = "cancelled",
            example => example.Denial["status"] = "error",
            example => example.Denial["retryAttempt"] = 1,
            example => example.Report["summary"]!["passed"] = 1,
            example => example.Report["groups"]![0]!["summary"]!["failed"] = 1,
            example => example.DenialCase["tags"]![0]!["value"] = "u1",
        ];
        foreach (Action<CompanionExample> corrupt in damage)
        {
            var example = new CompanionExample();
            corrupt(example);
            await Assert.That(example.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        }
        var malformed = new CompanionExample();
        malformed.Report["merged"] = true;
        await RequireDefectAsync(malformed, CompanionDefect.Envelope);
        var nullAttempt = new CompanionExample();
        nullAttempt.Allow["attempts"] = null;
        await RequireDefectAsync(nullAttempt, CompanionDefect.Attempt);
        await Assert.That(new CompanionExample().Decide(exit: 2)).IsEqualTo(EvidenceDecision.Incomplete);
        await PublicationDiagnostics.RequireUniqueKeysAsync();
    }

    private static async Task RequireSingleErrorsAsync()
    {
        List<string> errors = [];
        foreach (bool assertion in new[] { true, false })
        foreach (string change in new[] { "intact", "null count", "duplicate tag", "unreadable", "retry", "conflict", "foreign body" })
        {
            var report = CompanionExample.SingleError(assertion
                ? "TUnit.Assertions.Exceptions.AssertionException" : "System.OperationCanceledException");
            switch (change)
            {
                case "null count": report.Denial["retryAttempt"] = null; break;
                case "duplicate tag":
                    var tags = report.DenialCase["tags"]!.AsArray();
                    var index = new JsonObject { ["key"] = "tunit.test.retry_attempt", ["value"] = "0" };
                    tags.Add(index);
                    tags.Add(index.DeepClone());
                    break;
                case "unreadable": report.Denial["attempts"] = JsonNode.Parse("[null,null]"); break;
                case "retry": report.Denial["retryAttempt"] = 1; break;
                case "conflict":
                    report.Denial["attempts"] = JsonNode.Parse("""[{"status":"error","durationMs":1,"exceptionType":"System.OperationCanceledException"}]""");
                    break;
                case "foreign body": report.DenialBody["parentSpanId"] = "abcdef0123456789"; break;
            }
            var expected = assertion && change is ("intact" or "null count" or "duplicate tag" or "unreadable")
                ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete;
            var decision = report.Decide(exit: 2);
            if (decision != expected || report.RowsBound != (change == "intact") || report.Publication == Guid.Empty)
            {
                errors.Add($"{change}, assertion={assertion}: {decision}, bound={report.RowsBound}");
            }
        }
        await Assert.That(errors).IsEmpty();
    }

    internal static async Task RequireDefectAsync(CompanionExample report, CompanionDefect defect)
    {
        await Assert.That(report.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        await Assert.That(report.RowsBound).IsFalse();
        await Assert.That(report.Inspection!.Defects.HasFlag(defect)).IsTrue();
    }
}
