using DevTools.Core.Evidence;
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
    }
}
