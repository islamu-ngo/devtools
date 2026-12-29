using DevTools.Core.Execution;
using DevTools.Core.Identity;

namespace DevTools.Execution.Journal;

internal sealed record RunIntent
{
    public required int SchemaVersion { get; init; }
    public required string Run { get; init; }
    public required DateTimeOffset Created { get; init; }
    public required string Root { get; init; }
    public required string Repository { get; init; }
    public required string Selection { get; init; }
    public SelectionAuthorization? Authorization { get; init; }
    public ComparisonScope? Comparison { get; init; }
    public RequiredLabel[]? Obligations { get; init; }
    public required string Declarations { get; init; }
    public required string Policy { get; init; }
    public required string Producer { get; init; }
    public string? Audit { get; init; }
    public BuildIntent? Build { get; init; }
    public DiscoveryIntent? Discovery { get; init; }
    public AssertionIntent? Assertion { get; init; }
    public required string Configuration { get; init; }
    public required string Profile { get; init; }
    public string? Checker { get; init; }
    public required string Sandbox { get; init; }

    // Both direct source links and stopped prefixes must agree on these exact wire identities.
    // Keep input maps and the selection transcript out of the store-wide index.
    internal readonly record struct Provenance(string Repository, string Root, string Declarations,
        string Policy, string Producer, string Sandbox);

    internal Provenance Origin => new(Repository: Repository, Root: Root, Declarations: Declarations,
        Policy: Policy, Producer: Producer, Sandbox: Sandbox);

    internal bool RequiresDeclarations => Build is null or { Packages.Count: 0 } || Discovery is { Final: true };

    internal ExecutionCompletion InspectedCompletion => this switch
    {
        { Assertion: not null } => ExecutionCompletion.AssertionsInspected,
        { Discovery: not null } => ExecutionCompletion.DiscoveryInspected,
        { Build: not null } => ExecutionCompletion.BuildInspected,
        _ => ExecutionCompletion.ReviewConfirmed,
    };

    internal bool HasValidBindings()
    {
        bool comparing = Authorization is null && Build is { Packages.Count: > 0 };
        if (comparing ? Comparison is not { IsValid: true } : Comparison is not null)
        {
            return false;
        }
        if (Build is null)
        {
            return Audit is not null && Sha256Digest.TryParse(Checker, out _) &&
                Authorization is null && Obligations is null && Discovery is null && Assertion is null;
        }
        if (Audit is not null || Checker is not null || !Build.HasProjectInput() ||
            ((Authorization is not null || Discovery is not null) && Build.Packages.Count == 0))
        {
            return false;
        }
        if (Authorization is null ? Obligations is not null :
            Discovery is { Final: true } || !Authorization.IsValidFor(Selection, Obligations))
        {
            return false;
        }
        if (Discovery is { } source)
        {
            // Cancellation can leave no publication. The declared discovery must still be well formed.
            return Assertion is null && source.IsValidFor(this);
        }
        return Assertion is null ||
            (Authorization is not null && Assertion.DiscoveryRun != Run && Assertion.IsValidFor(Authorization));
    }
}
