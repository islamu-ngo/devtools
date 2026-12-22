using System.Collections.Immutable;

namespace DevTools.Core.Catalog;

/// <summary>Build a private index before checking edges so declaration order has no authority.</summary>
internal sealed class CatalogValidation
{
    private int _remainingEdges = ResourceCatalog.MaximumEntries;

    internal ResourceKey Repository { get; private set; }
    internal Dictionary<ResourceKey, ResourceDescriptor> Resources { get; } = [];
    internal Dictionary<ConfigurationKey, ConfigurationRow> Configurations { get; } = [];

    internal CatalogError Validate(IEnumerable<ResourceDescriptor> declarations, IEnumerable<ConfigurationRow> rows)
    {
        CatalogError resourceError = IndexResources(declarations);
        if (resourceError != CatalogError.None)
        {
            return resourceError;
        }

        foreach (ResourceDescriptor resource in Resources.Values)
        {
            if (resource.Key.Repository != Repository.Id)
            {
                return CatalogError.InvalidIdentity;
            }

            if (!ValidProjects(resource))
            {
                return CatalogError.InvalidRelationship;
            }
        }

        CatalogError rowError = IndexRows(rows);
        return rowError == CatalogError.None ? ConfigurationGraph.Validate(Configurations) : rowError;
    }

    private CatalogError IndexResources(IEnumerable<ResourceDescriptor> declarations)
    {
        var aliases = new Dictionary<ResourceKind, HashSet<string>>();
        foreach (ResourceDescriptor descriptor in declarations)
        {
            if (Resources.Count == ResourceCatalog.MaximumEntries)
            {
                return CatalogError.CapacityExceeded;
            }

            if (descriptor is null || !descriptor.Key.IsValid)
            {
                return CatalogError.InvalidIdentity;
            }

            ResourceKey key = descriptor.Key;
            if (!aliases.TryGetValue(key.Kind, out var names))
            {
                names = [with(StringComparer.OrdinalIgnoreCase)];
                aliases.Add(key.Kind, names);
            }

            if (!names.Add(key.Id) || !Resources.TryAdd(key, descriptor))
            {
                return CatalogError.DuplicateIdentity;
            }

            if (key.Kind == ResourceKind.Repository)
            {
                if (Repository.IsValid)
                {
                    return CatalogError.InvalidIdentity;
                }

                Repository = key;
            }

            if (!SafeLabel(descriptor.DisplayName) || !SafeLabel(descriptor.Description) ||
                !descriptor.OwnerRole.IsValid ||
                (key.Kind == ResourceKind.Project) != descriptor.Role.HasValue ||
                (descriptor.Role is ProjectRole role && !Enum.IsDefined(role)) ||
                descriptor.Projects.IsDefault || descriptor.RelatedProjects.IsDefault)
            {
                return CatalogError.InvalidDescriptor;
            }

            if (!Reserve(descriptor.Projects.Length) || !Reserve(descriptor.RelatedProjects.Length))
            {
                return CatalogError.CapacityExceeded;
            }
        }

        return Repository.IsValid ? CatalogError.None : CatalogError.InvalidIdentity;
    }

    private bool ValidProjects(ResourceDescriptor descriptor)
    {
        if ((!descriptor.Projects.IsEmpty && descriptor.Key.Kind != ResourceKind.Solution) ||
            (!descriptor.RelatedProjects.IsEmpty && descriptor.Key.Kind != ResourceKind.Project))
        {
            return false;
        }

        return ValidGroup(descriptor.Projects) && ValidGroup(descriptor.RelatedProjects);

        bool ValidGroup(ImmutableArray<ResourceKey> group) =>
            group.IsEmpty || (group.Distinct().Count() == group.Length &&
            group.All(key => Is(key, ResourceKind.Project) && key != descriptor.Key));
    }

