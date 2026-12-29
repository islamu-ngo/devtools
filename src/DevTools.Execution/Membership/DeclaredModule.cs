using DevTools.Core.Catalog;
using DevTools.Core.Policy;
using DevTools.Core.Selection;

namespace DevTools.Execution.Membership;

/// <summary>Derive the same ordered owners from live or captured declarations, without opening any inputs.</summary>
internal sealed record DeclaredModule(ConfigurationRow Build, ConfiguredModule Owner)
{
    internal static DeclaredModule[] Select(RepositoryPolicy declarations, WorkPlan? focus = null)
    {
        var catalog = declarations.Catalog;
        var projects = catalog.Resources.Values.Where(item => item.Key.Kind == ResourceKind.Project).ToArray();
        var tests = projects.Where(item => item.Role == ProjectRole.TestModule).Select(item => item.Key).ToHashSet();
        var inputs = declarations.Inputs.Select(item => item.Value)
            .Where(item => item.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)).ToHashSet(StringComparer.Ordinal);
        if (tests.Count == 0 || !inputs.SetEquals(projects.Select(item => item.Locator!)))
        {
            throw new InvalidDataException("Unaccounted project or missing owner.");
        }

        var selected = focus?.Owners.ToHashSet();
        var owners = new HashSet<ConfiguredModule>();
        var modules = new List<DeclaredModule>();
        foreach (var row in catalog.Configurations.Values.OrderBy(item => item.Key.Value, StringComparer.Ordinal))
        {
            if (row.Operation != OperationKey.Build || row.Project is not ResourceKey project || !tests.Contains(project) ||
                (selected is not null && !selected.Any(owner => Matches(owner, row))))
            {
                continue;
            }
            if (row.Framework is not ResourceKey framework || row.Runtime is not null)
            {
                throw new InvalidDataException("Unsupported discovery configuration.");
            }
            var owner = new ConfiguredModule(Project: project, Framework: framework, Profile: row.Profile);
            if (owners.Count >= 64 || !owners.Add(owner))
            {
                throw new InvalidDataException("Excessive or duplicate configured owner.");
            }
            modules.Add(new DeclaredModule(row, owner));
        }
        bool complete = selected is null
            ? tests.SetEquals(owners.Select(owner => owner.Project)) &&
                catalog.Configurations.Values.SelectMany(row => row.Obligations).All(edge => owners.Contains(edge.Module))
            : selected.Count != 0 && selected.SetEquals(owners);
        return complete ? [.. modules] : throw new InvalidDataException("Incomplete discovery domain.");
    }

    internal static bool Matches(ConfiguredModule owner, ConfigurationRow row) =>
        owner.Project == row.Project && owner.Profile == row.Profile && owner.Framework == row.Framework && owner.Runtime == row.Runtime;
}
