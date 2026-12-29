using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Evidence;
using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Core.Selection;
using DevTools.Tests.Catalog;
using DevTools.Tests.Requests;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Evidence;

[NotInParallel]
public sealed class VerificationTests
{
    [Test, Property("Case", "verification-settlement")]
    public async Task OriginalFailureDoesNotImplySuccessfulCleanupAsync()
    {
        var observed = new Settlement
        {
            ExitCode = 0, StandardOutputClosed = true, StandardErrorClosed = true, Contained = false,
            Assertions = EvidenceDecision.OriginalFailure, OutputBinding = Sha256Digest.Compute("original"u8),
        };
        await Assert.That(observed.Settled).IsFalse();
        foreach (var completion in new[] { ExecutionCompletion.AssertionsInspected, ExecutionCompletion.CallerCancelled })
        {
            await Assert.That(observed.ObservedOutcome(completion)).IsEqualTo(ExecutionOutcome.AssertionFailed);
            await Assert.That(observed.Decide(completion)).IsEqualTo(ExecutionOutcome.Unresolved);
            await Assert.That((observed with { Contained = true }).Decide(completion)).IsEqualTo(ExecutionOutcome.AssertionFailed);
        }
        var clean = observed with { Assertions = EvidenceDecision.Clean };
        await Assert.That(clean.Decide(ExecutionCompletion.AssertionsInspected)).IsEqualTo(ExecutionOutcome.Unresolved);
        await Assert.That(clean.ObservedOutcome(ExecutionCompletion.AssertionsInspected)).IsEqualTo(ExecutionOutcome.Unresolved);
        await Assert.That((clean with { Contained = true }).Decide(ExecutionCompletion.CallerCancelled)).IsEqualTo(ExecutionOutcome.Cancelled);
        await Assert.That((observed with { OutputBinding = default }).Decide(ExecutionCompletion.AssertionsInspected))
            .IsEqualTo(ExecutionOutcome.Unresolved);
        await Assert.That((observed with { OutputBinding = default }).ObservedOutcome(ExecutionCompletion.AssertionsInspected))
            .IsEqualTo(ExecutionOutcome.Unresolved);
        await Assert.That((observed with { StandardErrorClosed = false }).ObservedOutcome(ExecutionCompletion.CallerCancelled))
            .IsEqualTo(ExecutionOutcome.Unresolved);

        await Assert.That((observed with { StandardOutputClosed = false }).ObservedOutcome(ExecutionCompletion.AssertionsInspected))
            .IsEqualTo(ExecutionOutcome.Unresolved);
        await Assert.That((observed with { ExitCode = null }).ObservedOutcome(ExecutionCompletion.AssertionsInspected))
            .IsEqualTo(ExecutionOutcome.Unresolved);
    }

    [SupportedOSPlatform("linux")]
    [Test, Property("Case", "verification-pin")]
    public async Task PinnedVerificationRejectsMemberAndChangedPolicyAsync()
    {
        var fixture = new InspectionExample();
        fixture.Approve("alpha-unit", "beta-unit", "both");
        var aggregate = await fixture.JsonAsync(0, "verify", "shared.access", "--plan");
        var member = await fixture.JsonAsync(0, "verify", "beta.login", "--plan");
        string expected = aggregate.GetProperty("selectionRef").GetString()!;
        string substituted = member.GetProperty("selectionRef").GetString()!;
        await Assert.That(substituted).IsNotEqualTo(expected);
        await RequireDriftAsync(substituted);
        fixture.Approve("alpha-unit", "both");
        await RequireDriftAsync(expected);
        string blocked = await fixture.RunAsync(3, "verify", "shared.access", "--format", "json");
        await Assert.That(ResultContract.Accepts(blocked)).IsTrue();
        using var refusal = JsonDocument.Parse(blocked);
        await Assert.That(refusal.RootElement.GetProperty("reasons")[0].GetString()).IsEqualTo("unapproved-configuration");
        await Assert.That(refusal.RootElement.GetProperty("blockedConfiguration").GetString()).IsEqualTo("beta-unit");
        foreach (string field in new[] { "blockedConfiguration", "scope", "requiredRows", "requiredObservations" })
        {
            var invalid = System.Text.Json.Nodes.JsonNode.Parse(blocked)!.AsObject();
            invalid.Remove(field);
            await Assert.That(ResultContract.Accepts(invalid.ToJsonString())).IsFalse();
        }

        async Task RequireDriftAsync(string reference)
        {
            string json = await fixture.RunAsync(9, "verify", "shared.access", "--expect-selection", reference, "--format", "json");
            using var document = JsonDocument.Parse(json);
            var answer = document.RootElement;
            await Assert.That(ResultContract.Accepts(json)).IsTrue();
            await Assert.That(answer.GetProperty("operationsStarted").GetInt32()).IsEqualTo(0);
            await Assert.That(answer.GetProperty("reasons")[0].GetString()).IsEqualTo("drift");
            await Assert.That(answer.GetProperty("complete").GetBoolean()).IsFalse();
        }
    }

