using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Catalog;

[NotInParallel]
public sealed class CatalogTests
{
    [Test, Property("Case", "locator-independent")]
    public async Task MovingAProjectDoesNotReplaceItsIdentityAsync()
    {
        var fixture = new CatalogExample();
        ResourceCatalog before = fixture.Create();
        SubjectExample first = fixture.Corpus.Subjects[0];
        ResourceKey key = fixture.Corpus.Key(kind: ResourceKind.Project, id: first.Id);
        int index = fixture.Resources.FindIndex(resource => resource.Key == key);
        fixture.Resources[index] = fixture.Resources[index] with { Locator = first.Moved };
        ResourceCatalog after = fixture.Create();
        await Assert.That(before.Resources[key].Locator).IsEqualTo(first.Locator);
        await Assert.That(after.Resources[key].Locator).IsEqualTo(first.Moved);
        await Assert.That(after.Find(kind: ResourceKind.Project, name: first.Moved)).IsEmpty();
    }

    [Test, Property("Case", "display-independent")]
    public async Task EqualLabelsKeepSeparateSubjectsAsync()
    {
        var fixture = new CatalogExample();
        ResourceCatalog catalog = fixture.Create();
        ResourceDescriptor[] subjects = [.. catalog.Resources.Values.Where(item => item.Key.Kind == ResourceKind.Project)];
        await Assert.That(subjects.Select(item => item.DisplayName).Distinct().Count()).IsEqualTo(1);
        await Assert.That(subjects.Select(item => item.Key.Id)).IsEquivalentTo(fixture.Corpus.ExpectedProjects);
        await Assert.That(catalog.Find(kind: ResourceKind.Project, name: subjects[0].DisplayName)).IsEmpty();
    }

    [Test, Property("Case", "ordinal-short-name")]
    public async Task ShortNamePreservesAllCandidatesWithoutTypoFallbackAsync()
    {
        var fixture = new CatalogExample();
        ResourceCatalog catalog = fixture.Create();
        await Assert.That(catalog.Find(kind: ResourceKind.Capability, name: "login").Select(key => key.Id))
            .IsEquivalentTo(["alpha.login", "beta.login"]);
        await Assert.That(catalog.Find(kind: ResourceKind.Capability, name: "typo.login")).IsEmpty();
        await Assert.That(catalog.Find(kind: ResourceKind.Capability, name: "Login")).IsEmpty();
        await Assert.That(catalog.Resources.Keys.Where(key => key.Kind == ResourceKind.Capability).Select(key => key.Id))
            .IsEquivalentTo(fixture.Corpus.ExpectedClaims);
    }

    [Test, Property("Case", "reject-invalid-keys")]
    public async Task InvalidTokensAndDefaultValuesCannotEnterCatalogAsync()
    {
        SelectionCorpus corpus = SelectionCorpus.Load();
        foreach (string id in corpus.InvalidKeys)
        {
            await Assert.That(ResourceKey.TryCreate(repository: corpus.Repository, kind: ResourceKind.Project, id: id, key: out _)).IsFalse();
        }

        foreach (string id in corpus.InvalidClaims)
        {
            await Assert.That(ResourceKey.TryCreate(repository: corpus.Repository, kind: ResourceKind.Suite, id: id, key: out _)).IsFalse();
        }

        await Assert.That(IdentifierRules.IsIdentifier(new string('a', 128))).IsTrue();
        await Assert.That(IdentifierRules.IsIdentifier(new string('a', 129))).IsFalse();
        await RejectAsync(change: f => f.Resources[0] = f.Resources[0] with { Key = default }, expected: CatalogError.InvalidIdentity);
        await RejectAsync(change: f => f.Rows[0] = f.Rows[0] with { Key = default }, expected: CatalogError.InvalidCombination);
        await RejectAsync(change: f => f.Resources[1] = f.Resources[1] with { Role = default(ProjectRole) },
            expected: CatalogError.InvalidDescriptor);
        await RejectAsync(change: f => f.Resources[1] = f.Resources[1] with { OwnerRole = default },
            expected: CatalogError.InvalidDescriptor);
        await RejectAsync(change: f => f.Rows[0] = f.Rows[0] with
        {
            Obligations = [f.Rows[0].Obligations[0] with { Occurrence = default }],
        }, expected: CatalogError.InvalidRelationship);
    }

    [Test, Property("Case", "reject-duplicate-keys")]
    public async Task DuplicateAndCaseAliasedKeysInvalidateTheWholeCatalogAsync()
    {
        await RejectAsync(change: f => f.Resources.Add(f.Resources[1]), expected: CatalogError.DuplicateIdentity);
        await RejectAsync(change: f => f.Resources.Add(f.Resources[1] with
        {
            Key = f.Corpus.Key(kind: ResourceKind.Project, id: "ALPHA"),
        }), expected: CatalogError.DuplicateIdentity);
        await RejectAsync(change: f => f.Rows.Add(f.Rows[0]), expected: CatalogError.DuplicateConfiguration);
    }

