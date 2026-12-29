using System.Collections.Immutable;
using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

/// <summary>Required work, not permission to perform it. Only identical observations are shared.</summary>
public sealed class WorkPlan
{
    private WorkPlan(ResourceCatalog catalog, ConfigurationRow selected)
    {
        Selected = selected;
        Rows = ExpandRows(catalog: catalog, selected: selected.Key);
        Edges = [.. Rows.SelectMany(ExpandEdges)];
        Observations = [.. Edges.Select(edge => edge.Observation).Distinct()];
        Owners = [.. Observations.Select(observation => observation.Module).Distinct()];
        BuildRoots = [.. ConfiguredRoots().Distinct()];
        Effects = [.. Rows.SelectMany(EffectsFor).Distinct().Order()];
        ExcludedAggregates = catalog.ContainingAggregates(selected.Key);
    }

    public ConfigurationRow Selected { get; }
    public ImmutableArray<ConfigurationRow> Rows { get; }
    public ImmutableArray<ProofEdge> Edges { get; }
    public ImmutableArray<ObservationKey> Observations { get; }
    public ImmutableArray<ConfiguredModule> Owners { get; }
    public ImmutableArray<ConfiguredRoot> BuildRoots { get; }
    public ImmutableArray<PlannedEffect> Effects { get; }
    public ImmutableArray<ResourceKey> ExcludedAggregates { get; }

    // A single suite row may still require several physical owners.
    public bool SupportsLocalExecution => SupportsLocalRows(Selected.Operation, Rows.Length);

    internal static bool SupportsLocalRows(OperationKey operation, int count) => operation switch
    {
        OperationKey.Verify => count > 0,
        OperationKey.Test or OperationKey.Audit or OperationKey.Build => count == 1,
        _ => false,
    };

    internal static WorkPlan Expand(ResourceCatalog catalog, ConfigurationRow selected) =>
        new(catalog: catalog, selected: selected);

    private IEnumerable<ConfiguredRoot> ConfiguredRoots()
    {
        foreach (ConfigurationRow row in Rows)
        {
            if (row is { Operation: OperationKey.Build, Project: ResourceKey project, Framework: ResourceKey framework })
            {
                yield return new ConfiguredRoot(Project: project, Framework: framework, Profile: row.Profile, Runtime: row.Runtime);
            }
        }
        foreach (ConfiguredModule owner in Owners)
        {
            yield return new ConfiguredRoot(Project: owner.Project, Framework: owner.Framework,
                Profile: owner.Profile, Runtime: owner.Runtime);
        }
    }

    private static ImmutableArray<ConfigurationRow> ExpandRows(ResourceCatalog catalog, ConfigurationKey selected)
    {
        // The catalog already proved acyclicity. Postorder keeps prerequisites ahead of dependents
        // without using the call stack or duplicating a diamond's shared dependency.
        var pending = new Stack<ConfigurationKey>();
        var expanded = new HashSet<ConfigurationKey>();
        var emitted = new HashSet<ConfigurationKey>();
        var rows = ImmutableArray.CreateBuilder<ConfigurationRow>();
        pending.Push(selected);
        while (pending.TryPeek(out ConfigurationKey key))
        {
            ConfigurationRow row = catalog.Configurations[key];
            if (expanded.Add(key))
            {
                foreach (ConfigurationKey child in row.Dependencies.OrderByDescending(child => child.Value, StringComparer.Ordinal))
                {
                    pending.Push(child);
                }
            }
            else
            {
                pending.Pop();
                if (emitted.Add(key))
                {
                    rows.Add(row);
                }
            }
        }

        return rows.ToImmutable();
    }

    private static IEnumerable<ProofEdge> ExpandEdges(ConfigurationRow row) =>
        row.Obligations.Select(edge => new ProofEdge(
            Source: row.Key,
            Scenario: edge.Scenario,
            Observation: new ObservationKey(Module: edge.Module, Occurrence: edge.Occurrence)));

    internal static IEnumerable<PlannedEffect> EffectsFor(ConfigurationRow row)
    {
        if (row.Operation == OperationKey.Audit)
        {
            yield return PlannedEffect.Audit;
            yield break;
        }

        if (row.Provider.HasValue || row.Obligations.Any(edge => edge.Module.Provider.HasValue))
        {
            yield return PlannedEffect.Provider;
        }

        if (row.Members.IsEmpty)
        {
            yield return PlannedEffect.Build;
        }

        if (!row.Obligations.IsEmpty)
        {
            yield return PlannedEffect.Discover;
            yield return PlannedEffect.Assert;
        }
    }
}
