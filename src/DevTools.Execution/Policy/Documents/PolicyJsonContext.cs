using System.Text.Json.Serialization;

namespace DevTools.Execution.Policy.Documents;

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Metadata,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    AllowDuplicateProperties = false,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    MaxDepth = 32)]
[JsonSerializable(typeof(RepositoryDocument))]
[JsonSerializable(typeof(Membership.MembershipDocument))]
[JsonSerializable(typeof(RequirementsDocument))]
[JsonSerializable(typeof(ApprovalDocument))]
[JsonSerializable(typeof(LocalHostDocument))]
internal sealed partial class PolicyJsonContext : JsonSerializerContext;