    [Test, Property("Case", "reject-invalid-graph")]
    public async Task MissingMembersAndMixedCyclesInvalidateTheWholeCatalogAsync()
    {
        await RejectAsync(change: f => f.Rows.RemoveAt(0), expected: CatalogError.InvalidRelationship);
        await RejectAsync(change: f => f.Rows[0] = f.Rows[0] with { Prerequisites = [f.Rows[^1].Key] }, expected: CatalogError.Cycle);
        await RejectAsync(change: f => f.Rows[0] = f.Rows[0] with { Obligations = [] }, expected: CatalogError.MissingObligation);
        await RejectAsync(change: f => f.Rows[0] = f.Rows[0] with
        {
            Obligations = [f.Rows[0].Obligations[0], f.Rows[0].Obligations[0]],
        }, expected: CatalogError.InvalidRelationship);
        await RejectAsync(change: f => f.Rows[0] = f.Rows[0] with
        {
            Obligations = [.. f.Rows[0].Obligations, f.Rows[0].Obligations[0]],
        }, expected: CatalogError.InvalidRelationship);
    }

    [Test, Property("Case", "evidence-ownership")]
    public async Task WrongKindsAndHelperOwnersAreNotEvidenceAsync()
    {
        await RejectAsync(change: f => f.Rows[0] = f.Rows[0] with { Framework = f.Rows[0].Profile }, expected: CatalogError.InvalidCombination);
        await RejectAsync(change: f => f.Resources[1] = f.Resources[1] with { Role = ProjectRole.Helper }, expected: CatalogError.InvalidRelationship);
        await RejectAsync(change: f => f.Rows[0] = f.Rows[0] with { Project = null },
            expected: CatalogError.InvalidCombination);
        var fixture = new CatalogExample();
        var rows = fixture.Create().Configurations;
        RequiredOccurrence shared = rows[fixture.Rows[1].Key].Obligations[0];
        await Assert.That(shared.Module.Project.Id).IsEqualTo("alpha");
        await Assert.That(rows[fixture.Rows[1].Key].Subject.Id).IsEqualTo("beta.login");
    }

    [Test, Property("Case", "immutable-snapshot")]
    public async Task SourceMutationCannotChangeTheSnapshotAsync()
    {
        var fixture = new CatalogExample();
        ResourceCatalog snapshot = fixture.Create();
        fixture.Rows.Clear();
        fixture.Resources.Clear();
        await Assert.That(snapshot.Configurations.Count).IsEqualTo(3);
        await Assert.That(snapshot.Find(kind: ResourceKind.Capability, name: "access").Single().Id).IsEqualTo("shared.access");
    }

    [Test, Property("Case", "canonical-digest")]
    public async Task DigestHasOneCanonicalEncodingAsync()
    {
        const string EmptyDigest = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
        await Assert.That(Sha256Digest.Compute([]).Hex).IsEqualTo(EmptyDigest);
        await Assert.That(Sha256Digest.TryParse(text: EmptyDigest, digest: out var digest)).IsTrue();
        await Assert.That(digest.IsValid).IsTrue();
        await Assert.That(Sha256Digest.TryParse(text: EmptyDigest.ToUpperInvariant(), digest: out _)).IsFalse();
        await Assert.That(default(Sha256Digest).IsValid).IsFalse();
    }

    [Test, Property("Case", "reject-conflicting-defaults")]
    public async Task DefaultsBelongToOneWholeAlternativeAsync()
    {
        await RejectAsync(change: fixture =>
        {
            ConfigurationRow first = fixture.Rows[0] with { IsDefault = true };
            fixture.Rows[0] = first;
            fixture.Rows.Add(first with
            {
                Key = SelectionCorpus.Configuration("other"),
                Runtime = fixture.Add(kind: ResourceKind.Runtime, id: "linux-x64"),
            });
        }, expected: CatalogError.ConflictingDefault);
    }

    [Test, Property("Case", "reject-foreign-edge")]
    public async Task AnotherRepositoryCannotSupplyLocalMembershipAsync()
    {
        bool valid = ResourceKey.TryCreate(repository: "other", kind: ResourceKind.Project, id: "alpha", key: out var foreign);
        await Assert.That(valid).IsTrue();
        await RejectAsync(change: fixture => fixture.Resources[1] = fixture.Resources[1] with { Key = foreign },
            expected: CatalogError.InvalidIdentity);
    }

    [Test, Property("Case", "bounded-catalog")]
    public async Task OneOverLimitIsRejectedWithoutAVisiblePartialIndexAsync()
    {
        var fixture = new CatalogExample();
        const int Limit = 100_000;
        for (int index = fixture.Resources.Count; index < Limit; index++)
        {
            fixture.Add(kind: ResourceKind.Audit, id: FormattableString.Invariant($"resource-{index}"));
        }

        await Assert.That(fixture.Create().Resources.Count).IsEqualTo(Limit);
        fixture.Add(kind: ResourceKind.Audit, id: "excess");
        bool accepted = ResourceCatalog.TryCreate(
            declarations: fixture.Resources, rows: fixture.Rows, catalog: out var catalog, error: out var error);
        await Assert.That(accepted).IsFalse();
        await Assert.That(catalog).IsNull();
        await Assert.That(error).IsEqualTo(CatalogError.CapacityExceeded);
    }

    private static async Task RejectAsync(Action<CatalogExample> change, CatalogError expected)
    {
        var fixture = new CatalogExample();
        change(fixture);
        bool accepted = ResourceCatalog.TryCreate(
            declarations: fixture.Resources, rows: fixture.Rows, catalog: out var catalog, error: out var error);
        await Assert.That(accepted).IsFalse();
        await Assert.That(catalog).IsNull();
        await Assert.That(error).IsEqualTo(expected);
    }
}
