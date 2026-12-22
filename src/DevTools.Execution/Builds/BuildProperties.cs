using System.Text.Json.Serialization;

namespace DevTools.Execution.Builds;

/// <summary>Exact post-target MSBuild wire names. The query is derived from these properties.</summary>
internal sealed record BuildProperties
{
    [JsonPropertyName("TargetPath")] public required string TargetPath { get; init; }
    [JsonPropertyName("TargetFramework")] public required string TargetFramework { get; init; }
    [JsonPropertyName("TargetFrameworkMoniker")] public required string TargetFrameworkMoniker { get; init; }
    [JsonPropertyName("RuntimeIdentifier")] public required string RuntimeIdentifier { get; init; }
    [JsonPropertyName("OutputType")] public required string OutputType { get; init; }
    [JsonPropertyName("OutDir")] public required string OutDir { get; init; }
    [JsonPropertyName("BaseIntermediateOutputPath")] public required string BaseIntermediateOutputPath { get; init; }
    [JsonPropertyName("IntermediateOutputPath")] public required string IntermediateOutputPath { get; init; }
    [JsonPropertyName("UseArtifactsOutput")] public required string UseArtifactsOutput { get; init; }
    [JsonPropertyName("ArtifactsPath")] public required string ArtifactsPath { get; init; }
    [JsonPropertyName("RestoreLockedMode")] public required string RestoreLockedMode { get; init; }
    [JsonPropertyName("MSBuildProjectFullPath")] public required string ProjectPath { get; init; }
    [JsonPropertyName("NETCoreSdkVersion")] public required string SdkVersion { get; init; }
    [JsonPropertyName("MSBuildStartupDirectory")] public required string WorkingDirectory { get; init; }
    [JsonPropertyName("DirectoryBuildPropsPath")] public required string BuildProps { get; init; }
    [JsonPropertyName("DirectoryBuildTargetsPath")] public required string BuildTargets { get; init; }
    [JsonPropertyName("DirectoryPackagesPropsPath")] public required string CentralVersions { get; init; }
    [JsonPropertyName("NuGetLockFilePath")] public required string LockFile { get; init; }
    [JsonPropertyName("RestoreConfigFile")] public required string RestoreConfig { get; init; }
    [JsonPropertyName("Configuration")] public required string Configuration { get; init; }
    [JsonPropertyName("ProjectAssetsFile")] public required string Assets { get; init; }
}
