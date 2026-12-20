using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Discovery;

internal sealed record DiscoveryReply(string Repository, string Generation, string Policy)
{
    internal static JsonElement Read(SdkObservation receipt, string purpose, int exit = 0)
    {
        if (receipt.ExitCode != exit || receipt.StandardError.Length != 0 ||
            Encoding.UTF8.GetByteCount(receipt.StandardOutput) is 0 or > 262144)
        {
            throw new InvalidDataException("Invalid discovery transport.");
        }
        using JsonDocument document = NativeJson.Parse(receipt.StandardOutput);
        JsonElement answer = document.RootElement;
        answer.RequireKnownSchema();
        if (answer.Text("purpose") != purpose || answer.Text("authority") != (purpose == "usage" ? "none" : "local") ||
            answer.Text("outcome") != (exit == 0 ? "success" : "refused") ||
            answer.GetProperty("operationsStarted").GetInt32() != 0 ||
            answer.GetProperty("reasons").ValueKind != JsonValueKind.Array ||
            answer.GetProperty("nextActions").ValueKind != JsonValueKind.Array ||
            answer.GetProperty("complete").GetBoolean() == answer.TryGetProperty("nextCursor", out _) ||
            (purpose is not ("list" or "describe") && !answer.GetProperty("complete").GetBoolean()))
        {
            throw new InvalidDataException("Discovery could not establish a safe decision.");
        }
        return answer.Clone();
    }

    internal static DiscoveryReply Bind(JsonElement answer) => new(
        Repository: answer.Text("repository"), Generation: Digest(answer.Text("generation")),
        Policy: Digest(answer.Text("policyGeneration")));

    internal JsonElement Require(SdkObservation receipt, string purpose, int exit = 0)
    {
        JsonElement answer = Read(receipt, purpose, exit);
        if (Bind(answer) != this)
        {
            throw new InvalidDataException("Mixed discovery generations.");
        }
        return answer;
    }

    internal static string Digest(string value) =>
        value.Length == 64 && value.All(char.IsAsciiHexDigitLower) ? value : throw new InvalidDataException("Invalid digest.");

    internal void Challenge(SdkObservation receipt)
    {
        string json = receipt.StandardOutput.TrimEnd();
        Reject(json[..^1]);
        Reject(json + json);
        Reject("{\"complete\":true," + json[1..]);
        Mutate(root => root["complete"] = false);
        Mutate(root => root["nextCursor"] = "unconsumed");
        Mutate(root => root["schemaVersion"] = 2);
        Mutate(root => root.Remove("nextActions"));
        Mutate(root => root["operationsStarted"] = 1);
        Mutate(root => root["generation"] = new string(Generation[0] == '0' ? '1' : '0', 64));
        Reject(json, exit: 2);

        void Mutate(Action<JsonObject> change)
        {
            JsonObject root = JsonNode.Parse(json)?.AsObject() ?? throw new InvalidDataException();
            change(root);
            Reject(root.ToJsonString());
        }

        void Reject(string content, int exit = 0)
        {
            try
            {
                Require(receipt with { StandardOutput = content, ExitCode = exit }, purpose: "list");
            }
            catch (Exception error) when (error is JsonException or InvalidDataException or KeyNotFoundException)
            {
                return;
            }
            throw new InvalidDataException("An unsafe discovery control was accepted.");
        }
    }
}
