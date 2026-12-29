using System.Runtime.Versioning;
using DevTools.Cli.Grammar;
using DevTools.Cli.Output;
using DevTools.Core.Catalog;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Policy;

namespace DevTools.Cli.Inspection;

[SupportedOSPlatform("linux")]
internal sealed class DiscoveryView(PolicySnapshot snapshot)
{
    private const int _maximumPage = 64;
    private readonly ResourceCatalog _catalog = snapshot.Declarations.Catalog;
    private readonly PolicyDecision _review = snapshot.InspectDeclarations();

    internal InspectionResult Repository(InspectionResult result, CommandView[] commands) => result with
    {
        Commands = commands,
        Kinds = [.. Enum.GetValues<ResourceKind>().Where(kind => kind != ResourceKind.Repository).Select(ResourceNames.Plural)],
        Resources = [Describe(_catalog.Repository, [], detailed: false)],
        Readiness = _review is PolicyReviewed ? "unknown" : "blocked",
        Reasons = _review is PolicyBlocked blocked ? [SafeProjection.Code(blocked.Reason)] : [],
        NextActions = [new("list", "projects"), new("list", "capabilities")],
    };

    internal InspectionResult Page(InspectionRequest request, SelectionConstraints filters, InspectionResult result)
    {
        ResourceKind kind = request.Collection;
        var relations = new ResourceRelations(_catalog, filters);
        ResourceKey[] matches = request.Name is string name
            ? [.. _catalog.Find(kind, name)]
            : [.. _catalog.Resources.Keys.Where(key => key.Kind == kind).OrderBy(key => key.Id, StringComparer.Ordinal)];
        if (request.Name is not null && matches.Length == 0)
        {
            return result.Refuse(Refusal.UnknownResource);
        }

        ResourceKey[] keys = [.. matches.Where(relations.Includes)];
        var cursor = new DiscoveryCursor(request: request, generation: snapshot.Generation, reviewed: _review is PolicyReviewed);
        // A position is one exclusion, or one resource when it has none. This lets a large
        // list entry continue without changing the position of subsequent resources.
        int Length(ResourceKey key) => snapshot.Declarations.Requirements.Omissions.TryGetValue(key, out var ids)
            ? Math.Max(1, ids.Length) : 1;
        if (!cursor.TryStart(keys.Sum(Length), out int start))
        {
            return result.Refuse(Refusal.InvalidCursor);
        }

        result = result with { Collection = ResourceNames.Singular(kind), Ambiguous = request.Name is not null && keys.Length > 1 };
        var page = new List<ResourceView>();
        InspectionResult answer = result with { Resources = [] };
        int position = 0;
        for (int index = 0; index < keys.Length && page.Count < _maximumPage; index++)
        {
            ResourceKey key = keys[index];
            int offset = Math.Max(0, start - position);
            position += Length(key);
            if (start >= position)
            {
                continue;
            }
            try
            {
                ResourceView resource = Describe(key, relations.Rows(key), detailed: request.Purpose == InspectionPurpose.Describe);
                page.Add(offset == 0 ? resource : resource with
                {
                    ExclusionOffset = offset, ExclusionTotal = resource.Exclusions.Length,
                    Exclusions = resource.Exclusions[offset..],
                });
            }
            catch (ResultLimitException)
            {
                return page.Count == 0 ? result.Refuse(Refusal.ResultTooLarge) : answer;
            }
            InspectionResult candidate = result with
            {
                Resources = [.. page],
                NextCursor = index + 1 < keys.Length ? cursor.Encode(position) : null,
            };
            if (!ResultWriter.Fits(candidate))
            {
                return page.Count == 1 ? SplitExclusions(result, page[0], cursor, start) : answer;
            }
            answer = candidate;
        }
        return answer;
    }

    private static InspectionResult SplitExclusions(InspectionResult result, ResourceView resource,
        DiscoveryCursor cursor, int start)
    {
        int length = resource.Exclusions.Length;
        while (length > 1)
        {
            length /= 2;
            var slice = resource with
            {
                ExclusionOffset = resource.ExclusionOffset ?? 0,
                ExclusionTotal = resource.ExclusionTotal ?? resource.Exclusions.Length,
                Exclusions = resource.Exclusions[..length],
            };
            var candidate = result with { Resources = [slice], NextCursor = cursor.Encode(start + length) };
            if (ResultWriter.Fits(candidate))
            {
                return candidate;
            }
        }
        return result.Refuse(Refusal.ResultTooLarge);
    }

