using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Conformance.Workflow;

namespace DevTools.Conformance.Contracts;

internal sealed record QualificationBaseline
{
    public required Version SdkVersion { get; init; }
    public required Version RuntimeVersion { get; init; }
    public required int LanguageVersion { get; init; }
    public required int LockVersion { get; init; }
    public required ImmutableArray<string> BlockedPackages { get; init; }
    public required ImmutableDictionary<string, Version> FixturePackages { get; init; }
    public required ImmutableArray<string> FixtureModules { get; init; }
    public required WorkflowExpectation Workflow { get; init; }

    internal string TargetFramework => FormattableString.Invariant($"net{RuntimeVersion.Major}.{RuntimeVersion.Minor}");

    internal static QualificationBaseline Load(string path)
    {
        using FileStream stream = File.OpenRead(path);
        QualificationBaseline baseline = JsonSerializer.Deserialize(
            utf8Json: stream, jsonTypeInfo: ConformanceJsonContext.Default.QualificationBaseline)
            ?? throw new InvalidDataException("Missing qualification baseline.");
        if (baseline.BlockedPackages.IsDefaultOrEmpty ||
            baseline.BlockedPackages.Any(string.IsNullOrWhiteSpace) ||
            baseline.BlockedPackages.Distinct(StringComparer.OrdinalIgnoreCase).Count() != baseline.BlockedPackages.Length)
        {
            throw new InvalidDataException("Package exclusions must be explicit and unique.");
        }

        baseline.Workflow.Validate();
        return baseline;
    }
}
