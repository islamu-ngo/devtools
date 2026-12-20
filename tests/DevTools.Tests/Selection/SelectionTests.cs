using System.Globalization;
using DevTools.Core.Catalog;
using DevTools.Core.Selection;
using DevTools.Tests.Catalog;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
using static DevTools.Tests.Selection.SelectionExample;

namespace DevTools.Tests.Selection;

[NotInParallel]
public sealed class SelectionTests
{
    [Test, Property("Case", "exact-candidates")]
    public async Task PartialAndCompleteRequestsShareWholeRowConstraintsAsync()
    {
        var fixture = new SelectionExample();
        SelectionResolver resolver = fixture.Resolver();
        HashSet<ResourceKey> visible = [fixture.Row("alpha-unit").Subject];
        var typo = (SelectionProblem)resolver.Resolve(request: Request("logn"), visibleForAdvice: visible);
        await Assert.That(typo.Reason).IsEqualTo(SelectionProblemKind.UnknownResource);
        await Assert.That(typo.Suggestions.Single().Id).IsEqualTo("alpha.login");
        await Assert.That(typo.Options.Compatible).IsEmpty();
        await Assert.That(Refusal(resolver.Resolve(request: Request("login"), visibleForAdvice: visible)))
            .IsEqualTo(SelectionProblemKind.AmbiguousResource);
        foreach (DecisionExample example in fixture.Corpus.Decisions)
        {
            SelectionDecision decision = resolver.Resolve(Request(name: example.Input, constraints: fixture.Constraints(example)));
            SelectionProblemKind expected = example.Reason switch
            {
                "unknown-resource" => SelectionProblemKind.UnknownResource,
                "ambiguous-resource" => SelectionProblemKind.AmbiguousResource,
                "selection-required" => SelectionProblemKind.SelectionRequired,
                "incompatible-selection" => SelectionProblemKind.IncompatibleSelection,
                "would-narrow-claim" => SelectionProblemKind.WouldNarrowClaim,
                _ => throw new InvalidDataException("Missing expected refusal."),
            };
            await Assert.That(Refusal(decision)).IsEqualTo(expected);
            await Assert.That(decision.Options.Compatible.Select(row => row.Key.Value)).IsEquivalentTo(example.Rows);
            foreach (ConfigurationRow choice in decision.Options.Compatible)
            {
                var refinements = new SelectionConstraints
                {
                    Profile = choice.Profile, Project = choice.Project, Provider = choice.Provider, Runtime = choice.Runtime,
                };
                ResolvedRequest resolved = Require(resolver.Resolve(Request(name: example.Input, constraints: refinements)));
                await Assert.That(resolved.Plan.Selected.Key).IsEqualTo(choice.Key);
            }
        }
    }

    [Test, Property("Case", "subject-growth")]
    public async Task SubjectGrowthNeverSelectsByOrderOrReadinessAsync()
    {
        var fixture = new SelectionExample();
        ConfigurationRow beta = fixture.Row("beta-unit") with { IsDefault = true };
        fixture.Rows.Remove(fixture.Row("shared.access"));
        fixture.Rows.Remove(fixture.Row("beta-unit"));
        fixture.Resources.RemoveAll(item => item.Key == beta.Subject);
        var unit = new SelectionConstraints { Profile = beta.Profile };
        await Assert.That(fixture.Select(name: "login", constraints: unit).Plan.Selected.Subject.Id).IsEqualTo("alpha.login");

        fixture.Declare(kind: ResourceKind.Capability, id: "beta.login");
        fixture.Rows.Insert(0, beta);
        SelectionDecision both = fixture.Resolver().Resolve(Request(name: "login", constraints: unit));
        await Assert.That(Refusal(both)).IsEqualTo(SelectionProblemKind.AmbiguousResource);
        await Assert.That(both.Options.Subjects.Select(key => key.Id)).IsEquivalentTo(["alpha.login", "beta.login"]);
        fixture.Rows.Remove(beta);
        fixture.Resources.RemoveAll(item => item.Key == beta.Subject);
        await Assert.That(fixture.Select(name: "login", constraints: unit).Plan.Selected.Subject.Id).IsEqualTo("alpha.login");
    }

