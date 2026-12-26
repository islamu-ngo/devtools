using System.Text.Json.Serialization;
using DevTools.Execution.Builds;
using DevTools.Execution.Evidence;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Journal;

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    AllowDuplicateProperties = false,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    MaxDepth = 32)]
[JsonSerializable(typeof(BuildProperties))]
[JsonSerializable(typeof(DiscoveryDocument))]
[JsonSerializable(typeof(ProducerReport))]
[JsonSerializable(typeof(MembershipDelta))]
[JsonSerializable(typeof(BuildEvaluation))]
[JsonSerializable(typeof(RunIntent))]
[JsonSerializable(typeof(LaunchReceipt))]
[JsonSerializable(typeof(RunReceipt))]
[JsonSerializable(typeof(RunSeal))]
internal sealed partial class ExecutionJsonContext : JsonSerializerContext;
