using System.Runtime.Versioning;
using DevTools.Core.Catalog;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Builds;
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
        ResourceCatalog catalog = declarations.Catalog;
        string prefix = _registration.Domain.Value + "/";
        var projects = catalog.Resources.Values.Where(item => item.Key.Kind == ResourceKind.Project).ToArray();
        var testProjects = projects.Where(item => item.Role == ProjectRole.TestModule).Select(item => item.Key).ToHashSet();
        var declared = declarations.Inputs.Select(item => item.Value)
            .Where(item => item.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)).ToHashSet(StringComparer.Ordinal);
        if (testProjects.Count == 0 || !declared.SetEquals(projects.Select(item => item.Locator!)) ||
            projects.Any(item => item.Role == ProjectRole.TestModule && !item.Locator!.StartsWith(prefix, StringComparison.Ordinal)))
        {
            throw new InvalidDataException("Unaccounted project or missing owner.");
        }
        var feed = new ProducerFeed(location: host.Location, registration: _registration);
        var modules = new Dictionary<ConfiguredModule, CandidateModule>();
        HashSet<ConfiguredModule>? selected = focus?.Owners.ToHashSet();
        long remaining = 128 * 1024 * 1024;
        foreach (var row in catalog.Configurations.Values.OrderBy(item => item.Key.Value, StringComparer.Ordinal))
        {
            if (row.Operation != OperationKey.Build || row.Project is not ResourceKey project || !testProjects.Contains(project))
            {
                continue;
            }
            if (selected is not null && !selected.Any(owner => owner.Project == project &&
                owner.Profile == row.Profile && owner.Framework == row.Framework && owner.Runtime == row.Runtime))
            {
                continue;
            }
            if (row.Framework is not ResourceKey framework || row.Runtime is not null ||
                !host.Builds.TryGetValue(row.Key, out BuildRegistration? registration) || registration.OutputType != "Exe" ||
                registration.Sdk != DiscoveryProfile.Sdk || !registration.Framework.Equals(DiscoveryProfile.Framework) ||
                !declarations.Effects[row.Key].SetEquals([PlannedEffect.Build, PlannedEffect.Discover]) ||
                !SubjectSelector.TryCreate(OperationKey.Build, row.Profile.Id, out SubjectSelector selector) ||
                policy.Selection.Resolve(new SelectionRequest
                {
                    Subject = selector, Strength = SelectionStrength.Verified,
                    Constraints = new SelectionConstraints { Project = project, Framework = framework, Solution = row.Solution },
                }) is not ResolvedRequest { Plan.Rows.Length: 1 } request || request.Plan.Selected.Key != row.Key ||
                policy.Inspect(request) is not PolicyReviewed { Authority: AuthorityTier.Local })
            {
                throw new InvalidDataException("Unapproved or unsupported discovery configuration.");
            }
            var owner = new ConfiguredModule(Project: project, Framework: framework, Profile: row.Profile);
            var build = new SdkBuild(policy: policy, plan: request.Plan, registration: registration) { Feed = feed };
            remaining -= build.Snapshot.Size;
            if (remaining < 0 || modules.Count >= 64 ||
                !modules.TryAdd(owner, new CandidateModule(Owner: owner, Request: request, Build: build)))
            {
                throw new InvalidDataException("Excessive or duplicate configured owner.");
            }
        }
        bool complete = selected is null
            ? testProjects.SetEquals(modules.Keys.Select(item => item.Project)) &&
                catalog.Configurations.Values.SelectMany(row => row.Obligations).All(edge => modules.ContainsKey(edge.Module))
            : selected.Count != 0 && selected.SetEquals(modules.Keys);
        if (!complete)
        {
            throw new InvalidDataException("Incomplete discovery domain.");
        }
        Modules = [.. modules.Values];
        if (!Unchanged())
        {
            throw new IOException("Candidate membership changed.");
        }
    }

    internal CandidateModule[] Modules { get; }
    internal MembershipProposal Proposal { get; }

    internal bool Unchanged()
    {
        _policy.Root.RequireInventory(_registration.Domain, _policy.Declarations.Inputs);
        return Proposal.Unchanged() && Modules.All(module => module.Build.Snapshot.Unchanged() &&
            _policy.Inspect(module.Request) is PolicyReviewed { Authority: AuthorityTier.Local });
    }
}
