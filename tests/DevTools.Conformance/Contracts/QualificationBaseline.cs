using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Conformance.Workflow;
using DevTools.Conformance.Shells;

namespace DevTools.Conformance.Contracts;

internal sealed record QualificationBaseline
{
    public required Version SdkVersion { get; init; }
    public required Version RuntimeVersion { get; init; }
    public required ImmutableDictionary<ShellEngine, Version> ShellVersions { get; init; }
    public required int LanguageVersion { get; init; }
    public required int LockVersion { get; init; }
    public required string CoreProject { get; init; }
    public required string ExecutionProject { get; init; }
    public required ImmutableDictionary<string, Version> ExecutionPackages { get; init; }
    public required string ChildProject { get; init; }
    public required string CliProject { get; init; }
    public required ImmutableDictionary<string, Version> CliPackages { get; init; }
    public required string TestProject { get; init; }
    public required Version LinkerVersion { get; init; }
    public required ImmutableArray<CaseGroup> CaseGroups { get; init; }
    public required ImmutableArray<string> BlockedPackages { get; init; }
    public required ImmutableDictionary<string, Version> FixturePackages { get; init; }
    public required ImmutableArray<string> FixtureModules { get; init; }
    public required ImmutableArray<string> TestReferences { get; init; }
    public required string SchemaValidator { get; init; }
    public required ImmutableDictionary<string, Version> SchemaPackages { get; init; }
    public required TestSource TestSource { get; init; }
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

        if (baseline.CliPackages.Count == 0 || baseline.ExecutionPackages.Count == 0 ||
            baseline.ExecutionPackages.Keys.Intersect(baseline.CliPackages.Keys.Concat(baseline.FixturePackages.Keys)
                .Concat(baseline.SchemaPackages.Keys), StringComparer.OrdinalIgnoreCase).Any() ||
            baseline.CliPackages.Keys.Intersect(baseline.FixturePackages.Keys, StringComparer.OrdinalIgnoreCase).Any() ||
            string.IsNullOrWhiteSpace(baseline.SchemaValidator) || !baseline.SchemaPackages.ContainsKey(baseline.SchemaValidator) ||
            baseline.SchemaPackages.Keys.Intersect(baseline.FixturePackages.Keys, StringComparer.OrdinalIgnoreCase).Any() ||
            baseline.TestReferences.IsDefaultOrEmpty ||
            baseline.TestReferences.Distinct(StringComparer.OrdinalIgnoreCase).Count() != baseline.TestReferences.Length ||
            baseline.TestReferences.Any(name => !baseline.FixturePackages.ContainsKey(name)) ||
            baseline.FixtureModules.IsDefaultOrEmpty ||
            baseline.FixtureModules.Append(baseline.ChildProject).Append(baseline.CoreProject).Append(baseline.ExecutionProject)
                .Append(baseline.CliProject).Append(baseline.TestProject).Any(name =>
                string.IsNullOrWhiteSpace(name) || !name.StartsWith("DevTools.", StringComparison.Ordinal) ||
                name.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '.')))
        {
            throw new InvalidDataException("Invalid reviewed project name.");
        }

        ShellInventory.Validate(baseline.ShellVersions);
        baseline.Workflow.Validate();
        return baseline;
    }
}
