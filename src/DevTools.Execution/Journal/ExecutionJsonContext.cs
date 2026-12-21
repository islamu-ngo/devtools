using System.Text.Json.Serialization;

namespace DevTools.Execution.Journal;

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    AllowDuplicateProperties = false,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    MaxDepth = 32)]
[JsonSerializable(typeof(AuditIntent))]
[JsonSerializable(typeof(LaunchReceipt))]
[JsonSerializable(typeof(AuditReceipt))]
[JsonSerializable(typeof(AuditSeal))]
internal sealed partial class ExecutionJsonContext : JsonSerializerContext;
