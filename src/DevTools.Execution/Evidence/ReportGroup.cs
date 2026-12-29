using System.Text.Json;

namespace DevTools.Execution.Evidence;

internal sealed record ReportGroup(string Namespace, string ClassName, JsonElement[] Tests)
{
    public JsonElement Summary { get; init; }
}
