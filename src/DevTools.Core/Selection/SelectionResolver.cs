using System.Collections.Immutable;
using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

/// <summary>One declaration snapshot. Availability and display order are deliberately not inputs.</summary>
public sealed class SelectionResolver
{
    private readonly ResourceCatalog _catalog;
    private readonly SelectionGeneration _generation;

    public SelectionResolver(ResourceCatalog catalog, SelectionGeneration generation)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (!generation.IsValid)
        {
            throw new ArgumentException("Both declaration and policy generations are required.", nameof(generation));
        }

        _catalog = catalog;
        _generation = generation;
    }

    public SelectionDecision Resolve(SelectionRequest request, IReadOnlySet<ResourceKey>? visibleForAdvice = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        SubjectSelector selector = request.Subject;
        if (!selector.IsValid || !Enum.IsDefined(request.Strength) ||
            (request.Strength == SelectionStrength.Advisory && selector.Operation != OperationKey.Verify) ||
            !request.Constraints.IsApplicable(catalog: _catalog, operation: selector.Operation))
        {
            return new SelectionProblem(reason: SelectionProblemKind.InvalidRequest, options: new([], [], []));
        }

        SelectionOptions options = Inspect(operation: selector.Operation, subject: selector, constraints: request.Constraints);
        if (options.Subjects.IsEmpty)
        {
            return new SelectionProblem(
                reason: SelectionProblemKind.UnknownResource,
                options: options,
                suggestions: visibleForAdvice is null ? [] :
                    SelectionAdvice.Suggest(catalog: _catalog, selector: selector, visible: visibleForAdvice));
        }

        if (options.Compatible.IsEmpty)
        {
            if (!options.Rejected.Any(candidate => !candidate.Row.Members.IsEmpty))
            {
                return Refuse(SelectionProblemKind.IncompatibleSelection);
            }
            // Offer compatible, independently declared members for inspection only. Never select one here.
            return new SelectionProblem(reason: SelectionProblemKind.WouldNarrowClaim, options: options,
                suggestions: [.. options.Rejected.SelectMany(candidate => candidate.Row.Members)
                    .Select(key => _catalog.Configurations[key])
                    .Where(row => visibleForAdvice?.Contains(row.Subject) == true && request.Constraints.Conflicts(row).IsEmpty)
                    .Select(row => row.Subject).Distinct().OrderBy(key => key.Id, StringComparer.Ordinal)]);
        }

        ConfigurationRow first = options.Compatible[0];
        if (options.Compatible.Any(row => row.Subject != first.Subject))
        {
            return Refuse(SelectionProblemKind.AmbiguousResource);
        }

        // A default can distinguish alternatives only after the subject is unique.
        bool needsDefault = options.Compatible.Length > 1;
        ConfigurationRow? selected = needsDefault ? options.Compatible.SingleOrDefault(row => row.IsDefault) : first;
        if (selected is null)
        {
            return Refuse(SelectionProblemKind.SelectionRequired);
        }

        WorkPlan plan = WorkPlan.Expand(catalog: _catalog, selected: selected);
        return new ResolvedRequest(
            options: options,
            plan: plan,
            strength: request.Strength,
            generation: _generation,
            facts: Explain(request: request, plan: plan, usedDefault: needsDefault));

        SelectionProblem Refuse(SelectionProblemKind reason) => new(reason: reason, options: options);
    }

    /// <summary>Project compatible rows for an unfinished request. Never select a default or expand a work plan.</summary>
    public SelectionOptions Inspect(OperationKey operation, SubjectSelector? subject, SelectionConstraints constraints)
    {
        ArgumentNullException.ThrowIfNull(constraints);
        if (!Enum.IsDefined(operation) || !constraints.IsApplicable(catalog: _catalog, operation: operation) ||
            subject is SubjectSelector supplied && (!supplied.IsValid || supplied.Operation != operation))
        {
            return new([], [], []);
        }
        ImmutableArray<ResourceKey> subjects = subject is SubjectSelector selector
            ? _catalog.Find(kind: selector.Kind, name: selector.Name)
            : [.. _catalog.Configurations.Values.Where(row => row.Operation == operation)
                .Select(row => row.Subject).Distinct().OrderBy(key => key.Id, StringComparer.Ordinal)];
        var compatible = ImmutableArray.CreateBuilder<ConfigurationRow>();
        var rejected = ImmutableArray.CreateBuilder<RejectedAlternative>();
        foreach (ResourceKey candidate in subjects)
        {
            foreach (ConfigurationRow row in _catalog.Alternatives(candidate))
            {
                var conflicts = constraints.Conflicts(row);
                if (conflicts.IsEmpty)
                {
                    compatible.Add(row);
                }
                else
                {
                    rejected.Add(new RejectedAlternative(Row: row, Conflicts: conflicts));
                }
            }
        }

        return new SelectionOptions(Subjects: subjects, Compatible: compatible.ToImmutable(), Rejected: rejected.ToImmutable());
    }

    private static ImmutableArray<SelectionFact> Explain(SelectionRequest request, WorkPlan plan, bool usedDefault)
    {
        var facts = ImmutableArray.CreateBuilder<SelectionFact>();
        foreach (ConfigurationRow row in plan.Rows)
        {
            bool root = row.Key == plan.Selected.Key;
            Add(key: row.Subject, explicitValue: request.Subject.Name == row.Subject.Id);
            if (row.Subject != row.Profile)
            {
                Add(key: row.Profile);
            }
            Add(key: row.Project);
            Add(key: row.Solution);
            Add(key: row.Framework);
            Add(key: row.Provider);
            Add(key: row.Runtime);

            void Add(ResourceKey? key, bool explicitValue = false)
            {
                if (key is not ResourceKey value)
                {
                    return;
                }

                SelectionOrigin origin = !root ? SelectionOrigin.RequiredMember
                    : explicitValue || request.Constraints.Specifies(value) ? SelectionOrigin.Explicit
                    : usedDefault && value != row.Subject ? SelectionOrigin.DeclaredDefault
                    : SelectionOrigin.Unique;
                facts.Add(new SelectionFact(Value: value, Origin: origin, Source: row.Key));
            }
        }

        return facts.ToImmutable();
    }
}
