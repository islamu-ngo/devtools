using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Core.Evidence;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace DevTools.Tests.Evidence;

internal static class AttemptScenarios
{
    internal static async Task RequireMissingHistoryAsync()
    {
        List<string> errors = [];
        foreach (string? position in new string?[] { null, "0", "1" })
        {
            var report = CompanionExample.OverriddenPass();
            report.Denial["retryAttempt"] = 1;
            if (position is not null)
            {
                report.DenialCase["tags"]!.AsArray().Add(new JsonObject
                {
                    ["key"] = "tunit.test.retry_attempt", ["value"] = position,
                });
            }
            var decision = report.Decide();
            if (decision != EvidenceDecision.Incomplete || report.RowsBound || !report.Inspection!.Publication.HasValue)
            {
                errors.Add($"retry without history, case index={position ?? "absent"}: {decision}, bound={report.RowsBound}");
            }
        }
        var failed = new CompanionExample();
        failed.Denial["retryAttempt"] = 1;
        failed.Denial["status"] = "failed";
        if (failed.Decide() != EvidenceDecision.OriginalFailure || failed.RowsBound)
        {
            errors.Add("missing history erased a direct failure or permitted settlement");
        }
        await Assert.That(errors).IsEmpty();
    }

    internal static async Task RequireIndependentFailuresAsync()
    {
        List<string> errors = [];
        foreach (bool first in new[] { true, false })
        {
            var report = new CompanionExample();
            var groups = report.Report["groups"]!.AsArray();
            var damaged = groups[0]!.DeepClone().AsObject();
            damaged.Remove("className");
            damaged["tests"]!.AsArray().RemoveAt(1);
            report.Rows.RemoveAt(0);
            groups.Insert(first ? 0 : 1, damaged);
            foreach (var group in groups)
            {
                group!["summary"]!["passed"] = 1;
                group["summary"]!["total"] = 1;
            }
            report.DenialBody["status"] = "Error";
            report.DenialBody["events"] = JsonNode.Parse("""[{"name":"exception","timestampMs":3}]""");
            RequireFailure(report, $"malformed group first={first}");
        }
        var retry = new CompanionExample();
        retry.Denial["retryAttempt"] = 1;
        retry.Denial["attempts"] = JsonNode.Parse("""[{"status":"failed","durationMs":2},{"status":"unknown","durationMs":1}]""");
        RequireFailure(retry, "unknown later attempt");
        foreach (string tag in new[] { "tunit.test.method", "test.case.result.status", "tunit.test.retry_attempt" })
        {
            foreach (bool duplicate in new[] { false, true })
            {
                var damaged = CompanionExample.FailedRetry();
                var tags = damaged.DenialCase["tags"]!.AsArray();
                var item = CompanionExample.Tag(damaged.DenialCase, tag);
                if (duplicate)
                {
                    tags.Add(item.DeepClone());
                }
                else
                {
                    tags.Remove(item);
                }
                RequireFailure(damaged, $"later {tag}, duplicate={duplicate}");
            }
        }
        var partial = CompanionExample.FailedRetry();
        partial.LastAttempt.AsObject().Remove("status");
        RequireFailure(partial, "missing later attempt status");
        var reversed = CompanionExample.FailedRetry();
        SwapRetryIndices(reversed);
        RequireFailure(reversed, "swapped attempt indices");
        var crossed = CompanionExample.FailedRetry();
        crossed.FirstAttempt["status"] = "error";
        crossed.FirstAttempt["exceptionType"] = "System.OperationCanceledException";
        SwapRetryIndices(crossed);
        if (crossed.Decide() != EvidenceDecision.Incomplete || crossed.RowsBound)
        {
            errors.Add("swapped indices promoted a cancellation exception to assertion failure");
        }
        var unindexed = CompanionExample.FailedRetry();
        unindexed.FirstAttempt["status"] = "error";
        unindexed.FirstAttempt["exceptionType"] = "System.OperationCanceledException";
        unindexed.DenialBody["status"] = "Error";
        unindexed.DenialBody["events"] = JsonNode.Parse("""[{"name":"exception","timestampMs":3}]""");
        var primary = unindexed.DenialCase;
        primary["tags"]!.AsArray().Remove(CompanionExample.Tag(primary, "tunit.test.retry_attempt"));
        if (unindexed.Decide() != EvidenceDecision.Incomplete || unindexed.RowsBound)
        {
            errors.Add("terminal pass assigned an unindexed body to a retry");
        }
        var unknown = CompanionExample.FailedRetry();
        CompanionExample.Tag(unknown.DenialCase, "test.case.result.status")["value"] = "unknown";
        RequireFailure(unknown, "unsupported case result");
        var negative = new CompanionExample();
        negative.DenialBody["durationMs"] = -1;
        if (negative.Decide() != EvidenceDecision.Incomplete || negative.RowsBound)
        {
            errors.Add("negative body duration qualified");
        }
        var intact = CompanionExample.FailedRetry();
        if (intact.Decide() != EvidenceDecision.OriginalFailure || !intact.RowsBound)
        {
            errors.Add("intact retry failed to bind");
        }
        var firstPrimary = CompanionExample.FailedRetry();
        firstPrimary.UseFirstAttemptAsPrimary();
        if (firstPrimary.Decide() != EvidenceDecision.OriginalFailure || !firstPrimary.RowsBound)
        {
            errors.Add("intact retry with first attempt primary failed to bind");
        }
        foreach (bool assertion in new[] { false, true })
        {
            var error = CompanionExample.FailedRetry();
            var attempt = error.FirstAttempt;
            attempt["status"] = "error";
            attempt["exceptionType"] = assertion ? "TUnit.Assertions.Exceptions.AssertionException" : "System.OperationCanceledException";
            if (error.Decide() != (assertion ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete))
            {
                errors.Add($"earlier error classified by terminal pass, assertion={assertion}");
            }
        }
        var contradiction = new CompanionExample();
        contradiction.Denial["exception"] = JsonNode.Parse("""{"type":"System.OperationCanceledException"}""");
        contradiction.DenialCase["status"] = "Error";
        CompanionExample.Tag(contradiction.DenialCase, "test.case.result.status")["value"] = "fail";
        contradiction.DenialBody["status"] = "Error";
        contradiction.DenialBody["events"] = JsonNode.Parse("""[{"name":"exception","timestampMs":3}]""");
        if (contradiction.Decide() != EvidenceDecision.Incomplete || contradiction.RowsBound)
        {
            errors.Add("contradictory single case promoted cancellation to assertion failure");
        }
        var overridden = CompanionExample.OverriddenPass();
        var retryTag = new JsonObject { ["key"] = "tunit.test.retry_attempt", ["value"] = "0" };
        overridden.DenialCase["tags"]!.AsArray().Add(retryTag);
        overridden.DenialCase["tags"]!.AsArray().Add(retryTag.DeepClone());
        RequireFailure(overridden, "duplicate retry index on single override");
        foreach (bool whole in new[] { false, true })
        {
            var badCount = CompanionExample.FailedRetry();
            var parent = whole ? badCount.Report : badCount.Report["groups"]![0]!;
            parent["summary"]!["failed"] = -1;
            RequireFailure(badCount, $"invalid failure count, publication={whole}");
        }
        foreach (string count in new[] { "-1", "1", "3" })
        {
            var report = new CompanionExample();
            CompanionExample.Tag(report.Session, "tunit.test.count")["value"] = count;
            if (report.Decide() != EvidenceDecision.Incomplete || report.RowsBound)
            {
                errors.Add("accepted session count " + count);
            }
        }
        await Assert.That(errors).IsEmpty();

        static void SwapRetryIndices(CompanionExample report)
        {
            CompanionExample.Tag(report.DenialCase, "tunit.test.retry_attempt")["value"] = "0";
            CompanionExample.Tag(report.FirstCase, "tunit.test.retry_attempt")["value"] = "1";
        }

        void RequireFailure(CompanionExample report, string label)
        {
            try
            {
                var decision = report.Decide();
                if (decision != EvidenceDecision.OriginalFailure || report.RowsBound)
                {
                    errors.Add($"{label}: {decision}, bound={report.RowsBound}");
                }
            }
            catch (JsonException)
            {
                errors.Add($"{label}: decoding erased the independent failure");
            }
        }
    }
}
