using System.Text.Json.Serialization;

namespace DevTools.Conformance.Repository;

/// <summary>Wire names double as the MSBuild query; no second property inventory.</summary>
internal sealed record BuildProperties
{
    public required Version NETCoreSdkVersion { get; init; }
    public required string TargetFramework { get; init; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public required int LangVersion { get; init; }
    public required string AssemblyName { get; init; }
    public required string OutputType { get; init; }
    public required string TargetPath { get; init; }
    public required string Version { get; init; }
    public required bool? IsAotCompatible { get; init; }
    public required bool? IsTrimmable { get; init; }
    public required bool? EnableAotAnalyzer { get; init; }
    public required bool? EnableTrimAnalyzer { get; init; }
    public required bool? EnableSingleFileAnalyzer { get; init; }
    public required string DirectoryBuildPropsPath { get; init; }
    public required string Nullable { get; init; }
    public required string AnalysisLevel { get; init; }
    public required string NuGetAuditLevel { get; init; }
    public required string NuGetAuditMode { get; init; }
    public required bool IsPackable { get; init; }
    public required bool Deterministic { get; init; }
    public required bool TreatWarningsAsErrors { get; init; }
    public required bool EnforceCodeStyleInBuild { get; init; }
    public required bool EnableNETAnalyzers { get; init; }
    public required bool? RunAnalyzers { get; init; }
    public required bool? RunAnalyzersDuringBuild { get; init; }
    public required string WarningsNotAsErrors { get; init; }
    public required bool ContinuousIntegrationBuild { get; init; }
    public required bool ManagePackageVersionsCentrally { get; init; }
    public required bool CentralPackageTransitivePinningEnabled { get; init; }
    public required bool CentralPackageVersionOverrideEnabled { get; init; }
    public required bool RestorePackagesWithLockFile { get; init; }
    public required bool RestoreLockedMode { get; init; }
    public required bool NuGetAudit { get; init; }
    public required bool BuildInParallel { get; init; }
    public required bool UseSharedCompilation { get; init; }
    [JsonPropertyName("DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER")]
    public required string AvoidBuildServer { get; init; }
    [JsonPropertyName("DOTNET_CLI_USE_MSBUILD_SERVER")]
    public required string UseBuildServer { get; init; }
    [JsonPropertyName("MSBUILDDISABLENODEREUSE")]
    public required string DisableNodeReuse { get; init; }
    [JsonPropertyName("DOTNET_CLI_TELEMETRY_OPTOUT")]
    public required string TelemetryOptOut { get; init; }
    [JsonPropertyName(TelemetryCanary)]
    public required string TelemetryEndpoint { get; init; }

    internal const string TelemetryCanary = "OTEL_EXPORTER_OTLP_ENDPOINT";
}
