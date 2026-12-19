using System.Text.Json.Serialization;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Contracts;

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    AllowDuplicateProperties = false,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    MaxDepth = 32)]
[JsonSerializable(typeof(QualificationBaseline))]
[JsonSerializable(typeof(BuildProperties))]
internal sealed partial class ConformanceJsonContext : JsonSerializerContext;
