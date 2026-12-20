namespace DevTools.Core.Catalog;

internal readonly record struct ConfigurationAxes(
    ResourceKey Subject,
    OperationKey Operation,
    ResourceKey? Solution,
    ResourceKey? Project,
    ResourceKey Profile,
    ResourceKey? Framework,
    ResourceKey? Provider,
    ResourceKey? Runtime)
{
    internal static ConfigurationAxes From(ConfigurationRow row) =>
        new(Subject: row.Subject, Operation: row.Operation, Solution: row.Solution, Project: row.Project,
            Profile: row.Profile, Framework: row.Framework, Provider: row.Provider, Runtime: row.Runtime);
}