    [Test, Property("Case", "compatible-choice")]
    public async Task ExplicitRuntimeSelectsOnlyTheCompatibleProviderAsync()
    {
        var fixture = new SelectionExample();
        ConfigurationRow windows = fixture.Row("alpha-windows");
        var constraints = new SelectionConstraints { Profile = windows.Profile, Runtime = windows.Runtime };
        ResolvedRequest choice = fixture.Select(name: "login", constraints: constraints);
        await Assert.That(choice.Plan.Selected.Key.Value).IsEqualTo("alpha-windows");
        await Assert.That(choice.Plan.Owners.Single().Provider?.Id).IsEqualTo("sqlite");
        await Assert.That(choice.Facts.Single(f => f.Value.Kind == ResourceKind.Provider).Origin).IsEqualTo(SelectionOrigin.Unique);
        await Assert.That(choice.Facts.Single(f => f.Value.Kind == ResourceKind.Runtime).Origin).IsEqualTo(SelectionOrigin.Explicit);
        await Assert.That(choice.Options.Rejected.Single(r => r.Row.Key.Value == "alpha-linux").Conflicts)
            .IsEquivalentTo([ResourceKind.Runtime]);
        await Assert.That(choice.Plan.Effects.Contains(PlannedEffect.Provider)).IsTrue();
    }

    [Test, Property("Case", "default-provenance")]
    public async Task DefaultsResolveOneSubjectAndNeverOverrideConstraintsAsync()
    {
        var fixture = new SelectionExample();
        fixture.Replace(fixture.Row("alpha-linux") with { IsDefault = true });
        ResolvedRequest preferred = fixture.Select("alpha.login");
        await Assert.That(preferred.Plan.Selected.Key.Value).IsEqualTo("alpha-linux");
        SelectionFact fact = preferred.Facts.Single(f => f.Value.Kind == ResourceKind.Provider);
        await Assert.That(fact.Origin).IsEqualTo(SelectionOrigin.DeclaredDefault);
        await Assert.That(fact.Source.Value).IsEqualTo("alpha-linux");
        var unit = new SelectionConstraints { Profile = fixture.Row("alpha-unit").Profile };
        ResolvedRequest pure = fixture.Select(name: "alpha.login", constraints: unit);
        await Assert.That(pure.Plan.Selected.Key.Value).IsEqualTo("alpha-unit");
        await Assert.That(pure.Plan.Effects.Contains(PlannedEffect.Provider)).IsFalse();
    }

    [Test, Property("Case", "beta-owners")]
    public async Task BetaRequiresItsDenialAndOnlyTheSharedPositiveFromAlphaAsync()
    {
        var fixture = new SelectionExample();
        ResolvedRequest beta = fixture.Select("beta.login");
        await Assert.That(Edges(beta.Plan)).IsEquivalentTo(fixture.Corpus.BetaEdges);
        await Assert.That(beta.Plan.Owners.Select(module => module.Project.Id)).IsEquivalentTo(["alpha", "beta"]);
        await Assert.That(beta.Plan.Observations.Select(key => key.Occurrence.Value))
            .IsEquivalentTo(["shared-positive", "second-denial"]);
        await Assert.That(beta.Plan.ExcludedAggregates.Single().Id).IsEqualTo("shared.access");
        await Assert.That(beta.Reference.ToString()).IsEqualTo(fixture.Corpus.BetaReference);
    }

