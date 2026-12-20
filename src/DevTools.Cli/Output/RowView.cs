using DevTools.Core.Catalog;

namespace DevTools.Cli.Output;

internal sealed record RowView
{
    public required string Id { get; init; }
    public required string Subject { get; init; }
    public required string Operation { get; init; }
    public required string Profile { get; init; }
    public string? Solution { get; init; }
    public string? Project { get; init; }
    public string? Framework { get; init; }
    public string? Runtime { get; init; }
    public string? Provider { get; init; }
    public required bool Default { get; init; }
    public required string[] Prerequisites { get; init; }
    public required string[] Members { get; init; }

    internal static RowView From(ConfigurationRow row) => new()
    {
        Id = row.Key.Value,
        Subject = row.Subject.Id,
        Operation = SafeProjection.Code(row.Operation),
        Profile = row.Profile.Id,
        Solution = row.Solution?.Id,
        Project = row.Project?.Id,
        Framework = row.Framework?.Id,
        Runtime = row.Runtime?.Id,
        Provider = row.Provider?.Id,
        Default = row.IsDefault,
        Prerequisites = [.. row.Prerequisites.Select(key => key.Value)],
        Members = [.. row.Members.Select(key => key.Value)],
    };
}
