using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Tests.Requests;
using DevTools.Tests.Selection;

namespace DevTools.Tests.Catalog;

internal sealed record SelectionCorpus
{
    public required string Repository { get; init; }
    public required ImmutableArray<SubjectExample> Subjects { get; init; }
    public required ImmutableArray<ConfigurationExample> Rows { get; init; }
    public required ImmutableArray<ClaimExample> Claims { get; init; }
    public required ImmutableArray<string> ExpectedProjects { get; init; }
    public required ImmutableArray<string> ExpectedClaims { get; init; }
    public required string Aggregate { get; init; }
    public required ImmutableArray<ConfigurationExample> Alternatives { get; init; }
    public required ImmutableArray<ExpectedEdge> BetaEdges { get; init; }
    public required ImmutableArray<ExpectedEdge> AggregateEdges { get; init; }
    public required ImmutableArray<ExpectedOwner> BetaOwners { get; init; }
    public required ImmutableArray<ExpectedOwner> AggregateOwners { get; init; }
    public required ImmutableArray<ExpectedOwner> LinuxOwners { get; init; }
    public required string BetaReference { get; init; }
    public required string AggregateReference { get; init; }
    public required ImmutableArray<string> InvalidKeys { get; init; }
    public required ImmutableArray<string> InvalidClaims { get; init; }
    public required ImmutableArray<DecisionExample> Decisions { get; init; }

    internal static SelectionCorpus Load()
    {
        using FileStream file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "SelectionCorpus.json"));
        return JsonSerializer.Deserialize(utf8Json: file, jsonTypeInfo: CorpusJsonContext.Default.SelectionCorpus)
            ?? throw new InvalidDataException("Missing selection examples.");
    }

    internal ResourceKey Key(ResourceKind kind, string id) =>
        ResourceKey.TryCreate(repository: Repository, kind: kind, id: id, key: out var key)
            ? key
            : throw new InvalidDataException("Invalid positive example.");

    internal static ConfigurationKey Configuration(string id) =>
        ConfigurationKey.TryCreate(value: id, key: out var key)
            ? key
            : throw new InvalidDataException("Invalid positive row.");
}
