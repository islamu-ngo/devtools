using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Core.Evidence;
using DevTools.Execution.Evidence;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace DevTools.Tests.Evidence;

internal static class CompanionIsolation
{
    internal static async Task RequireSiblingsAsync()
    {
        Action<CompanionExample>[] damage =
        [
            report => report.Allow["endTime"] = "2026-12-22T12:00:31Z",
            report => report.Allow["customProperties"]!.AsArray().RemoveAt(2),
            report => report.Allow["status"] = "unknown",
            report => report.Allow["traceId"] = report.Denial["traceId"]!.DeepClone(),
            report => report.Allow.AsObject().Remove("id"),
            report => report.Allow.AsObject().Remove("methodName"),
            report => report.Rows[0] = null,
            report => report.AllowBody.AsObject().Remove("spanId"),
            report => report.Spans.Add(report.AllowBody.DeepClone()),
            report =>
            {
                var copy = report.AllowBody.DeepClone();
                copy["spanId"] = "abc1234567890123";
                report.Spans.Add(copy);
            },
        ];
        foreach (var mutate in damage)
        foreach (bool first in new[] { true, false })
        {
            var report = CompanionExample.OverriddenPass();
            mutate(report);
            if (!first)
            {
                var bad = report.Rows[0];
                report.Rows.RemoveAt(0);
                report.Rows.Add(bad);
            }
            await RequireUnsettledFailureAsync(report);
        }

        foreach (string field in new[] { "traceId", "spanId", "borrowed" })
        foreach (bool duplicate in new[] { false, true })
        foreach (bool first in new[] { false, true })
        {
            var report = CompanionExample.OverriddenPass();
            var bad = report.Rows[duplicate ? 1 : 0]!.DeepClone().AsObject();
            if (field == "borrowed")
            {
                bad["traceId"] = report.Rows[duplicate ? 0 : 1]!["traceId"]!.DeepClone();
            }
            else
            {
                bad.Remove(field);
            }
            if (!duplicate)
            {
                report.Rows.RemoveAt(0);
            }
            report.Rows.Insert(first ? 0 : report.Rows.Count, bad);
            await RequireUnsettledFailureAsync(report);
        }
    }

