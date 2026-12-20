using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using Corvus.Text.Json.Validator;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Policy;

/// <summary>Both implementations must agree with the independent examples, not just with each other.</summary>
[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class PolicySchemaTests
{
    [Test, Property("Case", "repository-schema")]
    public async Task RepositoryShapeAndReaderRejectUnknownOrIncompleteDeclarationsAsync()
    {
        var fixture = new PolicyExample();
        await CompareAsync(
            schemaName: "repository",
            instance: fixture.Repository,
            path: fixture.RepositoryFile,
            sample: fixture,
            invalid:
            [
                document => document["limits"]!["memoryMiB"] = 0,
                document => document["resources"]![1]!.AsObject().Remove("role"),
                document => document["resources"]![1]!["locator"] = "/outside.csproj",
                document => document["configurations"]![0]!["effects"]![0] = "execute-command",
                document => document["traits"]!["scenario"] = null,
            ],
            semanticError: document => document["configurations"]![0]!["project"] = "missing");
    }

    [Test, Property("Case", "requirements-schema")]
    public async Task RequirementShapeAndReaderDistinguishMissingEdgesFromDanglingOwnersAsync()
    {
        var fixture = new PolicyExample();
        await CompareAsync(
            schemaName: "requirements",
            instance: fixture.Requirements,
            path: fixture.RequirementsFile,
            sample: fixture,
            invalid:
            [
                document => document["scenarios"]![0]!["outcome"] = "ignored",
                document => document["claims"]![0]!["kind"] = "project",
                document => document["claims"]![0]!["id"] = "unqualified",
                document => document["claims"]![0]!["alternatives"]![0]!["obligations"]!.AsArray().Clear(),
                document => document["claims"]![0]!["alternatives"]![0]!["members"]!.AsArray().Add("connected"),
            ],
            semanticError: document => document["claims"]![0]!["alternatives"]![0]!["obligations"]![0]!["module"] = "missing");
    }

    [Test, Property("Case", "approval-schema")]
    public async Task ApprovalShapeAndReaderRejectBadAuthorityIdentityAndTimeAsync()
    {
        var fixture = new PolicyExample();
        await CompareAsync(
            schemaName: "approval",
            instance: fixture.Approval,
            path: fixture.ApprovalFile,
            sample: fixture,
            invalid:
            [
                document => document["authority"] = "checkout",
                document => document["baseRevision"] = "main",
                document => document["requirementsDigest"] = new string('A', 64),
                document => document["validUntil"] = "2026-02-30T00:00:00Z",
                document => document["configurations"]!.AsArray().Add("basic"),
            ],
            semanticError: document => document["baseReference"] = "origin/../other");
    }

    private static async Task CompareAsync(
        string schemaName,
        JsonObject instance,
        string path,
        PolicyExample sample,
        IEnumerable<Action<JsonObject>> invalid,
        Action<JsonObject> semanticError)
    {
        string file = Path.Combine(AppContext.BaseDirectory, "schemas", $"{schemaName}.schema.json");
        var options = new JsonSchema.Options(alwaysAssertFormat: true, allowFileSystemAndHttpResolution: false);
        JsonSchema schema = JsonSchema.FromText(text: File.ReadAllText(file), options: options, refreshCache: true);

        await CheckAsync(change: null, structural: true, readable: true);
        await CheckAsync(change: doc => doc["schemaVersion"] = 2, structural: false, readable: false);
        await CheckAsync(change: doc => doc.Remove("repository"), structural: false, readable: false);
        await CheckAsync(change: doc => doc["command"] = "not-permitted", structural: false, readable: false);
        foreach (Action<JsonObject> change in invalid)
        {
            await CheckAsync(change: change, structural: false, readable: false);
        }
        await CheckAsync(change: semanticError, structural: true, readable: false);

        async Task CheckAsync(Action<JsonObject>? change, bool structural, bool readable)
        {
            JsonObject document = instance.DeepClone().AsObject();
            change?.Invoke(document);
            string json = document.ToJsonString();
            File.WriteAllText(path, json);
            await Assert.That(schema.Validate(json: json)).IsEqualTo(structural);
            bool rejected = PolicyExample.Refuses<InvalidDataException>(() => sample.Read());
            await Assert.That(rejected).IsEqualTo(!readable);
        }
    }
}
