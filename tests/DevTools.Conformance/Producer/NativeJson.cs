using System.Text.Json;

namespace DevTools.Conformance.Producer;

internal static class NativeJson
{
    private static readonly JsonDocumentOptions _strict = new() { AllowDuplicateProperties = false, MaxDepth = 32 };

    internal static JsonDocument Parse(string content) => JsonDocument.Parse(json: content, options: _strict);

    internal static JsonDocument Read(FileInfo file)
    {
        const int MaximumSize = 4 * 1024 * 1024;
        if (file.LinkTarget is not null || file.Length is <= 0 or > MaximumSize)
        {
            throw new InvalidDataException("Missing, redirected or oversized native evidence.");
        }

        using FileStream stream = file.OpenRead();
        return JsonDocument.Parse(utf8Json: stream, options: _strict);
    }

    internal static string Text(this JsonElement element, string property)
    {
        string? value = element.GetProperty(property).GetString();
        return !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidDataException($"Missing native {property}.");
    }

    internal static void RequireKnownSchema(this JsonElement root)
    {
        if (root.GetProperty("schemaVersion").GetInt32() != 1)
        {
            throw new InvalidDataException("Unknown native document version.");
        }
    }
}
