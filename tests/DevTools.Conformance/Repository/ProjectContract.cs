using System.Collections.Immutable;
using DevTools.Conformance.Contracts;

namespace DevTools.Conformance.Repository;

/// <summary>The exact reviewed direct project edges for one solution root.</summary>
internal sealed record ProjectContract(FileInfo File, ProjectRole Role)
{
    internal ImmutableArray<FileInfo> References { get; init; } = [];
    internal FileInfo? BuildOnly { get; init; }
    internal bool IsLibrary => Role is ProjectRole.Core or ProjectRole.Execution;
    internal bool IsProduct => IsLibrary || Role == ProjectRole.Cli;
    internal string Name => Path.GetFileNameWithoutExtension(File.Name);
    internal DirectoryInfo Directory => File.Directory ?? throw new InvalidDataException("Missing project directory.");
    internal bool IsTestApplication => Role is ProjectRole.Tests or ProjectRole.Fixture;

    internal ImmutableDictionary<string, Version> RuntimePackages(QualificationBaseline baseline) => Role switch
    {
        ProjectRole.Execution => baseline.ExecutionPackages,
        ProjectRole.Cli => baseline.CliPackages.AddRange(baseline.ExecutionPackages),
        ProjectRole.Tests => baseline.FixturePackages.AddRange(baseline.SchemaPackages).AddRange(baseline.ExecutionPackages),
        ProjectRole.Fixture => baseline.FixturePackages,
        ProjectRole.Core or ProjectRole.Child or ProjectRole.Laboratory => ImmutableDictionary<string, Version>.Empty,
        _ => throw new InvalidDataException("Unreviewed project role."),
    };

    internal ImmutableArray<string> DirectPackages(QualificationBaseline baseline) => Role switch
    {
        ProjectRole.Cli => [.. baseline.CliPackages.Keys],
        ProjectRole.Execution => [.. baseline.ExecutionPackages.Keys],
        ProjectRole.Tests => baseline.TestReferences.Add(baseline.SchemaValidator),
        ProjectRole.Fixture => baseline.TestReferences,
        ProjectRole.Core or ProjectRole.Child or ProjectRole.Laboratory => [],
        _ => throw new InvalidDataException("Unreviewed project role."),
    };

    internal bool MatchesReferences(IEnumerable<string> paths) =>
        paths.Order(StringComparer.Ordinal).SequenceEqual(
            References.Select(reference => reference.FullName).Order(StringComparer.Ordinal), StringComparer.Ordinal);
}