    private ResourceView Describe(ResourceKey key, ConfigurationRow[] rows, bool detailed)
    {
        ResourceDescriptor resource = _catalog.Resources[key];
        var omissions = snapshot.Declarations.Requirements.Omissions;
        bool reviewed = _review is PolicyReviewed;
        return new ResourceView
        {
            Kind = ResourceNames.Singular(key.Kind),
            Id = key.Id,
            ShortName = key.ShortName,
            Display = reviewed ? SafeProjection.Label(resource.DisplayName) : key.Id,
            Description = reviewed ? SafeProjection.Label(resource.Description) : "[unreviewed description withheld]",
            Owner = resource.OwnerRole.Value,
            Role = resource.Role is ProjectRole role ? SafeProjection.Code(role) : null,
            Locator = reviewed && detailed && resource.Locator is string path ? SafeProjection.Label(path) : null,
            Projects = [.. resource.Projects.Select(project => project.Id)],
            RelatedProjects = [.. resource.RelatedProjects.Select(project => project.Id)],
            Combinations = [.. rows.Select(RowView.From)],
            Exclusions = omissions.TryGetValue(key, out var values) ? [.. values] : [],
            Choices = detailed ? Choices(key, rows) : null,
        };
    }

    private ChoiceView[] Choices(ResourceKey subject, ConfigurationRow[] rows)
    {
        // Several alternatives can share a large dependency closure. Stop expanding as soon as
        // their serialized choices alone exhaust the budget, before retaining another graph.
        using var budget = new ResultBuffer();
        List<ChoiceView> choices = [];
        foreach (ConfigurationRow row in rows.Where(row => row.Subject == subject))
        {
            ChoiceView choice = Choice(row);
            System.Text.Json.JsonSerializer.Serialize(budget, choice, ResultJsonContext.Default.ChoiceView);
            choices.Add(choice);
        }
        return [.. choices];
    }

    private ChoiceView Choice(ConfigurationRow row)
    {
        if (!SubjectSelector.TryCreate(operation: row.Operation, name: row.Subject.Id, selector: out var subject))
        {
            throw new InvalidDataException("Invalid example subject.");
        }

        var constraints = new SelectionConstraints
        {
            Project = row.Project,
            Solution = row.Solution,
            Profile = row.Operation is OperationKey.Verify or OperationKey.Test ? row.Profile : null,
            Framework = row.Framework,
            Provider = row.Provider,
            Runtime = row.Runtime,
        };
        var request = new SelectionRequest { Subject = subject, Constraints = constraints, Strength = SelectionStrength.Verified };
        if (snapshot.Selection.Resolve(request) is not ResolvedRequest resolved || resolved.Plan.Selected.Key != row.Key)
        {
            return new ChoiceView
            {
                Configuration = row.Key.Value, Readiness = "incompatible", Reason = "selection-required",
                RequiredRows = [], Edges = [], Effects = [], Exclusions = [], Parameters = [],
            };
        }
        OperationResult preview = snapshot.Preview(resolved);
        WorkPlan plan = resolved.Plan;
        RequirementSet requirements = snapshot.Declarations.Requirements;
        ResourceKey?[] axes = [constraints.Solution, constraints.Project, constraints.Profile, constraints.Provider,
            constraints.Framework, constraints.Runtime];
        return new ChoiceView
        {
            Configuration = row.Key.Value,
            Readiness = preview.Policy is PolicyBlocked ? "blocked" : "unknown",
            Reason = preview.Policy switch
            {
                PolicyBlocked blocked => SafeProjection.Code(blocked.Reason),
                PolicyReviewed { Membership: MembershipKnowledge.Reviewed } => "membership-reviewed",
                PolicyReviewed => null,
            },
            RequiredRows = [.. plan.Rows.Select(RowView.From)],
            Edges = SafeProjection.Edges(plan, requirements),
            Effects = [.. plan.Effects.Select(SafeProjection.Code)],
            Exclusions = SafeProjection.Exclusions(plan, requirements),
            Parameters = [.. axes.OfType<ResourceKey>().Select(key => new ParameterView(ResourceNames.Singular(key.Kind), key.Id))],
        };
    }
}
