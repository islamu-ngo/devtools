using System.Runtime.Versioning;
using DevTools.Core.Catalog;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Builds;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Membership;

/// <summary>Account for every project in the host boundary, including those absent from old obligations.</summary>
[SupportedOSPlatform("linux")]
internal sealed class CandidateDomain
{
    private readonly PolicySnapshot _policy;
    private readonly ComparisonRegistration _registration;

    internal CandidateDomain(PolicySnapshot policy, ExecutionHost host, WorkPlan? focus)
    {
        _policy = policy;
        _registration = host.Comparison ?? throw new InvalidDataException("Missing comparison boundary.");
        Proposal = new MembershipProposal(policy: policy, location: host.Location, initial: _registration.Initial);
        RepositoryPolicy declarations = policy.Declarations;
        string prefix = _registration.Domain.Value + "/";
        if (declarations.Catalog.Resources.Values.Any(item => item.Role == ProjectRole.TestModule &&
            !item.Locator!.StartsWith(prefix, StringComparison.Ordinal)))
        {
            throw new InvalidDataException("Test project outside the host boundary.");
        }
        var required = DeclaredModule.Select(declarations, focus);
        var feed = new ProducerFeed(location: host.Location, registration: _registration);
        var modules = new List<CandidateModule>(required.Length);
        long remaining = 128 * 1024 * 1024;
        foreach (var (row, owner) in required)
        {
            if (InspectBuild(policy, host, row, out var request) is not null || request is null)
            {
                throw new InvalidDataException("Unapproved or unsupported discovery configuration.");
            }
            var build = new SdkBuild(policy: policy, plan: request.Plan, registration: host.Builds[row.Key]) { Feed = feed };
            remaining -= build.Snapshot.Size;
            if (remaining < 0)
            {
                throw new InvalidDataException("Excessive discovery inputs.");
            }
            modules.Add(new CandidateModule(Owner: owner, Request: request, Build: build));
        }
        Modules = [.. modules];
        if (!Unchanged())
        {
            throw new IOException("Candidate membership changed.");
        }
    }

    internal CandidateModule[] Modules { get; }
    internal MembershipProposal Proposal { get; }

    // Declaration-only: neither construct the domain nor open the SDK, inputs or package feed.
    internal static PolicyBlocked? InspectBuilds(PolicySnapshot policy, WorkPlan focus)
    {
        var missing = focus.Owners.ToHashSet();
        var peers = new PeerBindings();
        foreach (var row in policy.Declarations.Catalog.Configurations.Values.OrderBy(item => item.Key.Value, StringComparer.Ordinal))
        {
            if (row.Operation != OperationKey.Build || !focus.Owners.Any(owner => DeclaredModule.Matches(owner, row)))
            {
                continue;
            }
            if (policy.Execution is { } host)
            {
                if (InspectBuild(policy, host, row, out _) is { } blocked)
                {
                    return blocked;
                }
                foreach (var (path, digest) in host.Builds[row.Key].Inputs)
                {
                    if (!peers.AcceptInput(path.Value, digest.Hex))
                    {
                        return new PolicyBlocked(PolicyIssue.UnsupportedBuild, row.Key);
                    }
                }
            }
            if (missing.RemoveWhere(owner => DeclaredModule.Matches(owner, row)) != 1)
            {
                return new PolicyBlocked(PolicyIssue.UnsupportedBuild, row.Key);
            }
        }
        foreach (var edge in focus.Edges)
        {
            if (missing.Contains(edge.Observation.Module))
            {
                return new PolicyBlocked(PolicyIssue.MissingBuild, edge.Source);
            }
        }
        return null;
    }

    private static PolicyBlocked? InspectBuild(PolicySnapshot policy, ExecutionHost host, ConfigurationRow row,
        out ResolvedRequest? request)
    {
        request = ResolveBuild(policy, row);
        if (request is null)
        {
            return new PolicyBlocked(PolicyIssue.UnsupportedBuild, row.Key);
        }
        PolicyDecision decision = policy.Inspect(request);
        if (decision is PolicyBlocked blocked)
        {
            return blocked;
        }
        if (decision is not PolicyReviewed { Authority: AuthorityTier.Local })
        {
            return new PolicyBlocked(PolicyIssue.AuthorityMismatch);
        }
        if (!host.Builds.TryGetValue(row.Key, out var registration))
        {
            return new PolicyBlocked(PolicyIssue.UnregisteredBuild, row.Key);
        }
        return row.Framework is not null && row.Runtime is null &&
            DiscoveryProfile.Supports(registration.Sdk.ToString(), registration.Framework.FullName, registration.OutputType) &&
            policy.Declarations.Effects[row.Key].SetEquals([PlannedEffect.Build, PlannedEffect.Discover]) &&
            SdkBuild.Describe(policy.Declarations, request.Plan, registration) is not null
            ? null : new PolicyBlocked(PolicyIssue.UnsupportedBuild, row.Key);
    }

    private static ResolvedRequest? ResolveBuild(PolicySnapshot policy, ConfigurationRow row) =>
        SubjectSelector.TryCreate(OperationKey.Build, row.Profile.Id, out SubjectSelector selector) &&
        policy.Selection.Resolve(new SelectionRequest
        {
            Subject = selector, Strength = SelectionStrength.Verified,
            Constraints = new SelectionConstraints { Project = row.Project, Framework = row.Framework, Solution = row.Solution },
        }) is ResolvedRequest { Plan.Rows.Length: 1 } request && request.Plan.Selected.Key == row.Key ? request : null;

    internal bool Unchanged()
    {
        _policy.Root.RequireInventory(_registration.Domain, _policy.Declarations.Inputs);
        return Proposal.Unchanged() && Modules.All(module => module.Build.Snapshot.Unchanged() &&
            _policy.Inspect(module.Request) is PolicyReviewed { Authority: AuthorityTier.Local });
    }
}