    [Test, Property("Case", "suite-barrier")]
    public async Task FinalOwnerSubstitutionPreventsEveryLaunchAsync()
    {
        var fixture = new CatalogExample();
        var edges = fixture.Rows.SelectMany(row => row.Obligations.Select(edge => new ProofEdge(Source: row.Key,
            Scenario: edge.Scenario, Observation: new ObservationKey(Module: edge.Module, Occurrence: edge.Occurrence)))).ToArray();
        NativeBinding[] expected = [.. edges.GroupBy(edge => edge.Observation).Select(group => new NativeBinding
        {
            Observation = group.Key, Method = new MethodIdentity("Example", "Checks", group.Key.Occurrence.Value),
            Claim = "checks.access", Primary = group.First().Scenario, Secondary = [.. group.Skip(1).Select(edge => edge.Scenario)],
        })];
        NativeBinding[] substituted = [.. expected.Select(item => item.Primary.Id == "beta.deny"
            ? item with { Method = new MethodIdentity("Example", "Checks", "CaseVariant") } : item)];
        await Assert.That(SelectionFreeze.Admit(edges, expected, substituted)).IsNull();
        await Assert.That(SelectionFreeze.Admit(edges, expected, expected[..^1])).IsNull();
        await Assert.That(SelectionFreeze.Admit(edges, expected, [.. expected, expected[0]])).IsNull();
        SelectionFreeze? clean = SelectionFreeze.Admit(edges, expected, expected.Reverse());
        await Assert.That(clean?.Observations.Length).IsEqualTo(3);
        await Assert.That(edges.Length).IsEqualTo(4);
    }

    [Test, Property("Case", "suite-strength")]
    public async Task SuiteCannotClaimCapabilityVerificationAsync()
    {
        string digest = new('a', 64);
        var result = System.Text.Json.Nodes.JsonNode.Parse($$"""
            {"schemaVersion":1,"purpose":"test","strength":"suite-only","authority":"local","complete":true,
             "settlement":"settled","outcome":"passed","operationsStarted":6,"assertionBatches":2,
             "requiredObservations":2,"passedObservations":2,"elapsedMilliseconds":100,
             "run":"11111111111111111111111111111111","suite":"checks.access","profile":"unit",
             "selectionRef":"v1:{{digest}}","declarations":"{{digest}}","policy":"{{digest}}","reasons":[],"nextActions":[]}
            """)!.AsObject();
        await Assert.That(ResultContract.Accepts(result.ToJsonString())).IsTrue();
        foreach (string field in new[] { "selectionRef", "suite", "run", "assertionBatches", "policy", "requiredObservations" })
        {
            var invalid = result.DeepClone().AsObject();
            invalid.Remove(field);
            await Assert.That(ResultContract.Accepts(invalid.ToJsonString())).IsFalse();
        }
        result["strength"] = "verified";
        await Assert.That(ResultContract.Accepts(result.ToJsonString())).IsFalse();
        result["purpose"] = "verify";
        result.Remove("suite");
        result["scope"] = "shared.access";
        result["requiredRows"] = new System.Text.Json.Nodes.JsonArray("alpha-verify", "beta-verify", "both");
        result["exclusions"] = new System.Text.Json.Nodes.JsonArray();
        await Assert.That(ResultContract.Accepts(result.ToJsonString())).IsTrue();
        foreach (string field in new[] { "scope", "requiredRows", "exclusions", "selectionRef", "declarations", "policy" })
        {
            var invalid = result.DeepClone().AsObject();
            invalid.Remove(field);
            await Assert.That(ResultContract.Accepts(invalid.ToJsonString())).IsFalse();
        }
    }
}
