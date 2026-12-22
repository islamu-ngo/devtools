using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Policy;

/// <summary>Read a bounded static snapshot. No project evaluation, native discovery or membership inference.</summary>
[SupportedOSPlatform("linux")]
public sealed class PolicyReader(HostRestrictions host, TimeProvider clock)
{
    public PolicySnapshot Read(RepositoryRoot root, PolicyLocation? location) =>
        ReadSnapshot(root: root, location: location, hostFingerprint: null, execution: null);

    internal PolicySnapshot ReadSnapshot(RepositoryRoot root, PolicyLocation? location, PolicyFingerprint? hostFingerprint,
        ExecutionHost? execution)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(clock);
        if (root.Identity != host.Binding.RootIdentity ||
            (location is not null && location.IsProtected != (host.Binding.Authority == AuthorityTier.Protected)))
        {
            throw new UnauthorizedAccessException("Repository or policy tier does not match the host.");
        }

        DeclarationSnapshot snapshot = root.Capture();
        PolicyFile? approval = location is null ? null : root.ReadApproval(location);
        RepositoryPolicy declarations;
        ExternalApproval? review;
        try
        {
            declarations = CatalogReader.Read(
                repository: snapshot.Repository.Content, requirements: snapshot.Requirements.Content);
            review = approval is null ? null : ApprovalReader.Read(approval.Content);
        }
        catch (JsonException)
        {
            throw new InvalidDataException("A declaration or external record is invalid.");
        }

        if (host.Binding.Repository != declarations.Catalog.Repository)
        {
            throw new UnauthorizedAccessException("Foreign repository declaration.");
        }
        var custody = new PolicyCustody(
            root: root,
            location: location,
            host: hostFingerprint,
            repository: new PolicyFingerprint(Status: snapshot.Repository.Status, Digest: declarations.Digests.Repository),
            requirements: new PolicyFingerprint(Status: snapshot.Requirements.Status, Digest: declarations.Digests.Requirements),
            approval: approval is null ? null : new PolicyFingerprint(
                Status: approval.Status, Digest: review?.RecordDigest ?? throw new InvalidDataException("Missing approval digest.")));
        if (custody.Check() is not null)
        {
            throw new IOException("The policy generation changed during capture.");
        }

        var resolver = new PolicyResolver(repository: declarations, host: host, approval: review);
        return new PolicySnapshot(declarations: declarations, resolver: resolver, clock: clock, custody: custody)
        {
            Execution = execution, Producer = host.Binding.Producer, Approval = review,
        };
    }
}
