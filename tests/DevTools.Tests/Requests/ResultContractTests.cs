using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Requests;

[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class ResultContractTests
{
    [Test, Property("Case", "static-schema")]
    public async Task APreviewNeedsAnIntactSelectionAndCannotClaimExecutionAsync()
    {
        var fixture = new InspectionExample();
        JsonElement preview = await fixture.JsonAsync(0, "verify", "beta.login", "--plan");
        Action<JsonObject>[] changes =
        [
            item => item["schemaVersion"] = 2,
            item => item["purpose"] = "run",
            item => item["complete"] = false,
            item => item["authority"] = "protected",
            item => item["verified"] = true,
            item => item["operationsStarted"] = 1,
            item => item.Remove("selectionRef"),
            item => item.Remove("owners"),
            item => item["owners"] = new JsonArray(),
            item => item["owners"]![0]!["required"] = 0,
            item => item["owners"]![1] = item["owners"]![0]!.DeepClone(),
            item => item["requiredObservations"] = 0,
            item => item["edges"] = new JsonArray(),
            item => item["edges"]![0]!.AsObject().Remove("occurrence"),
        ];
        foreach (Action<JsonObject> change in changes)
        {
            JsonObject invalid = JsonNode.Parse(preview.GetRawText())!.AsObject();
            change(invalid);
            await Assert.That(ResultContract.Accepts(invalid.ToJsonString())).IsFalse();
        }
        JsonElement suite = await fixture.JsonAsync(0, "explain", "test", "alpha.login");
        await Assert.That(suite.GetProperty("owners").GetArrayLength()).IsEqualTo(1);
        foreach (string[] request in new string[][] { ["explain", "build", "unit"], ["explain", "audit", "dependencies"] })
        {
            JsonElement nonTest = await fixture.JsonAsync(0, request);
            await Assert.That(nonTest.GetProperty("owners").GetArrayLength()).IsEqualTo(0);
        }
    }

    [Test, Property("Case", "static-boundary")]
    public async Task DisplayTextCannotInjectActionsOrExceedTheSingleAnswerBoundAsync()
    {
        var fixture = new InspectionExample();
        JsonObject document = InspectionExample.ReadObject(fixture.Requirements);
        JsonObject claim = document["claims"]![0]!.AsObject();
        claim["description"] = "::warning::synthetic\u202e";
        File.WriteAllText(fixture.Requirements, document.ToJsonString());
        fixture.Approve("alpha-unit");
        JsonElement safe = await fixture.JsonAsync(0, "describe", "capability", "alpha.login");
        await Assert.That(safe.GetRawText().Contains("synthetic", StringComparison.Ordinal)).IsFalse();
        string plain = await fixture.RunAsync(0, "describe", "capability", "alpha.login");
        await Assert.That(plain.Contains("synthetic", StringComparison.Ordinal)).IsFalse();
        claim["description"] = new string('x', 262144);
        File.WriteAllText(fixture.Requirements, document.ToJsonString());
        fixture.Approve("alpha-unit");
        JsonElement oversized = await fixture.JsonAsync(3, "describe", "capability", "alpha.login");
        await Assert.That(oversized.GetProperty("reasons")[0].GetString()).IsEqualTo("result-too-large");
        await Assert.That(oversized.TryGetProperty("resources", out _)).IsFalse();
    }
}
