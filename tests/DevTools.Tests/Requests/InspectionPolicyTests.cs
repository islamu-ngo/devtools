using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Requests;

[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class InspectionPolicyTests
{
    [Test, Property("Case", "static-disclosure")]
    public async Task UnreviewedDescriptionsAndLocationsStayPrivateWhileKeysRemainDiscoverableAsync()
    {
        var fixture = new InspectionExample();
        JsonObject document = InspectionExample.ReadObject(fixture.Repository);
        document["resources"]![1]!["description"] = "Review marker";
        File.WriteAllText(fixture.Repository, document.ToJsonString());

        JsonElement candidate = await fixture.JsonAsync(0, "describe", "project", "alpha");
        JsonElement project = candidate.GetProperty("resources")[0];
        await Assert.That(project.GetProperty("id").GetString()).IsEqualTo("alpha");
        await Assert.That(project.GetRawText().Contains("Review marker", StringComparison.Ordinal)).IsFalse();
        await Assert.That(project.TryGetProperty("locator", out _)).IsFalse();

        fixture.Approve("alpha-unit");
        JsonElement reviewed = await fixture.JsonAsync(0, "describe", "project", "alpha");
        JsonElement visible = reviewed.GetProperty("resources")[0];
        await Assert.That(visible.GetProperty("description").GetString()).IsEqualTo("Review marker");
        await Assert.That(visible.GetProperty("locator").GetString()).IsEqualTo("src/First.csproj");
    }

    [Test, Property("Case", "static-diagnosis")]
    public async Task DiagnosisReportsMissingAuthorityWithoutStartingComparisonAsync()
    {
        var fixture = new InspectionExample();
        JsonElement doctor = await fixture.JsonAsync(3, "doctor");
        await Assert.That(doctor.GetProperty("reasons")[0].GetString()).IsEqualTo("missing-approval");
        JsonElement comparison = await fixture.JsonAsync(3, "doctor", "compare", "membership");
        await Assert.That(comparison.GetProperty("scope").GetString()).IsEqualTo("entire-candidate-domain");
        JsonElement effects = comparison.GetProperty("effects");
        await Assert.That(effects.EnumerateArray().Select(effect => effect.GetString()).SequenceEqual(
            ["evaluate", "build", "discover"])).IsTrue();
        JsonElement explanation = await fixture.JsonAsync(0, "explain", "compare", "membership");
        await Assert.That(explanation.GetProperty("readiness").GetString()).IsEqualTo("blocked");
        await Assert.That(explanation.TryGetProperty("selectionRef", out _)).IsFalse();
    }
}
