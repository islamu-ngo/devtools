using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Builds;

/// <summary>Bind the public build reply to one sealed operation and its independently observed bytes.</summary>
internal sealed class BuildEvidence
{
    private readonly JsonElement _answer;
    private readonly JsonElement _receipt;
    private readonly RuntimeDigest _runtime;

    private BuildEvidence(JsonElement answer, JsonElement receipt, RuntimeDigest runtime)
    {
        _answer = answer;
        _receipt = receipt;
        _runtime = runtime;
    }

    internal static BuildEvidence Reconcile(string run, JsonElement answer, RuntimeDigest runtime)
    {
        string key = answer.Text("run");
        using JsonDocument seal = NativeJson.Read(new FileInfo(Path.Combine(run, "seal.json")));
        RequireIdentity(seal.RootElement);
        JsonElement intent = ReadRecord("intent");
        JsonElement build = intent.GetProperty("build");
        _ = ReadRecord("launch");
        JsonElement receipt = ReadRecord("receipt");
        if (intent.Text("selection") != answer.Text("selectionRef") ||
            build.Text("framework") != answer.Text("framework") || build.Text("consumerSdk") != answer.Text("sdk") ||
            build.Text("solution") != answer.Text("solution") || build.Text("project") != "Selected/Shared.csproj")
        {
            throw new InvalidDataException("Sealed build intent differs from the selected build.");
        }
        if (receipt.Text("completion") != "BuildInspected" || receipt.Text("outcome") != "Passed" ||
            receipt.GetProperty("exitCode").GetInt32() != 0 || receipt.GetProperty("signal").ValueKind != JsonValueKind.Null ||
            !receipt.GetProperty("stdoutClosed").GetBoolean() || !receipt.GetProperty("stderrClosed").GetBoolean() ||
            !receipt.GetProperty("contained").GetBoolean() || receipt.GetProperty("acceptedReply").GetBoolean() ||
            receipt.GetProperty("failedReply").GetBoolean())
        {
            throw new InvalidDataException("Incomplete native build receipt.");
        }
        var evidence = new BuildEvidence(answer: answer, receipt: receipt, runtime: runtime);
        if (!evidence.Matches(answer: answer, receipt: receipt))
        {
            throw new InvalidDataException("Public or sealed build digest differs from the runtime files.");
        }
        return evidence;

        JsonElement ReadRecord(string name)
        {
            using JsonDocument record = NativeJson.ReadSealed(file: new FileInfo(Path.Combine(run, name + ".json")),
                expectedDigest: seal.RootElement.Text(name));
            RequireIdentity(record.RootElement);
            return record.RootElement.Clone();
        }

        void RequireIdentity(JsonElement record)
        {
            record.RequireKnownSchema();
            if (record.Text("run") != key)
            {
                throw new InvalidDataException("Build records belong to different runs.");
            }
        }
    }

    internal void RequireRejections(BuildEvidence otherFramework)
    {
        string observed = _runtime.Hex;
        string crossed = otherFramework._runtime.Hex;
        if (observed == crossed)
        {
            throw new InvalidDataException("The selected builds did not yield distinct runtime observations.");
        }

        // Challenge the comparison after seal verification. A damaged seal cannot satisfy a digest control.
        string substituted = (observed[0] == '0' ? "1" : "0") + observed[1..];
        foreach (string? replacement in new[] { null, substituted, crossed })
        {
            JsonElement answer = Change(_answer, property: "outputDigest", replacement: replacement);
            JsonElement receipt = Change(_receipt, property: "outputBinding", replacement: replacement);
            if (Matches(answer: answer, receipt: _receipt) || Matches(answer: _answer, receipt: receipt) ||
                Matches(answer: answer, receipt: receipt))
            {
                throw new InvalidDataException("Missing, substituted or crossed build digest accepted.");
            }
        }
    }

    private static JsonElement Change(JsonElement original, string property, string? replacement)
    {
        JsonObject copy = JsonNode.Parse(original.GetRawText())!.AsObject();
        if (replacement is null)
        {
            copy.Remove(property);
        }
        else
        {
            copy[property] = replacement;
        }
        using JsonDocument changed = NativeJson.Parse(copy.ToJsonString());
        return changed.RootElement.Clone();
    }

    private bool Matches(JsonElement answer, JsonElement receipt) =>
        answer.TryGetProperty("outputDigest", out JsonElement projection) && projection.ValueEquals(_runtime.Hex) &&
        receipt.TryGetProperty("outputBinding", out JsonElement binding) && binding.ValueEquals(_runtime.Hex);
}
