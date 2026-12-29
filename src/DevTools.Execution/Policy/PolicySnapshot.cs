using System.Runtime.Versioning;
using DevTools.Core.Catalog;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Membership;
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
    internal ExternalApproval? Approval { get; init; }
    internal RepositoryRoot Root => _custody.Root;
    internal ProducerKey Producer { get; init; }
    public SelectionResolver Selection => _resolver.Selection;
    public SelectionGeneration Generation => _resolver.Generation;

    public OperationResult Preview(ResolvedRequest request) =>
        new(Request: request, Policy: Prerequisites(request));

    // A selected build is a prerequisite for interpreting membership, not the other way round.
    // Inspect permission first; never disclose a registration through an unauthorized request.
    internal PolicyDecision Prerequisites(ResolvedRequest request)
    {
        PolicyDecision decision = Inspect(request);
        if (decision is not PolicyReviewed { Membership: MembershipKnowledge.Unknown } reviewed ||
            Execution is not { } host)
        {
            return decision;
        }
        if (CandidateDomain.InspectBuilds(this, request.Plan) is { } blocked)
        {
            return blocked;
        }
        if (host.Comparison is not { } comparison)
        {
            return reviewed;
        }
        return !comparison.Initial && new MembershipProposal(this, host.Location, initial: false).Reviewed()
            ? reviewed with { Membership = MembershipKnowledge.Reviewed }
            : new PolicyBlocked(PolicyIssue.MembershipUnavailable);
    }

    public PolicyDecision InspectDeclarations() => _custody.Check() is PolicyIssue issue
        ? new PolicyBlocked(issue)
        : _resolver.InspectDeclarations(_clock.GetUtcNow());

    public PolicyDecision Inspect(ResolvedRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        PolicyDecision decision = _custody.Check() is PolicyIssue issue
            ? new PolicyBlocked(issue)
            : _resolver.Inspect(request: request, now: _clock.GetUtcNow());
        // Host permission is a ceiling, not an extension of the local assertion runner.
        if (decision is PolicyReviewed && request.Plan.Selected.Operation is OperationKey.Test or OperationKey.Verify)
        {
            foreach (var row in request.Plan.Rows)
            {
                if (row.Provider is not null || row.Runtime is not null ||
                    !Declarations.Effects[row.Key].SetEquals([PlannedEffect.Build, PlannedEffect.Discover, PlannedEffect.Assert]))
                {
                    return new PolicyBlocked(PolicyIssue.EffectDenied, row.Key);
                }
            }
        }
        return decision;
    }
}
