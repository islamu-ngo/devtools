using System.Globalization;
using System.Text.Json;
using DevTools.Cli.Grammar;
using DevTools.Core.Catalog;
using DevTools.Core.Policy;
using DevTools.Core.Selection;

namespace DevTools.Cli.Output;

internal static class SafeProjection
{
    internal static string Code<T>(T value) where T : struct, Enum =>
        JsonNamingPolicy.KebabCaseLower.ConvertName(value.ToString());

    internal static string Label(string text) =>
        text.Any(character => char.GetUnicodeCategory(character) is UnicodeCategory.Format or
            UnicodeCategory.Control or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) ||
        text.Contains("##[", StringComparison.Ordinal) || text.Contains("::", StringComparison.Ordinal)
            ? "[display text withheld]" : text;

    internal static InspectionResult Preview(InspectionResult result, OperationResult preview, RequirementSet requirements)
    {
        ResolvedRequest request = preview.Request;
        WorkPlan plan = request.Plan;
        result = result with
        {
            Scope = plan.Selected.Subject.Id,
            SelectionRef = request.Reference.ToString(),
            RequiredRows = [.. plan.Rows.Select(RowView.From)],
            Effects = [.. plan.Effects.Select(Code)],
            RequiredObservations = plan.Observations.Length,
            Edges = Edges(plan, requirements),
            Owners = [.. plan.Observations.GroupBy(item => item.Module).Select(group => new OwnerView(
                Project: group.Key.Project.Id, Framework: group.Key.Framework.Id, Profile: group.Key.Profile.Id,
                Provider: group.Key.Provider?.Id, Runtime: group.Key.Runtime?.Id, Required: group.Count()))],
            Facts = [.. request.Facts.Select(fact => new FactView(
                Kind: ResourceNames.Singular(fact.Value.Kind), Id: fact.Value.Id,
                Origin: Code(fact.Origin), Source: fact.Source.Value))],
            Exclusions = Exclusions(plan, requirements),
        };
        return preview.Policy switch
        {
            PolicyBlocked blocked => result with
            {
                Exit = result.Intent == InspectionPurpose.Doctor ? ExitCode.Unavailable : ExitCode.Success,
                Readiness = "blocked",
                BlockedConfiguration = blocked.Configuration?.Value,
                Reasons = [Code(blocked.Reason)],
                NextActions = [new("review-policy")],
            },
            PolicyReviewed reviewed => result with
            {
                Readiness = "unknown",
                Reasons = reviewed.Membership switch
                {
                    MembershipKnowledge.Unknown => ["membership-unknown"],
                    MembershipKnowledge.Reviewed => ["membership-reviewed"],
                    _ => [],
                },
                NextActions = [new("review-prerequisites")],
            },
        };
    }

    internal static EdgeView[] Edges(WorkPlan plan, RequirementSet requirements) =>
        [.. plan.Edges.Select(edge =>
        {
            ConfiguredModule owner = edge.Observation.Module;
            return new EdgeView(
                Source: edge.Source.Value, Scenario: edge.Scenario.Id, Outcome: Code(requirements.Outcomes[edge.Scenario]),
                Owner: owner.Project.Id, Framework: owner.Framework.Id, Profile: owner.Profile.Id,
                Provider: owner.Provider?.Id, Runtime: owner.Runtime?.Id, Occurrence: edge.Observation.Occurrence.Value);
        })];

    internal static string[] Exclusions(WorkPlan plan, RequirementSet requirements) =>
        [.. plan.ExcludedAggregates.Select(key => key.Id)
            .Concat(plan.Rows.SelectMany(row => requirements.Omissions.TryGetValue(row.Subject, out var values) ? values : []))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
}
