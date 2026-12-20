using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Selection;
using DevTools.Tests.Catalog;

namespace DevTools.Tests.Selection;

internal sealed class SelectionExample
{
    private readonly CatalogExample _fixture = new();

    internal SelectionExample()
    {
        foreach (ConfigurationExample row in Corpus.Alternatives)
        {
            ConfigurationRow unit = Rows.Single(candidate => candidate.Project?.Id == row.Subject &&
                candidate.Profile.Id == "unit");
            ResourceKey provider = Declare(ResourceKind.Provider, row.Provider ?? throw new InvalidDataException());
            ResourceKey runtime = Declare(ResourceKind.Runtime, row.Runtime ?? throw new InvalidDataException());
            ResourceKey profile = Declare(ResourceKind.Profile, row.Profile);
            ResourceKey framework = Declare(ResourceKind.Framework, row.Framework);
            Rows.Add(unit with
            {
                Key = SelectionCorpus.Configuration(row.Id),
                Profile = profile,
                Framework = framework,
                Runtime = runtime,
                Provider = provider,
                Obligations = [.. unit.Obligations.Select(edge => edge with
                {
                    Module = edge.Module with { Profile = profile, Framework = framework, Provider = provider, Runtime = runtime },
                })],
            });
        }
    }

    internal SelectionCorpus Corpus => _fixture.Corpus;
    internal List<ConfigurationRow> Rows => _fixture.Rows;
    internal List<ResourceDescriptor> Resources => _fixture.Resources;
    internal SelectionGeneration Generation { get; set; } =
        new(Declarations: GenerationDigest('a'), Policy: GenerationDigest('b'));

    internal static Sha256Digest GenerationDigest(char digit) =>
        Sha256Digest.TryParse(text: new string(digit, 64), digest: out var digest)
            ? digest
            : throw new InvalidDataException("Invalid example generation.");

    internal ConfigurationRow Row(string id) => Rows.Single(row => row.Key.Value == id);

    internal void Replace(ConfigurationRow row) =>
        Rows[Rows.FindIndex(existing => existing.Key == row.Key)] = row;

    internal ResourceKey Declare(ResourceKind kind, string id)
    {
        ResourceKey key = Corpus.Key(kind: kind, id: id);
        return Resources.Any(resource => resource.Key == key) ? key : _fixture.Add(kind: kind, id: id);
    }

    internal SelectionResolver Resolver() => new(catalog: _fixture.Create(), generation: Generation);

    internal void AddSettings()
    {
        ConfigurationRow unit = Row("alpha-unit");
        ConfiguredModule module = unit.Obligations[0].Module;
        Rows.Add(unit with
        {
            Key = SelectionCorpus.Configuration("settings-unit"),
            Subject = Declare(kind: ResourceKind.Capability, id: "settings.configuration-validation"),
            Obligations = [Obligation("valid-settings"), Obligation("missing-required-setting")],
        });

        RequiredOccurrence Obligation(string name) => new(
            Scenario: Declare(kind: ResourceKind.Scenario, id: $"settings.{name}"),
            Module: module,
            Occurrence: OccurrenceKey.TryCreate(value: name, key: out var key)
                ? key
                : throw new InvalidDataException("Invalid settings occurrence."));
    }

    internal void AddOperations()
    {
        ConfigurationRow unit = Row("alpha-unit");
        Rows.Add(unit with
        {
            Key = SelectionCorpus.Configuration("build-unit"),
            Operation = OperationKey.Build,
            Subject = unit.Profile,
            Obligations = [],
        });
        Rows.Add(unit with
        {
            Key = SelectionCorpus.Configuration("test-unit"),
            Operation = OperationKey.Test,
            Subject = Declare(kind: ResourceKind.Suite, id: "alpha.login"),
        });
        Rows.Add(new ConfigurationRow
        {
            Key = SelectionCorpus.Configuration("audit-deps"),
            Operation = OperationKey.Audit,
            Profile = unit.Profile,
            Subject = Declare(kind: ResourceKind.Audit, id: "dependencies"),
        });
    }

    internal SelectionConstraints Constraints(DecisionExample decision) => new()
    {
        Project = Optional(kind: ResourceKind.Project, id: decision.Project),
        Profile = Optional(kind: ResourceKind.Profile, id: decision.Profile),
        Provider = Optional(kind: ResourceKind.Provider, id: decision.Provider),
        Runtime = Optional(kind: ResourceKind.Runtime, id: decision.Runtime),
    };

    private ResourceKey? Optional(ResourceKind kind, string? id) =>
        id is null ? null : Corpus.Key(kind: kind, id: id);

    internal static SelectionRequest Request(
        string name,
        SelectionConstraints? constraints = null,
        OperationKey operation = OperationKey.Verify) =>
        new()
        {
            Subject = SubjectSelector.TryCreate(operation: operation, name: name, selector: out var selector)
                ? selector
                : throw new InvalidDataException("Invalid positive selector."),
            Strength = SelectionStrength.Verified,
            Constraints = constraints ?? new SelectionConstraints(),
        };

    internal ResolvedRequest Select(string name, SelectionConstraints? constraints = null) =>
        Require(Resolver().Resolve(Request(name: name, constraints: constraints)));

    internal static ResolvedRequest Require(SelectionDecision decision) => decision switch
    {
        ResolvedRequest resolved => resolved,
        SelectionProblem problem => throw new InvalidDataException($"Unexpected refusal: {problem.Reason}."),
    };

    internal static SelectionProblemKind Refusal(SelectionDecision decision) => decision switch
    {
        SelectionProblem problem => problem.Reason,
        ResolvedRequest resolved => throw new InvalidDataException($"Unexpected choice: {resolved.Plan.Selected.Key.Value}."),
    };
}
