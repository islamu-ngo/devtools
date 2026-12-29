using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Cli.Grammar;
using DevTools.Cli.Output;
using DevTools.Core.Catalog;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Policy;

namespace DevTools.Cli.Inspection;

internal sealed class StaticInspection(TimeProvider clock)
{
    internal InspectionResult Inspect(InspectionRequest request, CommandView[] commands)
    {
        var result = new InspectionResult(request.Purpose);
        if (!OperatingSystem.IsLinux())
        {
            return result.Refuse(Refusal.RepositoryUnavailable);
        }

        try
        {
            return InspectLocal(request, commands, result);
        }
        catch (Exception error) when (error is JsonException or InvalidDataException)
        {
            return result.Refuse(Refusal.InvalidCatalog);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return result.Refuse(Refusal.RepositoryUnavailable);
        }
    }

    [SupportedOSPlatform("linux")]
    private InspectionResult InspectLocal(InspectionRequest request, CommandView[] commands, InspectionResult result)
    {
        var source = new LocalProvisioning(clock);
        PolicySnapshot snapshot = source.Inspect(invocationDirectory: Environment.CurrentDirectory, requested: request.Repository);
        ResourceCatalog catalog = snapshot.Declarations.Catalog;
        result = result with
        {
            Repository = catalog.Repository.Id,
            Generation = snapshot.Generation.Declarations.Hex,
            PolicyGeneration = snapshot.Generation.Policy.Hex,
            Authority = "local",
            Limits = new LimitView(snapshot.Declarations.Limits),
        };
        if (request.Bind(catalog) is not SelectionConstraints constraints)
        {
            return result.Refuse(Refusal.InvalidRequest);
        }
        if (request.Purpose is InspectionPurpose.List or InspectionPurpose.Describe)
        {
            var discovery = new DiscoveryView(snapshot);
            return request.Collection == ResourceKind.Repository
                ? discovery.Repository(result, commands)
                : discovery.Page(request, constraints, result);
        }
        if (request.Subject is not SubjectSelector selector)
        {
            PolicyDecision authority = snapshot.InspectDeclarations();
            return result with
            {
                Operation = request.Comparison ? "compare-membership" : null,
                Scope = request.Comparison ? "entire-candidate-domain" : "repository",
                Effects = request.Comparison ? ["evaluate", "build", "discover"] : [],
                Exclusions = request.Comparison ? ["assert", "approve", "update-baseline"] : [],
                Readiness = authority is PolicyBlocked ? "blocked" : "unknown",
                Reasons = authority is PolicyBlocked blocked ? [SafeProjection.Code(blocked.Reason)] : [],
                Exit = authority is PolicyBlocked && request.Purpose == InspectionPurpose.Doctor
                    ? ExitCode.Unavailable : ExitCode.Success,
                NextActions = [new(authority is PolicyBlocked ? "review-policy" : "review-domain")],
            };
        }

        var selection = new SelectionRequest { Subject = selector, Constraints = constraints, Strength = request.Strength };
        SelectionDecision decision = snapshot.Selection.Resolve(selection, catalog.Resources.Keys.ToHashSet());
        result = ProjectSelection(result with
        {
            Operation = SafeProjection.Code(selector.Operation),
            Strength = SafeProjection.Code(request.Strength),
        }, decision);
        return decision is ResolvedRequest resolved
            ? SafeProjection.Preview(result: result, preview: snapshot.Preview(resolved), requirements: snapshot.Declarations.Requirements)
            : result;
    }

    internal static InspectionResult ProjectSelection(InspectionResult result, SelectionDecision decision)
    {
        result = result with
        {
            Combinations = [.. decision.Options.Compatible.Select(RowView.From)],
            Rejected = [.. decision.Options.Rejected.Select(row => new ConflictView(
                Combination: RowView.From(row.Row), Fields: [.. row.Conflicts.Select(ResourceNames.Singular)]))],
        };
        return decision switch
        {
            SelectionProblem problem => result with
            {
                Exit = ExitCode.Usage,
                Reasons = [SafeProjection.Code(problem.Reason)],
                NextActions = [.. problem.Suggestions.Concat(problem.Options.Subjects).Take(16)
                    .Select(key => new NextAction("describe", ResourceNames.Singular(key.Kind), key.Id))],
                SuggestionsOmitted = problem.Suggestions.Length + problem.Options.Subjects.Length > 16,
            },
            ResolvedRequest => result,
        };
    }
}
