using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace DevTools.Execution.Policy;

internal static class PolicyDocument
{
    internal const int MaximumBytes = 1_048_576;
    private static readonly JsonDocumentOptions _strict = new() { AllowDuplicateProperties = false, MaxDepth = 32 };

    internal static T Read<T>(ReadOnlyMemory<byte> bytes, JsonTypeInfo<T> contract) where T : class
    {
        if (bytes.Length is 0 or > MaximumBytes)
        {
            throw new JsonException("Invalid declaration size.");
        }

        using JsonDocument document = JsonDocument.Parse(utf8Json: bytes, options: _strict);
        // Optional fields may be absent, never explicitly null. This includes collection elements.
        CheckShape(document.RootElement);
        return document.RootElement.Deserialize(contract) ?? throw new JsonException("Empty declaration.");
    }

    private static void CheckShape(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Null:
                throw new JsonException("Null values are not declarations.");
            case JsonValueKind.Array:
                if (element.GetArrayLength() > Core.Catalog.ResourceCatalog.MaximumEntries)
                {
                    throw new JsonException("Too many entries.");
                }

                foreach (JsonElement child in element.EnumerateArray())
                {
                    CheckShape(child);
                }
                break;
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    CheckShape(property.Value);
                }
                break;
        }
    }
}
