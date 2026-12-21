using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Selection;

namespace DevTools.Core.Policy;

/// <summary>Policy can refuse a resolved claim. It cannot change which claim wins or prune its owners.</summary>
public sealed class PolicyResolver
{
    private readonly RepositoryPolicy _repository;
    private readonly HostRestrictions _host;
    private readonly ExternalApproval? _approval;

    public PolicyResolver(RepositoryPolicy repository, HostRestrictions host, ExternalApproval? approval)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(host);
        _repository = repository;
        _host = host;
        _approval = approval;
        if (!host.Generation.IsValid || (approval is not null && !approval.RecordDigest.IsValid))
        {
            throw new ArgumentException("Policy input generation is missing.");
        }

        Sha256Digest policy = approval is null ? host.Generation :
            Sha256Digest.Compute(Convert.FromHexString(host.Generation.Hex + approval.RecordDigest.Hex));
        Generation = new SelectionGeneration(Declarations: repository.Digests.Generation, Policy: policy);
        Selection = new SelectionResolver(catalog: repository.Catalog, generation: Generation);
    }

    public SelectionGeneration Generation { get; }
    public SelectionResolver Selection { get; }

    public PolicyDecision Inspect(ResolvedRequest request, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Evaluate(now: now, request: request);
    }

    /// <summary>Review the declaration generation only, never a configuration or its effects.</summary>
    public PolicyDecision InspectDeclarations(DateTimeOffset now) => Evaluate(now: now, request: null);

    private PolicyDecision Evaluate(DateTimeOffset now, ResolvedRequest? request)
    {
        if (_approval is null)
        {
            return new PolicyBlocked(PolicyIssue.MissingApproval);
        }

        if (_approval.Binding.Authority != _host.Binding.Authority)
        {
            return new PolicyBlocked(PolicyIssue.AuthorityMismatch);
        }

        if (!_host.Binding.IsValid || _approval.Binding != _host.Binding ||
            _host.Binding.Repository != _repository.Catalog.Repository || !_approval.MembershipDigest.IsValid)
        {
            return new PolicyBlocked(PolicyIssue.BindingMismatch);
        }

        if (now < _approval.ValidFrom || now >= _approval.ValidUntil)
        {
            return new PolicyBlocked(PolicyIssue.StaleApproval);
        }

        if (_host.MaximumRevocationAge <= TimeSpan.Zero || _approval.RevocationChecked > now ||
            _approval.RevocationChecked < _approval.ValidFrom || now - _approval.RevocationChecked > _host.MaximumRevocationAge)
        {
            return new PolicyBlocked(PolicyIssue.StaleRevocation);
        }

        if (!_repository.Digests.IsValid || _approval.Declarations != _repository.Digests)
        {
            return new PolicyBlocked(PolicyIssue.DeclarationDrift);
        }

        if (!_repository.Limits.FitsWithin(_host.Limits))
        {
            return new PolicyBlocked(PolicyIssue.LimitExceeded);
        }

        if (request is null)
        {
            return new PolicyReviewed(Authority: _host.Binding.Authority, Membership: MembershipKnowledge.Unknown);
        }

        if (request.Generation != Generation)
        {
            return new PolicyBlocked(PolicyIssue.SelectionDrift);
        }

        foreach (ConfigurationRow row in request.Plan.Rows)
        {
            if (!_repository.Catalog.Configurations.TryGetValue(row.Key, out var declared) || !ReferenceEquals(row, declared))
            {
                return new PolicyBlocked(Reason: PolicyIssue.SelectionDrift, Configuration: row.Key);
            }
            if (!_approval.Configurations.Contains(row.Key) || !_host.PermittedEffects.TryGetValue(row.Key, out var allowed))
            {
                return new PolicyBlocked(Reason: PolicyIssue.UnapprovedConfiguration, Configuration: row.Key);
            }
            if (row.Operation == OperationKey.Audit &&
                (!_host.RegisteredAudits.TryGetValue(row.Subject, out var registration) || !registration.Permits(row)))
            {
                return new PolicyBlocked(Reason: PolicyIssue.UnregisteredAudit, Configuration: row.Key);
            }
            if (!_repository.Effects.TryGetValue(row.Key, out var proposed) ||
                (row.Operation == OperationKey.Audit && proposed.Count != 1) ||
                !proposed.IsSubsetOf(allowed) || !WorkPlan.EffectsFor(row).All(proposed.Contains) ||
                (row.Key == request.Plan.Selected.Key && !request.Plan.Effects.All(proposed.Contains)))
            {
                return new PolicyBlocked(Reason: PolicyIssue.EffectDenied, Configuration: row.Key);
            }
        }

        return new PolicyReviewed(
            Authority: _host.Binding.Authority,
            Membership: request.Plan.Edges.IsEmpty ? MembershipKnowledge.NotApplicable : MembershipKnowledge.Unknown);
    }
}
