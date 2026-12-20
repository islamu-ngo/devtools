using System.Text.Json.Serialization;

namespace DevTools.Tests.Catalog;

[JsonSourceGenerationOptions(
    MaxDepth = 32,
    AllowDuplicateProperties = false,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(SelectionCorpus))]
internal sealed partial class CorpusJsonContext : JsonSerializerContext;
