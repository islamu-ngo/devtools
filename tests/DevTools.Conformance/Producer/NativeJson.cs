using System.Security.Cryptography;
using System.Text.Json;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Producer;

internal static class NativeJson
{
    private static readonly JsonDocumentOptions _strict = new() { AllowDuplicateProperties = false, MaxDepth = 32 };

    internal static JsonDocument Parse(string content) => JsonDocument.Parse(json: content, options: _strict);

    internal static JsonDocument Read(FileInfo file)
    {
        using FileStream stream = Open(file);
        return JsonDocument.Parse(utf8Json: stream, options: _strict);
    }

    internal static JsonDocument ReadDiscovery(FileInfo file)
    {
        using FileStream stream = Open(file, DiscoveryOutput.MaximumBytes);
        return JsonDocument.Parse(utf8Json: stream, options: _strict);
    }

    internal static JsonDocument ReadSealed(FileInfo file, string expectedDigest)
    {
        using FileStream stream = Open(file);
        byte[] bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1 || Convert.ToHexStringLower(SHA256.HashData(bytes)) != expectedDigest)
        {
            throw new InvalidDataException("Native record does not match its seal.");
        }
        return JsonDocument.Parse(utf8Json: bytes, options: _strict);
    }

    private static FileStream Open(FileInfo file, int maximumBytes = 4 * 1024 * 1024)
    {
        if (file.LinkTarget is not null || file.Length <= 0 || file.Length > maximumBytes)
        {
            throw new InvalidDataException("Missing, redirected or oversized native evidence.");
        }

        return file.OpenRead();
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
