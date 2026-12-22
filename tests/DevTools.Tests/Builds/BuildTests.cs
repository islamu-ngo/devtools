using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Core.Catalog;
using DevTools.Core.Selection;
using DevTools.Execution.Builds;
using DevTools.Tests.Requests;
using DevTools.Tests.Selection;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Builds;

[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class BuildTests
{
    private static readonly string[] _expectedTargets = ["net10.0", "net11.0"];

    [Test, Property("Case", "build-sharing")]
    public async Task SharedOccurrencesKeepDistinctConfiguredRootsAsync()
    {
        var fixture = new SelectionExample();
        WorkPlan plan = fixture.Select(fixture.Corpus.Aggregate).Plan;
        await Assert.That(plan.Edges.Length).IsEqualTo(4);
        await Assert.That(plan.BuildRoots.Select(root => root.Project.Id)).IsEquivalentTo(fixture.Corpus.ExpectedProjects);

        ConfigurationRow beta = fixture.Row("beta-unit");
        ResourceKey other = fixture.Declare(kind: ResourceKind.Framework, id: "net11.0");
        fixture.Replace(beta with
        {
            Obligations = [.. beta.Obligations.Select(edge => edge.Module.Project.Id == "alpha"
                ? edge with { Module = edge.Module with { Framework = other } } : edge)],
        });
        WorkPlan different = fixture.Select(fixture.Corpus.Aggregate).Plan;
        await Assert.That(different.BuildRoots.Where(root => root.Project.Id == "alpha")
            .Select(root => root.Framework.Id).Order(StringComparer.Ordinal).ToArray())
            .IsEquivalentTo(_expectedTargets);
        await Assert.That(different.BuildRoots.Length).IsEqualTo(3);
    }

    [Test, Property("Case", "build-closure")]
    public async Task BackdatedAndRestoredHelperCannotReuseBindingAsync()
    {
        string privateRoot = Directory.CreateTempSubdirectory("build-output-").FullName;
        File.WriteAllText(Path.Combine(privateRoot, "Shared.dll"), "prepared-target");
        string helper = Path.Combine(privateRoot, "Support.dll");
        File.WriteAllText(helper, "left");
        var original = new OutputBinding(privateRoot);
        await Assert.That(original.Unchanged()).IsTrue();
        string other = Directory.CreateTempSubdirectory("other-output-").FullName;
        File.Move(helper, Path.Combine(other, "original"));
        File.WriteAllText(helper, "east");
        File.SetLastWriteTimeUtc(helper, DateTime.UnixEpoch);
        await Assert.That(original.Unchanged()).IsFalse();
        File.WriteAllText(helper, "left");
        await Assert.That(original.Unchanged()).IsFalse();
        File.Delete(helper);
        await Assert.That(original.Unchanged()).IsFalse();
    }

    [Test, Property("Case", "build-extensions")]
    public async Task RuntimeClosureRejectsTestOverridesAndRedirectedFilesAsync()
    {
        foreach (string name in new[] { "testconfig.json", "App.testconfig.json", "App.testingplatformextensions.json" })
        {
            string root = Directory.CreateTempSubdirectory("output-").FullName;
            File.WriteAllText(Path.Combine(root, name), """{"commandLineOptions":{"ignore-exit-code":"2"}}""");
            await Assert.That(() => new OutputBinding(root)).Throws<InvalidDataException>();
        }
        string folder = Directory.CreateTempSubdirectory("redirect-").FullName;
        File.CreateSymbolicLink(Path.Combine(folder, "Shared.dll"), Path.Combine(folder, "missing"));
        await Assert.That(() => new OutputBinding(folder)).Throws<InvalidDataException>();
    }

    [Test, Property("Case", "build-admission")]
    public async Task UnapprovedAndCrossedRequestsCannotStartTheSdkAsync()
    {
        var fixture = new InspectionExample();
        string body = await fixture.RunAsync(3, "build", "unit", "--format", "json");
        await Assert.That(ResultContract.Accepts(body)).IsTrue();
        using JsonDocument document = JsonDocument.Parse(body);
        await Assert.That(document.RootElement.GetProperty("operationsStarted").GetInt32()).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("authority").GetString()).IsEqualTo("none");
        JsonElement refusal = await fixture.JsonAsync(2, "build", "unit", "--project", "beta");
        await Assert.That(refusal.GetProperty("purpose").GetString()).IsEqualTo("usage");
    }

    [Test, Property("Case", "build-schema")]
    public async Task BuiltResultRequiresBoundOutputAndCannotClaimTestsAsync()
    {
        string digest = new('a', 64);
        var answer = new JsonObject
        {
            ["schemaVersion"] = 1, ["purpose"] = "build", ["strength"] = "build-only", ["authority"] = "local",
            ["outcome"] = "built", ["complete"] = true, ["settlement"] = "settled", ["operationsStarted"] = 1,
            ["elapsedMilliseconds"] = 123, ["reasons"] = new JsonArray(), ["nextActions"] = new JsonArray(),
            ["project"] = "alpha", ["profile"] = "unit", ["framework"] = "alternate", ["sdk"] = "11.0.101",
            ["run"] = new string('b', 32), ["selectionRef"] = "v1:" + digest,
            ["declarations"] = digest, ["policy"] = digest, ["outputDigest"] = digest,
        };
        await Assert.That(ResultContract.Accepts(answer.ToJsonString())).IsTrue();
        foreach (string key in new[] { "outputDigest", "project", "framework", "sdk", "run" })
        {
            JsonObject missing = answer.DeepClone().AsObject();
            missing.Remove(key);
            await Assert.That(ResultContract.Accepts(missing.ToJsonString())).IsFalse();
        }
        answer["strength"] = "verified";
        await Assert.That(ResultContract.Accepts(answer.ToJsonString())).IsFalse();
    }
}