    private CatalogError IndexRows(IEnumerable<ConfigurationRow> rows)
    {
        HashSet<string> names = [with(StringComparer.OrdinalIgnoreCase)];
        var defaults = new HashSet<ResourceKey>();
        var alternatives = new HashSet<ConfigurationAxes>();
        foreach (ConfigurationRow row in rows)
        {
            if (Configurations.Count == ResourceCatalog.MaximumEntries)
            {
                return CatalogError.CapacityExceeded;
            }

            if (row is null || !row.Key.IsValid || row.Members.IsDefault ||
                row.Prerequisites.IsDefault || row.Obligations.IsDefault)
            {
                return CatalogError.InvalidCombination;
            }

            if (!Reserve(row.Members.Length) || !Reserve(row.Prerequisites.Length) || !Reserve(row.Obligations.Length))
            {
                return CatalogError.CapacityExceeded;
            }

            if (!names.Add(row.Key.Value) || !alternatives.Add(ConfigurationAxes.From(row)))
            {
                return CatalogError.DuplicateConfiguration;
            }

            if (row.IsDefault && !defaults.Add(row.Subject))
            {
                return CatalogError.ConflictingDefault;
            }

            if (!IsValidRow(row))
            {
                return CatalogError.InvalidCombination;
            }

            if ((row.Operation is OperationKey.Verify or OperationKey.Test) &&
                row.Members.IsEmpty && row.Obligations.IsEmpty)
            {
                return CatalogError.MissingObligation;
            }

            if (!ValidObligations(row.Obligations))
            {
                return CatalogError.InvalidRelationship;
            }

            Configurations.Add(row.Key, row);
        }

        return CatalogError.None;
    }

    private bool ValidObligations(ImmutableArray<RequiredOccurrence> obligations)
    {
        // Small positive/denial pairs need neither a per-row hash table nor a second traversal.
        if (obligations.Length <= 2)
        {
            return obligations switch
            {
                [] => true,
                [var only] => IsValidEdge(only),
                [var first, var second] => first != second && IsValidEdge(first) && IsValidEdge(second),
                _ => false,
            };
        }
        var seen = new HashSet<RequiredOccurrence>();
        foreach (RequiredOccurrence edge in obligations)
        {
            if (!IsValidEdge(edge) || !seen.Add(edge))
            {
                return false;
            }
        }
        return true;
    }

    private bool IsValidRow(ConfigurationRow row)
    {
        if (!Resources.ContainsKey(row.Subject) || !Is(row.Profile, ResourceKind.Profile) ||
            !Optional(row.Framework, ResourceKind.Framework) || !Optional(row.Provider, ResourceKind.Provider) ||
            !Optional(row.Runtime, ResourceKind.Runtime) || !Optional(row.Project, ResourceKind.Project) ||
            !Optional(row.Solution, ResourceKind.Solution))
        {
            return false;
        }

        if (row.Project is ResourceKey project && row.Solution is ResourceKey solution &&
            !Resources[solution].Projects.Contains(project))
        {
            return false;
        }

        if (row.Operation is OperationKey.Verify or OperationKey.Test)
        {
            // A leaf names its exposing project. An aggregate gets its owners only from members.
            if (row.Members.IsEmpty ? row.Project is null : row.Project is not null || !row.Obligations.IsEmpty)
            {
                return false;
            }
        }

        return row.Operation switch
        {
            OperationKey.Verify => row.Subject.Kind == ResourceKind.Capability,
            OperationKey.Test => row.Subject.Kind == ResourceKind.Suite &&
                (row.Project is not ResourceKey owner || Resources[owner].Role == ProjectRole.TestModule),
            OperationKey.Build => row.Subject == row.Profile && row.Provider is null && row.Members.IsEmpty && row.Obligations.IsEmpty,
            OperationKey.Audit => row.Subject.Kind == ResourceKind.Audit && row.Project is null &&
                row.Solution is null && row.Provider is null && row.Runtime is null && row.Framework is null &&
                row.Members.IsEmpty && row.Obligations.IsEmpty,
            _ => false,
        };
    }

    private bool IsValidEdge(RequiredOccurrence edge) =>
        edge.Occurrence.IsValid && Is(edge.Scenario, ResourceKind.Scenario) &&
        Is(edge.Module.Project, ResourceKind.Project) && Resources[edge.Module.Project].Role == ProjectRole.TestModule &&
        Is(edge.Module.Profile, ResourceKind.Profile) && Is(edge.Module.Framework, ResourceKind.Framework) &&
        Optional(edge.Module.Provider, ResourceKind.Provider) && Optional(edge.Module.Runtime, ResourceKind.Runtime);

    private bool Is(ResourceKey key, ResourceKind kind) => key.Kind == kind && Resources.ContainsKey(key);
    private bool Optional(ResourceKey? key, ResourceKind kind) => !key.HasValue || Is(key.Value, kind);
    private bool Reserve(int count) => (_remainingEdges -= count) >= 0;
    private static bool SafeLabel(string text) => !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl);
}
