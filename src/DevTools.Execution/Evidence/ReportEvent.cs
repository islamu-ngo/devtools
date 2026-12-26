using System.Text.Json;

namespace DevTools.Execution.Evidence;

internal sealed record ReportEvent(string Name, double TimestampMs)
{
    public JsonElement Tags { get; init; }
}
