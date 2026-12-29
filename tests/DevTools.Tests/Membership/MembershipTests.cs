using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Corvus.Text.Json.Validator;
using DevTools.Core.Catalog;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Membership;
using DevTools.Tests.Catalog;
using DevTools.Tests.Requests;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Membership;

[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class MembershipTests
{
    private static readonly TraitMapping _mapping = new()
    {
        Claim = "component", Scenario = "behavior", Occurrence = "example", Secondary = "also",
    };

    [Test, Property("Case", "membership-relations")]
    public async Task SharedRowRequiresEveryScenarioAndConfiguredOwnerAsync()
    {
        var catalog = new CatalogExample();
        ConfiguredModule alpha = Owner(catalog, "alpha-unit");
        ConfiguredModule beta = Owner(catalog, "beta-unit");
        var shared = Row(alpha, "Allowed", "alpha.login", "alpha.accept", "shared-positive", "beta.accept");
        var first = Row(alpha, "FirstDenied", "alpha.login", "alpha.deny", "first-denial");
        var last = Row(beta, "SecondDenied", "beta.login", "beta.deny", "second-denial");
        ResourceCatalog obligations = catalog.Create();
        await Assert.That(Covers(shared, first, last)).IsTrue();
        await Assert.That(Covers(shared with { Secondary = [] }, first, last)).IsFalse();
        await Assert.That(Covers(shared, first)).IsFalse();
        await Assert.That(Covers(shared, first, last with { Observation = last.Observation with { Module = alpha } })).IsFalse();
        await Assert.That(Covers(shared, first, last with { Claim = "alpha.login" })).IsFalse();
        await Assert.That(Covers(shared, first, last, Row(beta, "Extra", "beta.login", "beta.deny", "unexpected"))).IsFalse();
        await Assert.That(() => Covers(shared, first, last, last)).Throws<InvalidDataException>();
        await Assert.That(() => Covers(shared, first with { Method = shared.Method }, last)).Throws<InvalidDataException>();

        bool Covers(params NativeBinding[] rows)
        {
            var comparison = new MembershipComparison();
            foreach (NativeBinding row in rows)
            {
                comparison.Add(row);
            }
            return comparison.Covers(obligations);
        }
    }

    [Test, Property("Case", "membership-traits")]
    public async Task RepeatedLabelsCannotCollapseOrSubstituteAnOccurrenceAsync()
    {
        ConfiguredModule owner = Owner(new CatalogExample(), "alpha-unit");
        var binding = Row(owner, "Allowed", "alpha.login", "alpha.accept", "valid", "beta.accept", "gamma.accept");
        await Assert.That(binding.Secondary.Length).IsEqualTo(2);
        foreach (string value in new[] { "beta.accept", "alpha.accept", "x|y", "x.y\n", "a..b" })
        {
            await Assert.That(() => Row(owner, "Allowed", "alpha.login", "alpha.accept", "valid", "beta.accept", value))
                .Throws<InvalidDataException>();
        }
        JsonArray traits = Example()["tests"]![0]!["traits"]!.AsArray();
        foreach (var (key, value) in new[] { ("component", "alpha.login"), ("example", "other"), ("behavior", "alpha.deny"),
            ("Quarantine", "true"), ("other", "beta.deny") })
        {
            JsonObject document = Example();
            document["tests"]![0]!["traits"]!.AsArray().Add(new JsonObject { ["key"] = key, ["value"] = value });
            await Assert.That(() => Read(document)).Throws<InvalidDataException>();
        }
        for (int index = 0; index < traits.Count; index++)
        {
            JsonObject document = Example();
            document["tests"]![0]!["traits"]!.AsArray().RemoveAt(index);
            await Assert.That(() => Read(document)).Throws<InvalidDataException>();
        }
    }

    [Test, Property("Case", "membership-discovery")]
    public async Task DiscoveryRejectsUnstableUnknownAndRepeatedNativeRowsAsync()
    {
        JsonObject document = Example();
        NativeBinding binding = Read(document).Single().Binding;
        await Assert.That(binding.Method.Method).IsEqualTo("Allow");
        await Assert.That(binding.Observation.Occurrence.Value).IsEqualTo("valid");
        Action<JsonObject>[] damage =
        [
            row => row.Remove("uid"),
            row => row["uid"] = 1,
            row => row["type"] = null,
            row => row["type"]!["methodArity"] = long.MaxValue,
            row => row["type"]!["parameterTypeFullNames"] = false,
            row => row["traits"] = "invalid",
            row => row["traits"]![0] = null,
            row => row["location"] = new JsonObject { ["file"] = "code.cs" },
        ];
        foreach (var mutate in damage)
        {
            JsonObject malformed = Example();
            mutate(malformed["tests"]![0]!.AsObject());
            await Assert.That(() => Read(malformed)).Throws<InvalidDataException>();
        }
        await Assert.That(() => ReadBytes("""{"schemaVersion":1}"""u8.ToArray())).Throws<InvalidDataException>();
        var tests = document["tests"]!.AsArray();
        tests.Add(tests[0]!.DeepClone());
        await Assert.That(() => Read(document)).Throws<InvalidDataException>();
        document = Example();
        document["tests"]![0]!["type"]!["parameterTypeFullNames"] = new JsonArray("System.String");
        await Assert.That(() => Read(document)).Throws<InvalidDataException>();
        document = Example();
        document["tests"]![0]!["type"]!["assemblyFullName"] = "Other";
        await Assert.That(() => Read(document)).Throws<InvalidDataException>();
        document = Example();
        document["schemaVersion"] = 2;
        await Assert.That(() => Read(document)).Throws<InvalidDataException>();
        await Assert.That(() => ReadBytes("""{"schemaVersion":1,"tests":[],"tests":[]}"""u8.ToArray())).Throws<JsonException>();
        byte[] exact = new byte[32 * 1024 * 1024];
        Array.Fill(exact, (byte)' ');
        Encoding.UTF8.GetBytes(Example().ToJsonString(), exact);
        await Assert.That(ReadBytes(exact).Count).IsEqualTo(1);
        await Assert.That(() => ReadBytes(new byte[exact.Length + 1])).Throws<InvalidDataException>();
    }

    [Test, Property("Case", "membership-admission")]
    public async Task MissingComparisonAuthorityStartsNothingAsync()
    {
        var fixture = new InspectionExample();
        fixture.Approve("alpha-unit", "beta-unit");
        string reply = await fixture.RunAsync(3, "compare", "membership", "--format", "json");
        await Assert.That(ResultContract.Accepts(reply)).IsTrue();
        using JsonDocument document = JsonDocument.Parse(reply);
        await Assert.That(document.RootElement.GetProperty("operationsStarted").GetInt32()).IsEqualTo(0);
        await Assert.That(document.RootElement.GetProperty("outcome").GetString()).IsEqualTo("unavailable");
        await Assert.That(document.RootElement.GetProperty("complete").GetBoolean()).IsFalse();
        await Assert.That(document.RootElement.TryGetProperty("proposalDigest", out _)).IsFalse();
    }

    [Test, Property("Case", "membership-schema")]
    public async Task ProposalCannotPersistNativeIdsOrPromoteIncompleteComparisonAsync()
    {
        JsonSchema schema = JsonSchema.FromText(
            text: File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "schemas", "membership.schema.json")),
            options: new JsonSchema.Options(alwaysAssertFormat: true, allowFileSystemAndHttpResolution: false), refreshCache: true);
        string digest = new('a', 64);
        var membership = JsonNode.Parse($$"""
            {"schemaVersion":1,"repository":"sample","generation":"{{digest}}","producer":"native-tests",
             "claims":[{"configuration":"alpha-unit","kind":"capability","claim":"alpha.login","isDefault":false,"ambiguous":false,
             "omissions":[],"prerequisites":[],"members":[],"obligations":[{"scenario":"alpha.accept","outcome":"positive","project":"alpha","framework":"net11.0","profile":"unit","occurrence":"valid"}]}],
             "members":[{"project":"alpha","framework":"net11.0","profile":"unit","claim":"alpha.login","scenario":"alpha.accept",
             "occurrence":"valid","namespace":"Example","type":"Access","method":"Allow","secondary":false}]}
            """)!;
        await Assert.That(schema.Validate(json: membership.ToJsonString())).IsTrue();
        membership["members"]![0]!["uid"] = "temporary";
        await Assert.That(schema.Validate(json: membership.ToJsonString())).IsFalse();
        var answer = JsonNode.Parse($$"""
            {"schemaVersion":1,"purpose":"compare-membership","strength":"comparison-only","authority":"local",
             "complete":true,"settlement":"settled","operationsStarted":2,"elapsedMilliseconds":42,
             "outcome":"unchanged","run":"11111111111111111111111111111111","declarations":"{{digest}}","policy":"{{digest}}",
             "proposalDigest":"{{digest}}","added":0,"removed":0,"localMatches":true,"obligationsMatch":true,
             "reasons":[],"nextActions":["review-proposal"]}
            """)!;
        await Assert.That(ResultContract.Accepts(answer.ToJsonString())).IsTrue();
        foreach (string key in new[] { "proposalDigest", "obligationsMatch", "run", "localMatches" })
        {
            JsonObject missing = answer.DeepClone().AsObject();
            missing.Remove(key);
            await Assert.That(ResultContract.Accepts(missing.ToJsonString())).IsFalse();
        }
        answer["removed"] = 1;
        await Assert.That(ResultContract.Accepts(answer.ToJsonString())).IsFalse();
        answer["removed"] = 0;
        answer["strength"] = "verified";
        await Assert.That(ResultContract.Accepts(answer.ToJsonString())).IsFalse();
    }

    private static NativeBinding Row(ConfiguredModule module, string method, string claim, string scenario,
        string occurrence, params string[] secondary) =>
        NativeBinding.Bind(module: module, method: new MethodIdentity("Example", "Access", method), mapping: _mapping,
            traits: [new("component", claim), new("behavior", scenario), new("example", occurrence),
                .. secondary.Select(value => KeyValuePair.Create("also", value))]);

    private static ConfiguredModule Owner(CatalogExample fixture, string id) =>
        fixture.Rows.Single(row => row.Key.Value == id).Obligations.Single(edge => edge.Scenario.Id.EndsWith(".deny", StringComparison.Ordinal)).Module;

    private static JsonObject Example() => JsonNode.Parse("""
        {"schemaVersion":1,"tests":[{"uid":"opaque","displayName":"case","type":{"assemblyFullName":"Sample",
        "namespace":"Example","typeName":"Access","methodName":"Allow","methodArity":0,"returnTypeFullName":"System.Void",
        "parameterTypeFullNames":[]},"traits":[{"key":"component","value":"alpha.login"},
        {"key":"behavior","value":"alpha.accept"},{"key":"example","value":"valid"}]}]}
        """)!.AsObject();

    private static IReadOnlyList<DiscoveredOccurrence> Read(JsonObject document) => ReadBytes(Encoding.UTF8.GetBytes(document.ToJsonString()));

    private static IReadOnlyList<DiscoveredOccurrence> ReadBytes(byte[] bytes) =>
        DiscoveryReader.Read(bytes: bytes, owner: Owner(new CatalogExample(), "alpha-unit"), assembly: "Sample", mapping: _mapping);
}
