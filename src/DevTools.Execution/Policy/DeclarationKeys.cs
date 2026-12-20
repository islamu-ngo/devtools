using System.Text.Json;
using DevTools.Core.Catalog;

namespace DevTools.Execution.Policy;

internal sealed class DeclarationKeys(string repository)
{
    internal ResourceKey Resource(ResourceKind kind, string id) =>
        ResourceKey.TryCreate(repository: repository, kind: kind, id: id, key: out var key)
            ? key
            : throw new JsonException("Invalid resource identity.");

    internal ResourceKey? Optional(ResourceKind kind, string? id) =>
        id is null ? null : Resource(kind: kind, id: id);

    internal static ConfigurationKey Configuration(string id) =>
        ConfigurationKey.TryCreate(value: id, key: out var key)
            ? key
            : throw new JsonException("Invalid configuration identity.");

    internal static OwnerRole Owner(string id) =>
        OwnerRole.TryCreate(value: id, role: out var role)
            ? role
            : throw new JsonException("Invalid owner.");

    internal static OccurrenceKey Occurrence(string id) =>
        OccurrenceKey.TryCreate(value: id, key: out var key)
            ? key
            : throw new JsonException("Invalid occurrence.");
}
