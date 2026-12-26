using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Journal;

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
        if (document.RootElement.GetProperty("tests").GetArrayLength() is 0 or > ResourceCatalog.MaximumEntries ||
            document.RootElement.Deserialize(ExecutionJsonContext.Default.DiscoveryDocument) is not { SchemaVersion: 1 } discovery)
        {
            throw new InvalidDataException("Unknown or empty discovery.");
        }
        var result = new List<DiscoveredOccurrence>(discovery.Tests.Length);
        var identities = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement row in discovery.Tests)
        {
            RequireFields(row, "uid", "displayName", "type", "traits", "location");
            string uid = Text(row, "uid");
            string display = Text(row, "displayName");
            if (row.TryGetProperty("location", out JsonElement location))
            {
                RequireFields(location, "file", "lineStart", "lineEnd");
                _ = Text(location, "file");
                int first = location.GetProperty("lineStart").GetInt32();
                if (first < 1 || location.GetProperty("lineEnd").GetInt32() < first)
                {
                    throw new InvalidDataException("Invalid discovery location.");
                }
            }
            JsonElement type = row.GetProperty("type");
            RequireFields(type, "assemblyFullName", "namespace", "typeName", "methodName", "methodArity",
                "returnTypeFullName", "parameterTypeFullNames");
            if (!identities.Add(uid) || uid.Length > 1024 || uid.Any(char.IsControl) ||
                Text(type, "returnTypeFullName") is not ("System.Void" or "System.Threading.Tasks.Task" or "System.Threading.Tasks.ValueTask") ||
                Text(type, "assemblyFullName") != assembly || type.GetProperty("methodArity").GetInt32() != 0 ||
                type.GetProperty("parameterTypeFullNames").GetArrayLength() != 0)
            {
                throw new InvalidDataException("Wrong module, duplicate UID or unstable discovery row.");
            }
            var method = new MethodIdentity(Namespace: Text(type, "namespace"), Type: Text(type, "typeName"),
                Method: Text(type, "methodName"));
            NativeBinding binding = NativeBinding.Bind(module: owner, method: method, mapping: mapping,
                traits: row.GetProperty("traits").EnumerateArray().Select(Trait));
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
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
            {
                throw new InvalidDataException("Unexpected discovery field.");
            }
        }
    }

    private static string Text(JsonElement element, string key) =>
        element.GetProperty(key).GetString() is { Length: > 0 } value
            ? value : throw new InvalidDataException("Missing native metadata.");
}
