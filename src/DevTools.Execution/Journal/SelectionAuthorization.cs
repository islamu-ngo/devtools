using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Core.Selection;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Journal;

/// <summary>A selection may be requested repeatedly. Its effects and observations belong to one invocation.</summary>
internal sealed record SelectionAuthorization(Guid Invocation, string Reference, string Purpose, string Subject,
    string Configuration, int OwnerCount, SelectionCommitment Commitment, string ReviewedBindings)
{
    internal static SelectionAuthorization Create(ResolvedRequest request, IEnumerable<NativeBinding> approved) =>
        new(Invocation: Guid.NewGuid(), Reference: request.Reference.ToString(),
            Purpose: request.Plan.Selected.Operation.ToString(), Subject: request.Plan.Selected.Subject.Id,
            Configuration: request.Plan.Selected.Key.Value, OwnerCount: request.Plan.Owners.Length,
            Commitment: SelectionCommitment.Capture(request),
            ReviewedBindings: MembershipDocument.BindingDigest(
                approved.Where(binding => request.Plan.Owners.Contains(binding.Observation.Module))).Hex);

    internal bool IsValidFor(string moduleSelection, RequiredLabel[]? obligations) =>
        Invocation != Guid.Empty && OwnerCount is > 0 and <= 64 && Sha256Digest.TryParse(ReviewedBindings, out _) &&
        Purpose is nameof(OperationKey.Test) or nameof(OperationKey.Verify) &&
        IdentifierRules.IsQualified(Subject) && ConfigurationKey.TryCreate(Configuration, out _) &&
        SelectionReference.TryParse(Reference, out _) && Reference != moduleSelection &&
        obligations is { Length: > 0 } && obligations.All(label => label is not null && label.Valid()) &&
        obligations.Distinct().Count() == obligations.Length;

    internal bool Covers(RunIntent intent, IEnumerable<ProofEdge> observed,
        (ConfiguredModule Owner, ResourceKey? Solution)? onlyBuild = null)
    {
        ResourceKind kind = Purpose == nameof(OperationKey.Verify) ? ResourceKind.Capability : ResourceKind.Suite;
        return ResourceKey.TryCreate(intent.Repository, kind, Subject, out var subject) &&
            ConfigurationKey.TryCreate(Configuration, out var configuration) &&
            Sha256Digest.TryParse(intent.Declarations, out var declarations) &&
            Sha256Digest.TryParse(intent.Policy, out var policy) &&
            SelectionReference.TryParse(Reference, out var reference) &&
            Commitment.MatchesVerified(reference: reference, generation: new SelectionGeneration(declarations, policy),
                subject: subject, configuration: configuration, observations: observed, ownerCount: OwnerCount, onlyBuild: onlyBuild);
    }
}
