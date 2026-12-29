using System.Text.Json.Nodes;
using DevTools.Core.Evidence;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace DevTools.Tests.Evidence;

internal sealed class RetryEvidence
{
    private const string _assertion = "TUnit.Assertions.Exceptions.AssertionException";
    private const string _cancellation = "System.OperationCanceledException";
    private readonly List<string> _errors = [];

    internal static async Task RequireIndependentPositionsAsync()
    {
        var evidence = new RetryEvidence();
        evidence.CheckOverrideTypes();
        evidence.CheckRepeatedPrimary();
        evidence.CheckSingleDiagnostics();
        evidence.CheckUnreadableSlots();
        evidence.CheckDamagedRetries();
        evidence.CheckFinalRetryErrors();
        evidence.CheckTerminalPosition();
        await Assert.That(evidence._errors).IsEmpty();
    }

    private void CheckRepeatedPrimary()
    {
        foreach (bool leadingHole in new[] { false, true })
        foreach (bool exact in new[] { false, true })
        {
            var report = CompanionExample.OverriddenPass();
            var row = report.Denial;
            row["attempts"] = JsonNode.Parse(leadingHole
                ? """[null,{"status":"passed","durationMs":1}]"""
                : """[{"status":"passed","durationMs":1},null]""");
            row["additionalTraceIds"] = new JsonArray(row["traceId"]!.DeepClone());
            report.DenialCase["tags"]!.AsArray().Add(new JsonObject
            {
                ["key"] = "tunit.test.retry_attempt", ["value"] = leadingHole ? "1" : "0",
            });
            if (!exact)
            {
                row["spanId"] = "9999999999999999";
            }
            Check(report, exact ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete,
                $"repeated trace, leading hole={leadingHole}, exact primary={exact}");
        }
    }

    private void CheckSingleDiagnostics()
    {
        var cancellation = CompanionExample.SingleError(_cancellation);
        cancellation.Denial["attempts"] = JsonNode.Parse("""
            [{"status":"error","durationMs":1,"exceptionType":"TUnit.Assertions.Exceptions.AssertionException"},null]
            """);
        cancellation.DenialCase["tags"]!.AsArray().Add(new JsonObject
        {
            ["key"] = "tunit.test.retry_attempt", ["value"] = "0",
        });
        Check(cancellation, EvidenceDecision.Incomplete, "conflicting single error");
        foreach (string diagnostic in new[] { "missing", "null", "blank", "number", "matching", "cancellation" })
        {
            var report = CompanionExample.SingleError(_assertion);
            report.Denial["attempts"] = JsonNode.Parse("""[{"status":"error","durationMs":1}]""");
            switch (diagnostic)
            {
                case "null": report.FirstAttempt["exceptionType"] = null; break;
                case "blank": report.FirstAttempt["exceptionType"] = " "; break;
                case "number": report.FirstAttempt["exceptionType"] = 1; break;
                case "matching": report.FirstAttempt["exceptionType"] = _assertion; break;
                case "cancellation": report.FirstAttempt["exceptionType"] = _cancellation; break;
            }
            Check(report, diagnostic == "cancellation" ? EvidenceDecision.Incomplete : EvidenceDecision.OriginalFailure,
                $"single error, diagnostic={diagnostic}");
        }
        var missingType = CompanionExample.SingleError(_assertion);
        missingType.Denial["exception"]!["type"] = null;
        missingType.Denial["attempts"] = JsonNode.Parse("""[{"status":"error","durationMs":1}]""");
        Check(missingType, EvidenceDecision.Incomplete, "no terminal assertion identity");
    }

    private void CheckUnreadableSlots()
    {
        foreach (bool passingOverride in new[] { false, true })
        {
            var history = new JsonArray(new JsonObject { ["durationMs"] = 1 });
            CheckHistory(EvidenceDecision.OriginalFailure, "missing status and unknown diagnostic");
            history[0]!["exceptionType"] = _cancellation;
            CheckHistory(EvidenceDecision.Incomplete, "missing status with cancellation");
            history[0]!["status"] = 1;
            history.Insert(0, new JsonObject
            {
                ["status"] = passingOverride ? "passed" : "error", ["durationMs"] = 1, ["exceptionType"] = _assertion,
            });
            CheckHistory(EvidenceDecision.Incomplete, "conflicting name in unreadable slot");

            void CheckHistory(EvidenceDecision expected, string scenario)
            {
                var report = passingOverride ? CompanionExample.OverriddenPass() : CompanionExample.SingleError(_assertion);
                report.Denial["attempts"] = history.DeepClone();
                Check(report, expected, $"{scenario}, override={passingOverride}");
            }
        }
    }

    private void CheckDamagedRetries()
    {
        var unknownRetry = CompanionExample.FailedRetry();
        unknownRetry.FirstAttempt["status"] = "error";
        unknownRetry.FirstAttempt["exceptionType"] = null;
        Check(unknownRetry, EvidenceDecision.Incomplete, "indexed error without assertion identity");
        foreach (bool damagedCount in new[] { false, true })
        {
            var retry = CompanionExample.FailedRetry();
            retry.Denial["spanId"] = "9999999999999999";
            retry.FirstAttempt["status"] = "error";
            retry.FirstAttempt["exceptionType"] = _assertion;
            if (damagedCount)
            {
                retry.Denial["retryAttempt"] = null;
            }
            else
            {
                retry.Denial["attempts"]!.AsArray()[^1] = null;
            }
            Check(retry, EvidenceDecision.OriginalFailure, $"indexed assertion, damaged count={damagedCount}");
        }
    }

