using System.Buffers;
using System.Collections.Immutable;

namespace DevTools.Conformance.Workflow;

internal sealed record WorkflowExpectation
{
    private static readonly SearchValues<char> _hexDigits = SearchValues.Create("0123456789abcdef");

    public required string Name { get; init; }
    public required string Branch { get; init; }
    public required string Job { get; init; }
    public required string Check { get; init; }
    public required string Host { get; init; }
    public required string Checkout { get; init; }
    public required string SetupDotnet { get; init; }
    public required string WorkerDigest { get; init; }
    public required string ProvisionerDigest { get; init; }
    public required ImmutableArray<RequiredStep> Steps { get; init; }

    internal void Validate()
    {
        if (Steps.IsDefaultOrEmpty || Steps.Any(step => step is null ||
            string.IsNullOrWhiteSpace(step.Name) || string.IsNullOrWhiteSpace(step.Run)) ||
            Steps.DistinctBy(step => step.Name, StringComparer.Ordinal).Count() != Steps.Length)
        {
            throw new InvalidDataException("A reviewed gate needs distinct names and nonempty commands.");
        }

        if (!IsPinned(action: Checkout, repository: "actions/checkout") ||
            !IsPinned(action: SetupDotnet, repository: "actions/setup-dotnet"))
        {
            throw new InvalidDataException("The reviewed bootstrap actions require immutable commit pins.");
        }
    }

    private static bool IsPinned(string action, string repository)
    {
        const int CommitLength = 40;
        string prefix = repository + "@";
        return action.StartsWith(prefix, StringComparison.Ordinal) &&
            action.Length == prefix.Length + CommitLength &&
            !action.AsSpan(prefix.Length).ContainsAnyExcept(_hexDigits);
    }
}
