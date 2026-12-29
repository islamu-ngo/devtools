using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Membership;
using DevTools.Core.Policy;

namespace DevTools.Execution.Membership;

public static class DiscoveryReader
{
    public const int MaximumBytes = 32 * 1024 * 1024;

    public static IReadOnlyList<DiscoveredOccurrence> Read(ReadOnlyMemory<byte> bytes, ConfiguredModule owner,
        string assembly, TraitMapping mapping)
    {
        if (bytes.Length is 0 or > MaximumBytes)
        {
            throw new InvalidDataException("Invalid discovery size.");
        }
        using JsonDocument document = JsonDocument.Parse(bytes,
            new JsonDocumentOptions { MaxDepth = 32, AllowDuplicateProperties = false });
        JsonElement root = document.RootElement;
        RequireFields(root, "schemaVersion", "tests");
        JsonElement tests = Required(root, "tests", JsonValueKind.Array);
        if (tests.GetArrayLength() is 0 or > ResourceCatalog.MaximumEntries || Integer(root, "schemaVersion") != 1)
        {
            throw new InvalidDataException("Unknown or empty discovery.");
        }
        var result = new List<DiscoveredOccurrence>(tests.GetArrayLength());
        var identities = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement row in tests.EnumerateArray())
        {
            RequireFields(row, "uid", "displayName", "type", "traits", "location");
            string uid = Text(row, "uid");
            string display = Text(row, "displayName");
            if (row.TryGetProperty("location", out JsonElement location))
            {
                RequireFields(location, "file", "lineStart", "lineEnd");
                _ = Text(location, "file");
                int first = Integer(location, "lineStart");
                if (first < 1 || Integer(location, "lineEnd") < first)
                {
                    throw new InvalidDataException("Invalid discovery location.");
                }
            }
            JsonElement type = Required(row, "type", JsonValueKind.Object);
            RequireFields(type, "assemblyFullName", "namespace", "typeName", "methodName", "methodArity",
                "returnTypeFullName", "parameterTypeFullNames");
            if (!identities.Add(uid) || uid.Length > 1024 || uid.Any(char.IsControl) ||
                Text(type, "returnTypeFullName") is not ("System.Void" or "System.Threading.Tasks.Task" or "System.Threading.Tasks.ValueTask") ||
                Text(type, "assemblyFullName") != assembly || Integer(type, "methodArity") != 0 ||
                Required(type, "parameterTypeFullNames", JsonValueKind.Array).GetArrayLength() != 0)
            {
                throw new InvalidDataException("Wrong module, duplicate UID or unstable discovery row.");
            }
            var method = new MethodIdentity(Namespace: Text(type, "namespace"), Type: Text(type, "typeName"),
                Method: Text(type, "methodName"));
            NativeBinding binding = NativeBinding.Bind(module: owner, method: method, mapping: mapping,
                traits: Required(row, "traits", JsonValueKind.Array).EnumerateArray().Select(Trait));
            result.Add(new DiscoveredOccurrence(Uid: uid, Display: display, Binding: binding));
        }
        return result;
    }

    private static KeyValuePair<string, string> Trait(JsonElement pair)
    {
        RequireFields(pair, "key", "value");
        return KeyValuePair.Create(Text(pair, "key"), Text(pair, "value"));
    }

    private static void RequireFields(JsonElement element, params ReadOnlySpan<string> allowed)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("Expected a discovery object.");
        }
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
            {
                throw new InvalidDataException("Unexpected discovery field.");
            }
        }
    }

    private static JsonElement Required(JsonElement element, string key, JsonValueKind kind) =>
        element.TryGetProperty(key, out var value) && value.ValueKind == kind
            ? value : throw new InvalidDataException("Missing or mistyped native field.");

    private static int Integer(JsonElement element, string key) =>
        Required(element, key, JsonValueKind.Number).TryGetInt32(out int value)
            ? value : throw new InvalidDataException("Invalid native integer.");

    private static string Text(JsonElement element, string key) =>
        Required(element, key, JsonValueKind.String).GetString() is { Length: > 0 } value
            ? value : throw new InvalidDataException("Missing native metadata.");
}
