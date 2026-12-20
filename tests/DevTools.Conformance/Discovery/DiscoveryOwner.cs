using System.Text.Json;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Discovery;

/// <summary>Wire identity of a test application under one configuration, independent of the product model.</summary>
internal readonly record struct DiscoveryOwner(string Project, string Framework, string Profile, string? Provider, string? Runtime)
{
    internal static DiscoveryOwner FromEdge(JsonElement edge) => Read(edge, edge.Text("owner"));

    internal static DiscoveryOwner FromSummary(JsonElement row) => Read(row, row.Text("project"));

    private static DiscoveryOwner Read(JsonElement row, string project) => new(
        Project: project,
        Framework: row.Text("framework"),
        Profile: row.Text("profile"),
        Provider: row.TryGetProperty("provider", out _) ? row.Text("provider") : null,
        Runtime: row.TryGetProperty("runtime", out _) ? row.Text("runtime") : null);
}
