using System.Text.Json.Nodes;
using DevTools.Core.Evidence;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;

namespace DevTools.Tests.Evidence;

internal static class PublicationDiagnostics
{
    internal static async Task RequireUniqueKeysAsync()
    {
        List<string> errors = [];
        foreach (bool overridden in new[] { false, true })
        foreach (string location in new[] { "session", "case", "body", "event" })
        foreach (string values in new[] { "a", "ab", "ba", "aa" })
        {
            if (!overridden && location == "event")
            {
                continue; // A clean body has no exception event.
            }
            var report = overridden ? CompanionExample.OverriddenPass() : new CompanionExample();
            var owner = location switch
            {
                "session" => report.Session,
                "case" => report.DenialCase,
                "body" => report.DenialBody,
                "event" => report.DenialBody["events"]![0]!,
                _ => throw new InvalidOperationException(),
            };
            JsonNode tags = owner["tags"] ?? new JsonArray();
            foreach (char value in values)
            {
                tags.AsArray().Add(new JsonObject { ["key"] = "diagnostic", ["value"] = value.ToString() });
            }
            owner["tags"] ??= tags;
            bool unique = values.Length == 1;
            var expected = overridden ? EvidenceDecision.OriginalFailure :
                unique ? EvidenceDecision.Clean : EvidenceDecision.Incomplete;
            var actual = report.Decide();
            if (actual != expected || report.RowsBound != unique || report.Publication == Guid.Empty)
            {
                errors.Add($"{location} {values}, override={overridden}: {actual}, bound={report.RowsBound}");
            }
        }
        await Assert.That(errors).IsEmpty();
    }

    internal static async Task RequireDiagnosticIsolationAsync()
    {
        List<string> errors = [];
        CheckFinalBodyIsolation(errors);
        CheckPositionOwnership(errors);
        foreach (string damage in new[] { "number", "null", "duration", "event", "filter", "session" })
        foreach (bool retry in new[] { true, false })
        {
            var report = retry ? CompanionExample.FailedRetry() : CompanionExample.OverriddenPass();
            switch (damage)
            {
                case "number": CompanionExample.Tag(report.Session, "tunit.test.count")["value"] = 2; break;
                case "null": CompanionExample.Tag(report.Session, "tunit.test.count")["value"] = null; break;
                case "duration": report.Session["durationMs"] = null; break;
                case "event":
                    var body = report.Spans.Single(span => span!["spanType"]!.ToString() == "test body" &&
                        span["status"]!.ToString() == "Error")!;
                    body["events"]![0]!["unexpected"] = true;
                    break;
                case "filter": CompanionExample.Tag(report.Session, "tunit.filter")["value"] = null; break;
                case "session": CompanionExample.Tag(report.Session, "tunit.session.id")["value"] = 1; break;
            }
            bool attributable = damage is not ("filter" or "session");
            var actual = report.Decide();
            if (actual != (attributable ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete) ||
                report.RowsBound || report.Inspection!.Publication.HasValue != attributable)
            {
                errors.Add($"{damage}, retry={retry}: {actual}, bound={report.RowsBound}");
            }
        }
        var clean = new CompanionExample();
        CompanionExample.Tag(clean.Session, "tunit.test.count")["value"] = 2;
        if (clean.Decide() != EvidenceDecision.Incomplete || clean.RowsBound)
        {
            errors.Add("invalid session count qualified");
        }
        await Assert.That(errors).IsEmpty();
    }

    private static void CheckPositionOwnership(List<string> errors)
    {
        const string Cancellation = "System.OperationCanceledException";
        foreach (bool firstPrimary in new[] { false, true })
        foreach (bool collision in new[] { false, true })
        foreach (string prior in new[] { "direct", "assertion", "no event", "no body" })
        {
            var report = CompanionExample.RetryEndingInError(terminal: Cancellation, indexed: Cancellation, firstPrimary: firstPrimary);
            if (prior != "direct")
            {
                report.SetFirstError("TUnit.Assertions.Exceptions.AssertionException");
            }
            if (prior == "no body")
            {
                report.Spans.RemoveAt(report.Spans.Count - 1);
            }
            if (prior == "no event")
            {
                report.Spans[^1]!.AsObject().Remove("events");
            }
            if (collision)
            {
                CompanionExample.Tag(report.DenialCase, "tunit.test.retry_attempt")["value"] = "0";
            }
            bool failed = prior == "direct" || (!collision && prior == "assertion");
            var expected = failed ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete;
            bool bound = !collision && prior != "no body";
            var actual = report.Decide(exit: 2);
            if (actual != expected || report.RowsBound != bound || report.Publication.ToString("N") != report.Report["publicationGeneration"]!.ToString())
            {
                errors.Add($"{prior}, first primary={firstPrimary}, collision={collision}: {actual}, bound={report.RowsBound}");
            }
        }
    }

    private static void CheckFinalBodyIsolation(List<string> errors)
    {
        const string Cancellation = "System.OperationCanceledException";
        const string Assertion = "TUnit.Assertions.Exceptions.AssertionException";
        foreach (bool firstPrimary in new[] { false, true })
        foreach (bool truncated in new[] { false, true })
        foreach (bool priorAssertion in new[] { true, false })
        foreach (string damage in new[] { "absent", "id", "parent", "second body", "hook", "second case", "case hook" })
        {
            var report = CompanionExample.RetryEndingInError(terminal: Cancellation, indexed: Cancellation, firstPrimary: firstPrimary);
            report.SetFirstError(priorAssertion ? Assertion : Cancellation);
            if (truncated)
            {
                report.Denial["attempts"]!.AsArray().RemoveAt(1);
            }
            var body = report.DenialBody;
            switch (damage)
            {
                case "absent": report.Spans.Remove(body); break;
                case "id": body.AsObject().Remove("spanId"); break;
                case "parent": body["parentSpanId"] = "abcdef0123456789"; break;
                case "second body": AddCompetitor(body); break;
                case "hook": Collide(body); break;
                case "second case": AddCompetitor(report.DenialCase); break;
                case "case hook": Collide(report.DenialCase); break;
            }
            // With neither a final status nor a unique final case, the count alone cannot separate the errors.
            bool ambiguous = truncated && damage is "second case" or "case hook";
            var expected = priorAssertion && !ambiguous ? EvidenceDecision.OriginalFailure : EvidenceDecision.Incomplete;
            var actual = report.Decide(exit: 2);
            if (actual != expected || report.RowsBound || report.Publication.ToString("N") != report.Report["publicationGeneration"]!.ToString())
            {
                errors.Add($"{damage}, first primary={firstPrimary}, truncated={truncated}, prior assertion={priorAssertion}: {actual}");
            }

            void AddCompetitor(JsonNode original)
            {
                var other = original.DeepClone();
                other["spanId"] = "abc1234567890123";
                report.Spans.Add(other);
            }

            void Collide(JsonNode original)
            {
                var hook = CompanionExample.AfterHook(original);
                hook["spanId"] = original["spanId"]!.DeepClone();
                report.Spans.Add(hook);
            }
        }
    }
}
