using System.Runtime.Versioning;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Policy;

[SupportedOSPlatform("linux")]
public sealed class PolicySnapshot
{
    private readonly PolicyResolver _resolver;
    private readonly TimeProvider _clock;
    private readonly PolicyCustody _custody;

    internal PolicySnapshot(RepositoryPolicy declarations, PolicyResolver resolver, TimeProvider clock, PolicyCustody custody)
    {
        Declarations = declarations;
        _resolver = resolver;
        _clock = clock;
        _custody = custody;
    }

    public RepositoryPolicy Declarations { get; }
    internal ExecutionHost? Execution { get; init; }
    internal RepositoryRoot Root => _custody.Root;
    internal ProducerKey Producer { get; init; }
    public SelectionResolver Selection => _resolver.Selection;
    public SelectionGeneration Generation => _resolver.Generation;

    public OperationResult Preview(ResolvedRequest request) => new(Request: request, Policy: Inspect(request));

    public PolicyDecision InspectDeclarations() => _custody.Check() is PolicyIssue issue
        ? new PolicyBlocked(issue)
        : _resolver.InspectDeclarations(_clock.GetUtcNow());

    public PolicyDecision Inspect(ResolvedRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return _custody.Check() is PolicyIssue issue
            ? new PolicyBlocked(issue)
            : _resolver.Inspect(request: request, now: _clock.GetUtcNow());
    }
}
