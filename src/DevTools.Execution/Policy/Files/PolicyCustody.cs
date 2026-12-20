using System.Runtime.Versioning;
using DevTools.Core.Policy;

namespace DevTools.Execution.Policy.Files;

/// <summary>Reopen through the same trusted roots, never through locations from a declaration.</summary>
[SupportedOSPlatform("linux")]
internal sealed class PolicyCustody(
    RepositoryRoot root,
    PolicyLocation? location,
    PolicyFingerprint repository,
    PolicyFingerprint requirements,
    PolicyFingerprint? approval)
{
    internal PolicyIssue? Check()
    {
        DeclarationSnapshot current = root.Capture();
        if (!repository.Matches(current.Repository) || !requirements.Matches(current.Requirements))
        {
            return PolicyIssue.DeclarationDrift;
        }

        PolicyFile? external = location is null ? null : root.ReadApproval(location);
        bool matches = external is null ? approval is null : approval?.Matches(external) == true;
        return matches ? null : PolicyIssue.SelectionDrift;
    }
}
