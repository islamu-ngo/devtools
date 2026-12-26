using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Core.Evidence;
using DevTools.Core.Execution;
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
        JsonNode row = example.Rows[1]!;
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
    }

    [Test, Property("Case", "history-pairing")]
    public async Task SameIdentifiersWithSwappedObligationsCannotPassAsync()
    {
        var example = new CompanionExample();
        JsonNode first = example.Rows[0]!["customProperties"]!.DeepClone();
        example.Rows[0]!["customProperties"] = example.Rows[1]!["customProperties"]!.DeepClone();
        example.Rows[1]!["customProperties"] = first;
        await Assert.That(example.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        var reordered = new CompanionExample();
        JsonNode last = reordered.Rows[1]!;
        reordered.Rows.RemoveAt(1);
        reordered.Rows.Insert(0, last);
        await Assert.That(reordered.Decide()).IsEqualTo(EvidenceDecision.Clean);
        await Assert.That(reordered.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
    }

    [Test, Property("Case", "history-override")]
    public async Task OriginalBodyExceptionOutranksOverriddenPassAsync()
    {
        var example = new CompanionExample();
        example.Spans[4]!["status"] = "Error";
        example.Spans[4]!["events"] = JsonNode.Parse("""[{"name":"exception","timestampMs":3}]""");
        await Assert.That(example.Decide()).IsEqualTo(EvidenceDecision.OriginalFailure);
        var missing = new CompanionExample();
        missing.Spans.RemoveAt(4);
        await Assert.That(missing.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        var duplicate = new CompanionExample();
        duplicate.Spans.Add(duplicate.Spans[4]!.DeepClone());
        await Assert.That(() => duplicate.Decide()).Throws<InvalidDataException>();
    }

    [Test, Property("Case", "history-contract")]
    public async Task ZeroExitCannotReplaceFreshCompleteEvidenceAsync()
    {
        Action<CompanionExample>[] damage =
        [
            example => example.Report["schemaVersion"] = 2,
            example => example.Report["assemblyName"] = "Other",
            example => example.Report["publicationGeneration"] = "00000000000000000000000000000000",
            example => example.Rows.RemoveAt(0),
            example => example.Rows.Add(example.Rows[0]!.DeepClone()),
            example => example.Rows[1]!["startTime"] = "2026-12-20T12:00:00Z",
            example => example.Rows[1]!["status"] = "skipped",
            example => example.Rows[1]!["status"] = "cancelled",
            example => example.Rows[1]!["status"] = "error",
            example => example.Rows[1]!["retryAttempt"] = 1,
            example => example.Report["summary"]!["passed"] = 1,
            example => example.Report["groups"]![0]!["summary"]!["failed"] = 1,
            example => example.Spans[3]!["tags"]![0]!["value"] = "u1",
        ];
        foreach (Action<CompanionExample> corrupt in damage)
        {
            var example = new CompanionExample();
            corrupt(example);
            await Assert.That(example.Decide()).IsEqualTo(EvidenceDecision.Incomplete);
        }
        var malformed = new CompanionExample();
        malformed.Report["merged"] = true;
        await Assert.That(() => malformed.Decide()).Throws<JsonException>();
        var nullAttempt = new CompanionExample();
        nullAttempt.Rows[0]!["attempts"] = null;
        await Assert.That(() => nullAttempt.Decide()).Throws<JsonException>();
        await Assert.That(new CompanionExample().Decide(exit: 2)).IsEqualTo(EvidenceDecision.Incomplete);
    }
}
