using System.Collections.Immutable;
using System.Text.Json;

namespace DevTools.Conformance.Producer;

internal sealed record DiscoveredCase
{
    internal required NativeUid Uid { get; init; }
    internal required string Namespace { get; init; }
    internal required string ClassName { get; init; }
    internal required string Method { get; init; }
    internal required string Display { get; init; }
    internal required ImmutableArray<Trait> Traits { get; init; }
    internal required bool Parameterized { get; init; }

    internal static ImmutableArray<DiscoveredCase> Read(string content, string assembly)
    {
        using JsonDocument document = NativeJson.Parse(content);
        document.RootElement.RequireKnownSchema();
        var rows = ImmutableArray.CreateBuilder<DiscoveredCase>();
        var identities = new HashSet<NativeUid>();
        foreach (JsonElement row in document.RootElement.GetProperty("tests").EnumerateArray())
        {
            JsonElement type = row.GetProperty("type");
            var uid = new NativeUid(row.Text("uid"));
            if (!identities.Add(uid) || type.Text("assemblyFullName") != assembly)
            {
                throw new InvalidDataException("Repeated UID or wrong discovery owner.");
            }

            rows.Add(new DiscoveredCase
            {
                Uid = uid,
                Namespace = type.Text("namespace"),
                Method = type.Text("methodName"),
                ClassName = type.Text("typeName"),
                Display = row.Text("displayName"),
                Traits = Trait.Read(row.GetProperty("traits")),
                Parameterized = type.GetProperty("parameterTypeFullNames").GetArrayLength() > 0,
            });
        }

        return rows.ToImmutable();
    }
}
