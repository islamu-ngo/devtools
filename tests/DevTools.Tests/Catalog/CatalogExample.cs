using DevTools.Core.Catalog;

namespace DevTools.Tests.Catalog;

internal sealed class CatalogExample
{
    internal SelectionCorpus Corpus { get; } = SelectionCorpus.Load();
    internal List<ResourceDescriptor> Resources { get; } = [];
    internal List<ConfigurationRow> Rows { get; } = [];

    internal CatalogExample()
    {
        Add(kind: ResourceKind.Repository, id: Corpus.Repository);
        foreach (SubjectExample subject in Corpus.Subjects)
        {
            Resources.Add(new ResourceDescriptor
            {
                Key = Corpus.Key(kind: ResourceKind.Project, id: subject.Id),
                DisplayName = subject.Display,
                Description = "Synthetic owner",
                OwnerRole = Owner(subject.Owner),
                Role = ProjectRole.TestModule,
                Locator = subject.Locator,
            });
        }

        foreach (string profile in Corpus.Rows.Select(row => row.Profile).Distinct(StringComparer.Ordinal))
        {
            Add(kind: ResourceKind.Profile, id: profile);
        }

        foreach (string framework in Corpus.Rows.Select(row => row.Framework).Distinct(StringComparer.Ordinal))
        {
            Add(kind: ResourceKind.Framework, id: framework);
        }

        foreach (ClaimExample claim in Corpus.Claims)
        {
            Add(kind: ResourceKind.Scenario, id: claim.Scenario);
        }

        foreach (ConfigurationExample row in Corpus.Rows)
        {
            ClaimExample[] edges = [.. Corpus.Claims.Where(claim => claim.Subject == row.Subject)];
            ResourceKey subject = Add(kind: ResourceKind.Capability, id: edges.Select(edge => edge.Id).Distinct().Single());
            Rows.Add(new ConfigurationRow
            {
                Key = SelectionCorpus.Configuration(row.Id),
                Subject = subject,
                Operation = OperationKey.Verify,
                Project = Corpus.Key(kind: ResourceKind.Project, id: row.Subject),
                Framework = Corpus.Key(kind: ResourceKind.Framework, id: row.Framework),
                Profile = Corpus.Key(kind: ResourceKind.Profile, id: row.Profile),
                Obligations = [.. edges.Select(Obligation)],
            });
        }

        Rows.Add(new ConfigurationRow
        {
            Key = SelectionCorpus.Configuration(Corpus.Aggregate),
            Subject = Add(kind: ResourceKind.Capability, id: Corpus.Aggregate),
            Operation = OperationKey.Verify,
            Profile = Rows.First().Profile,
            Members = [.. Rows.Select(row => row.Key)],
        });
    }

    internal ResourceCatalog Create() =>
        ResourceCatalog.TryCreate(declarations: Resources, rows: Rows, catalog: out var result, error: out var error)
            ? result
            : throw new InvalidDataException($"Positive catalog refused: {error}.");

    internal ResourceKey Add(ResourceKind kind, string id)
    {
        ResourceKey key = Corpus.Key(kind: kind, id: id);
        Resources.Add(new ResourceDescriptor { Key = key, DisplayName = id, Description = "Synthetic resource", OwnerRole = Owner("steward") });
        return key;
    }

    private static OwnerRole Owner(string name) =>
        OwnerRole.TryCreate(value: name, role: out var role)
            ? role
            : throw new InvalidDataException("Invalid example owner.");

    private RequiredOccurrence Obligation(ClaimExample claim)
    {
        ConfigurationExample owner = Corpus.Rows.Single(row => row.Id == claim.Owner);
        return new RequiredOccurrence(
            Scenario: Corpus.Key(kind: ResourceKind.Scenario, id: claim.Scenario),
            Module: new ConfiguredModule(
                Project: Corpus.Key(kind: ResourceKind.Project, id: owner.Subject),
                Framework: Corpus.Key(kind: ResourceKind.Framework, id: owner.Framework),
                Profile: Corpus.Key(kind: ResourceKind.Profile, id: owner.Profile)),
            Occurrence: OccurrenceKey.TryCreate(value: claim.Occurrence, key: out var key)
                ? key
                : throw new InvalidDataException("Invalid example occurrence."));
    }
}
