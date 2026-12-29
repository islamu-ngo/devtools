using System.Collections.Immutable;
using System.Runtime.Versioning;
using DevTools.Cli.Grammar;
using DevTools.Cli.Inspection;
using DevTools.Cli.Output;
using DevTools.Core.Catalog;
using DevTools.Core.Selection;
using DevTools.Execution.Policy;

namespace DevTools.Cli.Completion;

/// <summary>All alternatives for one edit must see the same declaration generation.</summary>
[SupportedOSPlatform("linux")]
internal sealed class CompletionScope(TimeProvider clock)
{
    private PolicySnapshot? _snapshot;
    private string? _repository;

    internal PolicySnapshot Inspect(string? repository)
    {
        if (_snapshot is null)
        {
            _snapshot = new LocalProvisioning(clock).Inspect(
                invocationDirectory: Environment.CurrentDirectory, requested: repository);
            _repository = repository;
        }
        if (_repository != repository)
        {
            throw new InvalidDataException("Ambiguous repository in completion request.");
        }
        return _snapshot;
    }

    internal bool Compatible(InspectionRequest request, string[] words)
    {
        PolicySnapshot snapshot = Inspect(request.Repository);
        ResourceCatalog catalog = snapshot.Declarations.Catalog;
        if (request.Bind(catalog) is not SelectionConstraints constraints)
        {
            return false;
        }
        switch (request.Purpose)
        {
            case InspectionPurpose.List:
            case InspectionPurpose.Describe:
                bool plural = request.Purpose == InspectionPurpose.List;
                if (words.Length == 0)
                {
                    return Kinds(request, words, constraints).Any();
                }
                return ResourceNames.Match(words[0], plural) is ResourceKind kind &&
                    Includes(request, kind, words[1..], constraints);
            case InspectionPurpose.Verify:
                return !Rows(snapshot, OperationKey.Verify, words, constraints).IsEmpty;
            case InspectionPurpose.Audit:
                return !Rows(snapshot, OperationKey.Audit, words, constraints).IsEmpty;
            case InspectionPurpose.Build:
                return !Rows(snapshot, OperationKey.Build, words, constraints).IsEmpty;
            case InspectionPurpose.Test:
                return !Rows(snapshot, OperationKey.Test, words, constraints).IsEmpty;
            case InspectionPurpose.Compare:
                return words is [] or ["membership"];
            case InspectionPurpose.Doctor:
            case InspectionPurpose.Explain:
                return words.Length == 0
                    ? Operations(request, words, constraints).Any()
                    : Operations(request, words[1..], constraints).Contains(words[0], StringComparer.Ordinal);
            default:
                return false;
        }
    }

    internal IEnumerable<string> Operations(InspectionRequest request, string[] subjects, SelectionConstraints constraints)
    {
        PolicySnapshot snapshot = Inspect(request.Repository);
        foreach (OperationKey operation in Enum.GetValues<OperationKey>())
        {
            if (!Rows(snapshot, operation, subjects, constraints).IsEmpty)
            {
                yield return SafeProjection.Code(operation);
            }
        }
        if (request.Filters.IsEmpty && subjects is [] or ["membership"])
        {
            yield return "compare";
        }
    }

    internal IEnumerable<string> Kinds(InspectionRequest request, string[] subjects, SelectionConstraints constraints)
    {
        bool plural = request.Purpose == InspectionPurpose.List;
        return Enum.GetValues<ResourceKind>().Where(kind => Includes(request, kind, subjects, constraints))
            .Select(kind => plural ? ResourceNames.Plural(kind) : ResourceNames.Singular(kind));
    }

    private bool Includes(InspectionRequest request, ResourceKind kind, string[] subjects, SelectionConstraints constraints)
    {
        bool plural = request.Purpose == InspectionPurpose.List;
        if ((plural && kind == ResourceKind.Repository) || !request.Filters.Keys.All(filter => ResourceNames.Allows(kind, filter)))
        {
            return false;
        }
        if (subjects.Length == 0)
        {
            return true;
        }
        if (plural || kind == ResourceKind.Repository || subjects is not [var name])
        {
            return false;
        }
        ResourceCatalog catalog = Inspect(request.Repository).Declarations.Catalog;
        var matches = catalog.Find(kind, name);
        return !matches.IsEmpty && matches.Any(new ResourceRelations(catalog, constraints).Includes);
    }

    internal static ImmutableArray<ConfigurationRow> Rows(
        PolicySnapshot snapshot, OperationKey operation, string[] subjects, SelectionConstraints constraints)
    {
        SubjectSelector? subject = null;
        if (subjects.Length != 0)
        {
            if (subjects is not [var name] || !SubjectSelector.TryCreate(operation: operation, name: name, selector: out var selector))
            {
                return [];
            }
            subject = selector;
        }
        return snapshot.Selection.Inspect(operation: operation, subject: subject, constraints: constraints).Compatible;
    }
}
