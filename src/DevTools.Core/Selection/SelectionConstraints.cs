using System.Collections.Immutable;
using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

public sealed record SelectionConstraints
{
    public ResourceKey? Solution { get; init; }
    public ResourceKey? Project { get; init; }
    public ResourceKey? Profile { get; init; }
    public ResourceKey? Framework { get; init; }
    public ResourceKey? Provider { get; init; }
    public ResourceKey? Runtime { get; init; }

    internal bool IsApplicable(ResourceCatalog catalog, OperationKey operation)
    {
        bool Valid(ResourceKey? key, ResourceKind kind) =>
            key is null || (key.Value.Kind == kind && catalog.Resources.ContainsKey(key.Value));

        return operation switch
        {
            OperationKey.Audit => this == new SelectionConstraints(),
            OperationKey.Build => Profile is null && Provider is null && ValidBuildAxes(),
            OperationKey.Verify or OperationKey.Test => ValidBuildAxes() &&
                Valid(Profile, ResourceKind.Profile) && Valid(Provider, ResourceKind.Provider),
            _ => false,
        };

        bool ValidBuildAxes() =>
            Valid(Solution, ResourceKind.Solution) && Valid(Project, ResourceKind.Project) &&
            Valid(Framework, ResourceKind.Framework) && Valid(Runtime, ResourceKind.Runtime);
    }

    public ImmutableArray<ResourceKind> Conflicts(ConfigurationRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        var conflicts = ImmutableArray.CreateBuilder<ResourceKind>();
        Compare(requested: Solution, declared: row.Solution);
        Compare(requested: Project, declared: row.Project);
        Compare(requested: Profile, declared: row.Profile);
        Compare(requested: Framework, declared: row.Framework);
        Compare(requested: Provider, declared: row.Provider);
        Compare(requested: Runtime, declared: row.Runtime);
        return conflicts.ToImmutable();

        void Compare(ResourceKey? requested, ResourceKey? declared)
        {
            if (requested is ResourceKey key && key != declared)
            {
                conflicts.Add(key.Kind);
            }
        }
    }

    internal bool Specifies(ResourceKey key) =>
        key == Solution || key == Project || key == Profile || key == Framework || key == Provider || key == Runtime;
}
