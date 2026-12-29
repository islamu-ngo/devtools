using System.Text.Json;

namespace DevTools.Execution.Evidence;

internal sealed record ProducerReport(int SchemaVersion, string AssemblyName, string TunitVersion, string RuntimeVersion,
    string PublicationGeneration, string Timestamp, string MachineName, string OperatingSystem,
    JsonElement[] Groups, JsonElement[] Spans)
{
    public JsonElement Summary { get; init; }
    public JsonElement TotalDurationMs { get; init; }

    internal static bool ValidDuration(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double ms) && double.IsFinite(ms) && ms >= 0;
}
