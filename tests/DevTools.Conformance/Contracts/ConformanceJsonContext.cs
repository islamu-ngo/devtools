using System.Text.Json.Serialization;
using DevTools.Conformance.Producer.Expectations;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Contracts;

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    UseStringEnumConverter = true,
    AllowDuplicateProperties = false,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    MaxDepth = 32)]
[JsonSerializable(typeof(QualificationBaseline))]
[JsonSerializable(typeof(BuildProperties))]
[JsonSerializable(typeof(ExpectedHistories))]
internal sealed partial class ConformanceJsonContext : JsonSerializerContext;
