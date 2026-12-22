using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTools.Execution.Builds;

internal sealed record BuildEvaluation(
    [property: JsonPropertyName("Properties")] BuildProperties Properties,
    [property: JsonPropertyName("Items")] BuildItems Items,
    [property: JsonPropertyName("TargetResults")] JsonElement TargetResults);
