using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevTools.Execution.Builds;

// Item metadata is open-ended. Only the seven requested collections are permitted.
internal sealed record BuildItems(
    [property: JsonPropertyName("Compile")] JsonElement[] Compile,
    [property: JsonPropertyName("None")] JsonElement[] None,
    [property: JsonPropertyName("Content")] JsonElement[] Content,
    [property: JsonPropertyName("ProjectReference")] JsonElement[] ProjectReference,
    [property: JsonPropertyName("ReferenceCopyLocalPaths")] JsonElement[] ReferenceCopyLocalPaths,
    [property: JsonPropertyName("PackageReference")] JsonElement[] PackageReference,
    [property: JsonPropertyName("EmbeddedResource")] JsonElement[] EmbeddedResource);