    internal static async Task RequireTraceLinksAsync()
    {
        List<string> lost = [];
        foreach (string field in new[] { "durationMs", "startTimeMs", "statusMessage", "timestampMs" })
        {
            var report = CompanionExample.OverriddenPass();
            if (field == "timestampMs")
            {
                report.DenialBody["events"]![0]![field] = null;
            }
            else
            {
                report.DenialBody[field] = null;
            }
            CheckFailure(report, "body diagnostic " + field);
        }
        var noException = CompanionExample.OverriddenPass();
        noException.DenialBody.AsObject().Remove("events");
        await Assert.That(noException.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        foreach (string history in new[] { "null", "[]", "false", "[null]", "[null,null]",
            """[{},false,{"status":"unknown"}]""", """[null,{"status":"passed","durationMs":1}]""" })
        {
            var report = CompanionExample.OverriddenPass();
            report.Denial["attempts"] = JsonNode.Parse(history);
            CheckFailure(report, $"overridden pass with attempts={history}");
            var clean = new CompanionExample();
            clean.Denial["attempts"] = JsonNode.Parse(history);
            CheckIncomplete(clean, $"clean body with attempts={history}");
        }
        foreach (bool first in new[] { false, true })
        foreach (string address in new[] { "hook", "case", "body" })
        {
            var report = CompanionExample.OverriddenPass();
            var hook = CompanionExample.AfterHook(report.DenialCase);
            if (address != "hook")
            {
                var target = address == "case" ? report.DenialCase : report.DenialBody;
                hook["spanId"] = target["spanId"]!.DeepClone();
            }
            report.Spans.Insert(first ? 0 : report.Spans.Count, hook);
            if (address == "hook")
            {
                report.Spans.Add(hook.DeepClone());
                CheckFailure(report, $"duplicate unrelated hooks, first={first}");
            }
            else
            {
                CheckIncomplete(report, $"hook collides with {address}, first={first}");
            }
        }
        foreach (bool inSession in new[] { true, false })
        {
            var report = inSession ? CompanionExample.FailedRetry() : CompanionExample.OverriddenPass();
            var hook = CompanionExample.AfterHook(inSession ? report.Session : report.DenialCase);
            hook["spanId"] = "malformed";
            report.Spans.Insert(0, hook);
            CheckFailure(report, inSession ? "session hook beside failed retry" : "case hook beside override");
        }
        foreach (bool repeat in new[] { false, true })
        {
            var report = CompanionExample.OverriddenPass();
            report.Denial["spanId"] = "9999999999999999";
            if (repeat)
            {
                report.Denial["additionalTraceIds"] = new JsonArray(report.Denial["traceId"]!.DeepClone());
            }
            CheckIncomplete(report, $"wrong primary span, repeated trace={repeat}");
        }
        var cycle = new CompanionExample();
        cycle.DenialCase["parentSpanId"] = cycle.DenialBody["spanId"]!.DeepClone();
        CheckIncomplete(cycle, "case/body cycle");
        var self = new CompanionExample();
        self.Session["parentSpanId"] = self.Session["spanId"]!.DeepClone();
        CheckIncomplete(self, "session self-parent");
        foreach (bool disconnected in new[] { false, true })
        {
            var report = new CompanionExample();
            var hook = report.DenialBody.DeepClone();
            hook["spanType"] = "hook";
            hook["spanId"] = "abc1234567890123";
            hook["parentSpanId"] = disconnected ? hook["spanId"]!.DeepClone() : report.Session["spanId"]!.DeepClone();
            report.Spans.Add(hook);
            CheckIncomplete(report, disconnected ? "disconnected cycle" : "parent in another trace");
        }
        var sibling = CompanionExample.OverriddenPass();
        sibling.AllowCase["parentSpanId"] = sibling.AllowBody["spanId"]!.DeepClone();
        CheckFailure(sibling, "unrelated cycle");
        var overridden = CompanionExample.OverriddenPass();
        var tags = overridden.DenialCase["tags"]!.AsArray();
        var retry = new JsonObject { ["key"] = "tunit.test.retry_attempt", ["value"] = "0" };
        tags.Add(retry);
        tags.Add(retry.DeepClone());
        overridden.Denial["additionalTraceIds"] = JsonNode.Parse("[null]");
        CheckFailure(overridden, "malformed sibling of a primary override");
        foreach (bool publication in new[] { false, true })
        {
            var report = CompanionExample.FailedRetry();
            var parent = publication ? report.Report : report.Report["groups"]![0]!;
            parent["summary"]!["passed"] = null;
            CheckFailure(report, publication ? "publication counters" : "group counters");
        }
        var damagedAttempt = CompanionExample.FailedRetry();
        damagedAttempt.FirstAttempt["durationMs"] = null;
        CheckFailure(damagedAttempt, "first attempt duration");
        var damagedDuration = CompanionExample.FailedRetry();
        damagedDuration.Report["totalDurationMs"] = null;
        CheckFailure(damagedDuration, "publication duration");
        foreach (string field in new[] { "status", "durationMs", "retryAttempt" })
        {
            CheckMetadata(field, row => row.Remove(field));
            CheckMetadata(field, row => row[field] = null);
            CheckMetadata(field, row => row[field] = true);
        }
        Action<JsonObject>[] damage =
        [
            row => row.Remove("spanId"),
            row => { row.Remove("spanId"); row.Remove("traceId"); },
            row => row["spanId"] = null,
            row => row["traceId"] = null,
            row => row["spanId"] = 1,
            row => row["traceId"] = 1,
            row => row["additionalTraceIds"]!.AsArray().Add((JsonNode?)null),
            row => row["additionalTraceIds"]!.AsArray().Insert(0, 1),
            row => row["traceId"] = row["additionalTraceIds"]![0]!.DeepClone(),
        ];
        foreach (var mutate in damage)
        {
            // A plain failed status would mask loss of the independently linked body.
            var report = CompanionExample.FailedRetry();
            var row = report.Denial.AsObject();
            var attempt = row["attempts"]![0]!;
            attempt["status"] = "error";
            attempt["exceptionType"] = "TUnit.Assertions.Exceptions.AssertionException";
            mutate(row);
            CheckFailure(report, "independent trace");
        }
        foreach (string field in new[] { "spanId", "traceId", "additionalTraceIds" })
        {
            var clean = new CompanionExample();
            clean.Denial[field] = null;
            await HistoryTests.RequireDefectAsync(clean, CompanionDefect.Record);
        }
        await Assert.That(lost).IsEmpty();

        void CheckIncomplete(CompanionExample report, string field)
        {
            var decision = report.Decide();
            if (decision != EvidenceDecision.Incomplete || report.RowsBound)
            {
                lost.Add($"{field}: expected incomplete, observed {decision}, bound={report.RowsBound}");
            }
        }

        void CheckMetadata(string field, Action<JsonObject> mutate)
        {
            var report = CompanionExample.FailedRetry();
            mutate(report.Denial.AsObject());
            CheckFailure(report, field);
        }

        void CheckFailure(CompanionExample report, string field)
        {
            try
            {
                if (report.Decide() != EvidenceDecision.OriginalFailure || report.RowsBound ||
                    report.Publication.ToString("N") != report.Report["publicationGeneration"]!.ToString())
                {
                    lost.Add($"{field}: expected a bound publication and an unsettled failure");
                }
            }
            catch (Exception error) when (error is JsonException or InvalidDataException)
            {
                lost.Add($"{field}: dropped the row ({error.GetType().Name})");
            }
        }
    }

    private static async Task RequireUnsettledFailureAsync(CompanionExample report)
    {
        await Assert.That(report.Decide()).IsEqualTo(EvidenceDecision.OriginalFailure);
        await Assert.That(report.Publication.ToString("N")).IsEqualTo(report.Report["publicationGeneration"]!.ToString());
        await Assert.That(report.RowsBound).IsFalse();
    }
}