    [Test, Property("Case", "aggregate-coverage")]
    public async Task AggregateRetainsEveryEdgeAndDeduplicatesOnlyWorkAsync()
    {
        var fixture = new SelectionExample();
        ResolvedRequest aggregate = fixture.Select("access");
        await Assert.That(Edges(aggregate.Plan)).IsEquivalentTo(fixture.Corpus.AggregateEdges);
        await Assert.That(aggregate.Plan.Observations.Select(item => item.Occurrence.Value))
            .IsEquivalentTo(["shared-positive", "first-denial", "second-denial"]);
        await Assert.That(aggregate.Plan.Rows.Select(row => row.Key.Value))
            .IsEquivalentTo(["alpha-unit", "beta-unit", "shared.access"]);
        await Assert.That(aggregate.Facts.Where(f => f.Source.Value != "shared.access")
            .All(f => f.Origin == SelectionOrigin.RequiredMember)).IsTrue();
        await Assert.That(aggregate.Plan.Effects).IsEquivalentTo([PlannedEffect.Build, PlannedEffect.Discover, PlannedEffect.Assert]);
        await Assert.That(aggregate.Reference.ToString()).IsEqualTo(fixture.Corpus.AggregateReference);
        await Assert.That(aggregate.Reference == fixture.Select("beta.login").Reference).IsFalse();
    }

    [Test, Property("Case", "prerequisite-closure")]
    public async Task TransitivePrerequisitesSurviveSharedBranchesAsync()
    {
        var fixture = new SelectionExample();
        ConfigurationRow dependency = fixture.Row("alpha-linux");
        fixture.Replace(dependency with { Prerequisites = [fixture.Row("alpha-windows").Key] });
        fixture.Replace(fixture.Row("alpha-unit") with { Prerequisites = [dependency.Key] });
        fixture.Replace(fixture.Row("beta-unit") with { Prerequisites = [dependency.Key] });
        WorkPlan plan = fixture.Select("shared.access").Plan;
        await Assert.That(plan.Rows.Select(row => row.Key.Value).SequenceEqual(
            ["alpha-windows", "alpha-linux", "alpha-unit", "beta-unit", "shared.access"])).IsTrue();
        await Assert.That(plan.Edges.Length).IsEqualTo(8);
        await Assert.That(plan.Observations.Length).IsEqualTo(7);
        await Assert.That(plan.Owners.Length).IsEqualTo(4);
    }

    [Test, Property("Case", "single-row")]
    public async Task SingleRowNeedsNoProfileAnswerAsync()
    {
        var fixture = new SelectionExample();
        fixture.AddSettings();
        ResolvedRequest result = fixture.Select("configuration-validation");
        await Assert.That(result.Plan.Selected.Subject.Id).IsEqualTo("settings.configuration-validation");
        await Assert.That(result.Plan.Observations.Select(key => key.Occurrence.Value))
            .IsEquivalentTo(["valid-settings", "missing-required-setting"]);
        await Assert.That(result.Facts.Single(f => f.Value.Kind == ResourceKind.Profile).Origin).IsEqualTo(SelectionOrigin.Unique);
        await Assert.That(result.Plan.Owners.Single().Profile.Id).IsEqualTo("unit");
    }

    [Test, Property("Case", "generation-binding")]
    public async Task ReferenceChangesWithGenerationStrengthAndBindingAsync()
    {
        var fixture = new SelectionExample();
        SelectionGeneration generation = fixture.Generation;
        SelectionReference original = fixture.Select("beta.login").Reference;
        await Assert.That(SelectionReference.TryParse(text: fixture.Corpus.BetaReference, reference: out var parsed)).IsTrue();
        await Assert.That(parsed).IsEqualTo(original);
        await Assert.That(SelectionReference.TryParse(text: "v2:" + parsed.Digest.Hex, reference: out _)).IsFalse();
        fixture.Generation = generation with { Declarations = GenerationDigest('c') };
        await Assert.That(original == fixture.Select("beta.login").Reference).IsFalse();
        fixture.Generation = generation with { Policy = GenerationDigest('c') };
        await Assert.That(original == fixture.Select("beta.login").Reference).IsFalse();
        fixture.Generation = generation;
        var advisory = Request("beta.login") with { Strength = SelectionStrength.Advisory };
        await Assert.That(original == Require(fixture.Resolver().Resolve(advisory)).Reference).IsFalse();
        ConfigurationRow beta = fixture.Row("beta-unit");
        fixture.Replace(beta with { IsDefault = true });
        await Assert.That(original == fixture.Select("beta.login").Reference).IsFalse();
        RequiredOccurrence positive = beta.Obligations[0] with { Module = beta.Obligations[1].Module };
        fixture.Replace(beta with { Obligations = [positive, beta.Obligations[1]] });
        await Assert.That(original == fixture.Select("beta.login").Reference).IsFalse();
    }

