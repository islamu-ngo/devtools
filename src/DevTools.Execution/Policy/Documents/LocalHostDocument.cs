using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record LocalHostDocument
{
    public required int SchemaVersion { get; init; }
    public required string Root { get; init; }
    public required string Repository { get; init; }
    public required string BaseReference { get; init; }
    public required string BaseRevision { get; init; }
    public required string Producer { get; init; }
    public required string Reviewer { get; init; }
    public required int MaximumRevocationSeconds { get; init; }
    public required LimitDocument Limits { get; init; }
    public required ImmutableArray<PermissionDocument> Permissions { get; init; }
    public ExecutionHostDocument? ExecutionHost { get; init; }
}