    private void Check(CompanionExample report, EvidenceDecision expected, string scenario, bool bound = false, int exit = 0)
    {
        var decision = report.Decide(exit);
        if (decision != expected || report.RowsBound != bound ||
            report.Publication.ToString("N") != report.Report["publicationGeneration"]!.ToString())
        {
            _errors.Add($"{scenario}: expected {expected}/{bound}, observed {decision}/{report.RowsBound}, publication={report.Publication}");
        }
    }

    private void CheckOverrideTypes()
    {
        const string ApplicationError = "System.InvalidOperationException";
        const string TaskCancelled = "System.Threading.Tasks.TaskCanceledException";
        (string? Body, string? Event, string? Row, EvidenceDecision Expected, bool Bound)[] overrides =
        [
            (_assertion, _assertion, null, EvidenceDecision.OriginalFailure, true),
            (ApplicationError, ApplicationError, null, EvidenceDecision.OriginalFailure, true),
            ("System.ArgumentException", null, null, EvidenceDecision.OriginalFailure, true),
            (TaskCancelled, TaskCancelled, null, EvidenceDecision.Incomplete, true),
            (null, "System.TimeoutException", null, EvidenceDecision.Incomplete, true),
            (_cancellation, _cancellation, null, EvidenceDecision.Incomplete, true),
            (_cancellation, null, null, EvidenceDecision.Incomplete, true),
            (null, _cancellation, null, EvidenceDecision.Incomplete, true),
            (null, null, _cancellation, EvidenceDecision.Incomplete, true),
            (_assertion, _cancellation, null, EvidenceDecision.Incomplete, false),
            (_cancellation, _assertion, null, EvidenceDecision.Incomplete, false),
            (_assertion, _assertion, _cancellation, EvidenceDecision.Incomplete, false),
        ];
        foreach (var (body, eventType, row, expected, bound) in overrides)
        {
            var report = CompanionExample.OverriddenPass();
            if (body is not null)
            {
                report.DenialBody["tags"] = Tags("error.type", body);
            }
            if (eventType is not null)
            {
                report.DenialBody["events"]![0]!["tags"] = Tags("exception.type", eventType);
            }
            if (row is not null)
            {
                report.Denial["exception"] = new JsonObject { ["type"] = row };
            }
            Check(report, expected, $"override {body}/{eventType}/{row}", bound);
        }
        var error = CompanionExample.SingleError(ApplicationError);
        Check(error, EvidenceDecision.Incomplete, "explicit application error", bound: true, exit: 2);
        var retry = CompanionExample.FailedRetry();
        retry.DenialBody["status"] = "Error";
        retry.DenialBody["events"] = CompanionExample.OverriddenPass().DenialBody["events"]!.DeepClone();
        retry.DenialBody["events"]![0]!["tags"] = Tags("exception.type", _cancellation);
        Check(retry, EvidenceDecision.OriginalFailure, "later cancellation after independent failure", bound: true);

        static JsonArray Tags(string key, string value) => new(new JsonObject { ["key"] = key, ["value"] = value });
    }

    private void CheckFinalRetryErrors()
    {
        (string? Terminal, string? Indexed, bool Bound)[] histories =
        [
            (_assertion, _assertion, true),
            (_cancellation, _cancellation, true),
            (_assertion, _cancellation, false),
            (_cancellation, _assertion, false),
            (_cancellation, "System.TimeoutException", false),
            (_assertion, null, false),
            (null, _assertion, false),
        ];
        foreach (var (terminal, indexed, bound) in histories)
        foreach (bool firstPrimary in new[] { false, true })
        {
            var report = CompanionExample.RetryEndingInError(terminal, indexed, firstPrimary);
            Check(report, EvidenceDecision.OriginalFailure,
                $"final error {terminal}/{indexed}, first primary={firstPrimary}", bound, exit: 2);
        }

        // With no earlier failure, only the correctly indexed final error can supply one.
        foreach (bool firstPrimary in new[] { false, true })
        foreach (var (type, expected) in new[]
        {
            (_assertion, EvidenceDecision.OriginalFailure),
            (_cancellation, EvidenceDecision.Incomplete),
        })
        {
            var report = CompanionExample.RetryEndingInError(terminal: type, indexed: type, firstPrimary: firstPrimary);
            report.SetFirstError(_cancellation);
            Check(report, expected, $"cancelled first, final={type}, first primary={firstPrimary}", bound: true, exit: 2);
        }
    }

    private void CheckTerminalPosition()
    {
        foreach (bool firstPrimary in new[] { false, true })
        {
            foreach (bool truncated in new[] { false, true })
            {
                var report = CompanionExample.RetryEndingInError(terminal: _cancellation, indexed: _cancellation, firstPrimary: firstPrimary);
                report.SetFirstError(_assertion);
                if (truncated)
                {
                    report.Denial["attempts"]!.AsArray().RemoveAt(1);
                }
                Check(report, EvidenceDecision.OriginalFailure, $"truncated={truncated}, first primary={firstPrimary}",
                    bound: !truncated, exit: 2);
            }

            foreach (string damage in new[] { "none", "padding", "null count", "excess count" })
            foreach (var (type, expected) in new[] { (_assertion, EvidenceDecision.OriginalFailure), (_cancellation, EvidenceDecision.Incomplete) })
            {
                var report = CompanionExample.OverriddenRetry(type, firstPrimary);
                report.SetFirstError(_cancellation);
                if (damage != "none")
                {
                    report.Denial["attempts"]!.AsArray().Add((JsonNode?)null);
                }
                switch (damage)
                {
                    case "null count": report.Denial["retryAttempt"] = null; break;
                    case "excess count": report.Denial["retryAttempt"] = 2; break;
                }
                Check(report, expected, $"final override={type}, {damage}, first primary={firstPrimary}", bound: damage == "none");
            }
        }
    }
}
