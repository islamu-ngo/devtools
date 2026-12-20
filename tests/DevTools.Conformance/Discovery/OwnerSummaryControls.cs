using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Discovery;

internal static class OwnerSummaryControls
{
    internal static void Verify(JsonElement aggregate)
    {
        JsonElement owners = aggregate.GetProperty("owners");
        if (owners.GetArrayLength() != 2)
        {
            throw new InvalidDataException("Owner controls require the two independent configured modules.");
        }
        int first = owners[0].GetProperty("required").GetInt32();
        int second = owners[1].GetProperty("required").GetInt32();
        if (first == second)
        {
            throw new InvalidDataException("Owner controls require unequal counts for the same-total substitution.");
        }

        Reject(document => document.Remove("owners"));
        Reject(document => document["owners"] = new JsonArray());
        Reject(document => document["owners"]!.AsArray().RemoveAt(0));
        Reject(document => document["owners"]![1] = document["owners"]![0]!.DeepClone());
        Reject(document => document["owners"]![0]!.AsObject().Remove("required"));
        Reject(document => document["owners"]![0]!["required"] = first + 1);
        Reject(document => document["requiredObservations"] = aggregate.GetProperty("edges").GetArrayLength());
        Reject(document =>
        {
            document["owners"]![0]!["required"] = second;
            document["owners"]![1]!["required"] = first;
        });
        foreach (string field in new[] { "project", "profile", "framework", "provider", "runtime" })
        {
            Reject(document => document["owners"]![0]![field] = "different-axis");
        }

        void Reject(Action<JsonObject> mutate)
        {
            JsonObject document = JsonNode.Parse(aggregate.GetRawText())?.AsObject() ?? throw new InvalidDataException();
            mutate(document);
            using JsonDocument changed = NativeJson.Parse(document.ToJsonString());
            if (OwnerSummary.Matches(changed.RootElement))
            {
                throw new InvalidDataException("A corrupted owner summary was accepted.");
            }
        }
    }
}
