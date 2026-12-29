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
        await RequireBoundedRefusalAsync(new InspectionExample());
    }

    [SupportedOSPlatform("linux")]
    private static async Task RequireBoundedRefusalAsync(InspectionExample fixture)
    {
        var requirements = InspectionExample.ReadObject(fixture.Requirements);
        var claim = requirements["claims"]!.AsArray().Single(item => item!["id"]!.ToString() == "shared.access")!;
        var omissions = claim["omissions"]!.AsArray();
        for (int i = 0; i < 2048; i++)
        {
            omissions.Add(FormattableString.Invariant($"omit{i:D4}").PadRight(120, 'x'));
        }
        // Measure a real blocked answer, then grow its ASCII identifiers by the remaining byte count.
        string small = await RefusalAsync();
        int remaining = 262144 - System.Text.Encoding.UTF8.GetByteCount(small);
        for (int i = 0; i < omissions.Count && remaining > 0; i++)
        {
            int grow = Math.Min(8, remaining);
            omissions[i] = omissions[i]!.ToString() + new string('x', grow);
            remaining -= grow;
        }
        string exact = await RefusalAsync();
        await Assert.That(System.Text.Encoding.UTF8.GetByteCount(exact)).IsEqualTo(262144);
        await Assert.That(ResultContract.Accepts(exact)).IsTrue();
        omissions[^1] = omissions[^1]!.ToString() + "x";
        string over = await RefusalAsync();
        await Assert.That(ResultContract.Accepts(over)).IsTrue();
        using var document = JsonDocument.Parse(over);
        await Assert.That(document.RootElement.GetProperty("reasons")[0].GetString()).IsEqualTo("result-too-large");
        await Assert.That(document.RootElement.GetProperty("operationsStarted").GetInt32()).IsEqualTo(0);
        JsonElement next = document.RootElement.GetProperty("nextActions")[0];
        string[] route = [next.GetProperty("operation").GetString()!, next.GetProperty("kind").GetString()!];
        var page = await fixture.JsonAsync(0, route);
        List<string> observed = [];
        HashSet<string> cursors = [];
        while (true)
        {
            foreach (var resource in page.GetProperty("resources").EnumerateArray())
            {
                if (resource.GetProperty("id").GetString() == "shared.access")
                {
                    await Assert.That(resource.GetProperty("exclusionOffset").GetInt32()).IsEqualTo(observed.Count);
                    await Assert.That(resource.GetProperty("exclusionTotal").GetInt32()).IsEqualTo(omissions.Count);
                    observed.AddRange(resource.GetProperty("exclusions").EnumerateArray().Select(id => id.GetString()!));
                }
            }
            if (page.GetProperty("complete").GetBoolean())
            {
                break;
            }
            string cursor = page.GetProperty("nextCursor").GetString()!;
            await Assert.That(cursors.Add(cursor) && cursors.Count <= 32).IsTrue();
            page = await fixture.JsonAsync(0, [.. route, "--cursor", cursor]);
        }
        await Assert.That(observed.SequenceEqual(omissions.Select(id => id!.ToString()))).IsTrue();
        string plain = await fixture.RunAsync(3, "verify", "shared.access");
        await Assert.That(plain.Contains("result-too-large", StringComparison.Ordinal)).IsTrue();

        Task<string> RefusalAsync()
        {
            File.WriteAllText(fixture.Requirements, requirements.ToJsonString());
            fixture.Approve("alpha-unit", "both");
            return fixture.RunAsync(3, "verify", "shared.access", "--format", "json");
        }
    }
}