    [Test, Property("Case", "stable-intent")]
    public async Task OrderingCultureAndShorthandDoNotChangeIntentAsync()
    {
        var fixture = new SelectionExample();
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            fixture.Rows.Reverse();
            fixture.Resources.Reverse();
            ConfigurationRow aggregate = fixture.Row("shared.access");
            fixture.Replace(aggregate with { Members = [.. aggregate.Members.Reverse()] });
            ConfigurationRow beta = fixture.Row("beta-unit");
            fixture.Replace(beta with { Obligations = [.. beta.Obligations.Reverse()] });
            await Assert.That(fixture.Select("access").Reference.ToString()).IsEqualTo(fixture.Corpus.AggregateReference);
            var constraints = new SelectionConstraints { Project = beta.Project, Profile = beta.Profile };
            await Assert.That(fixture.Select(name: "login", constraints: constraints).Reference.ToString())
                .IsEqualTo(fixture.Corpus.BetaReference);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Test, Property("Case", "invalid-refinements")]
    public async Task InvalidAxesAndIrrelevantOptionsCannotResolveAsync()
    {
        var fixture = new SelectionExample();
        SelectionResolver resolver = fixture.Resolver();
        var wrongKind = new SelectionConstraints { Project = fixture.Row("beta-unit").Profile };
        var build = Request(name: "unit", operation: OperationKey.Build) with { Constraints = new() { Profile = wrongKind.Project } };
        var audit = Request(name: "dependencies", operation: OperationKey.Audit) with { Constraints = new() { Project = fixture.Row("beta-unit").Project } };
        foreach (SelectionRequest request in new[] { build, audit, Request(name: "login", constraints: wrongKind),
            Request("login") with { Subject = default }, Request("login") with { Strength = default } })
        {
            await Assert.That(Refusal(resolver.Resolve(request))).IsEqualTo(SelectionProblemKind.InvalidRequest);
        }
    }

    [Test, Property("Case", "operation-boundary")]
    public async Task BuildSuiteAndAuditKeepDistinctEffectsAsync()
    {
        var fixture = new SelectionExample();
        fixture.AddOperations();
        SelectionResolver resolver = fixture.Resolver();
        WorkPlan build = Require(resolver.Resolve(Request(name: "unit", operation: OperationKey.Build))).Plan;
        WorkPlan audit = Require(resolver.Resolve(Request(name: "dependencies", operation: OperationKey.Audit))).Plan;
        WorkPlan suite = Require(resolver.Resolve(Request(name: "login", operation: OperationKey.Test))).Plan;
        await Assert.That(build.Effects).IsEquivalentTo([PlannedEffect.Build]);
        await Assert.That(audit.Effects).IsEquivalentTo([PlannedEffect.Audit]);
        await Assert.That(suite.Selected.Subject.Kind).IsEqualTo(ResourceKind.Suite);
        await Assert.That(suite.Effects).IsEquivalentTo([PlannedEffect.Build, PlannedEffect.Discover, PlannedEffect.Assert]);

        PrerequisiteObservation[] crossed =
        [
            PrerequisiteObservation.Observe(operation: OperationKey.Build, prerequisite: "alpha-unit"),
            PrerequisiteObservation.Observe(operation: OperationKey.Audit, prerequisite: "shared.access"),
        ];
        await Assert.That(crossed.Where(item => item.SchedulesAssertions).Select(item => item.Operation)).IsEmpty();
        await Assert.That(crossed.Select(item => item.Error))
            .IsEquivalentTo([CatalogError.InvalidRelationship, CatalogError.InvalidRelationship]);
    }

    private static IEnumerable<ExpectedEdge> Edges(WorkPlan plan) => plan.Edges.Select(edge =>
        new ExpectedEdge(
            Scenario: edge.Scenario.Id,
            Owner: edge.Observation.Module.Project.Id,
            Occurrence: edge.Observation.Occurrence.Value));
}
