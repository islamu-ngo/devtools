using System.Text.Json;

namespace DevTools.Execution.Membership;

internal sealed record DiscoveryDocument(int SchemaVersion, JsonElement[] Tests);
