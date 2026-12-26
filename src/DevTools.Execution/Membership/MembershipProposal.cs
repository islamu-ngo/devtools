using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Documents;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Membership;

[SupportedOSPlatform("linux")]
internal sealed class MembershipProposal
{
    private readonly PolicySnapshot _policy;
    private readonly PolicyLocation _location;
    private readonly PolicyFile? _local;
    private readonly PolicyFile? _reference;
    private readonly MembershipDocument? _approved;

    internal MembershipProposal(PolicySnapshot policy, PolicyLocation location, bool initial)
    {
        _policy = policy;
        _location = location;
        _local = policy.Root.ReadMembership();
        _reference = policy.Root.ReadExternal(location, "membership.json");
        string repository = policy.Declarations.Catalog.Repository.Id;
        if (_local is not null)
        {
            _ = MembershipDocument.Read(_local.Content, repository);
        }
        if (initial != (_reference is null) || (initial && _local is not null))
        {
            throw new InvalidDataException("Missing or unexpected membership reference.");
        }
        if (_reference is not null)
        {
            if (Digest(_reference) != policy.Approval?.MembershipDigest)
            {
                throw new InvalidDataException("Unapproved membership reference.");
            }
            _approved = MembershipDocument.Read(_reference.Content, repository);
        }
    }

    internal bool Unchanged() => Same(_local, _policy.Root.ReadMembership()) &&
        Same(_reference, _policy.Root.ReadExternal(_location, "membership.json"));

    internal bool Reviewed() => Reviewed(out _);

    internal bool Reviewed(out IReadOnlyList<NativeBinding> bindings)
    {
        bindings = [];
        if (_local is null || _approved is null || Digest(_local) != Digest(_reference))
        {
            return false;
        }
        _ = MembershipDocument.Read(_local.Content, _policy.Declarations.Catalog.Repository.Id, out var observations);
        var expected = MembershipDocument.From(_policy.Declarations, _policy.Producer, observations);
        byte[] content = JsonSerializer.SerializeToUtf8Bytes(expected, PolicyJsonContext.Default.MembershipDocument);
        if (!observations.Covers(_policy.Declarations.Catalog) || _local.Content.Length != content.Length + 1 ||
            _local.Content.Span[^1] != '\n' || !_local.Content.Span[..^1].SequenceEqual(content) || !Unchanged())
        {
            return false;
        }
        bindings = [.. observations.Bindings];
        return true;
    }

    internal ComparisonSummary Publish(MembershipComparison observations, string destination)
    {
        var proposed = MembershipDocument.From(_policy.Declarations, _policy.Producer, observations);
        byte[] content = JsonSerializer.SerializeToUtf8Bytes(proposed, PolicyJsonContext.Default.MembershipDocument);
        if (content.Length >= PolicyDocument.MaximumBytes)
        {
            throw new InvalidDataException("Oversized membership proposal.");
        }
        byte[] bytes = [.. content, (byte)'\n'];
        Sha256Digest digest = Sha256Digest.Compute(bytes);
        bool covers = observations.Covers(_policy.Declarations.Catalog);
        bool localMatches = Digest(_local) == digest;
        ComparisonState state = _approved is null ? ComparisonState.Initial
            : covers && localMatches && Digest(_reference) == digest ? ComparisonState.Unchanged : ComparisonState.Changed;
        MemberDocument[] original = _approved?.Members ?? [];
        var delta = new MembershipDelta(
            SchemaVersion: 1, State: JsonNamingPolicy.CamelCase.ConvertName(state.ToString()), Proposal: digest.Hex,
            Reference: Digest(_reference)?.Hex, Local: Digest(_local)?.Hex, ObligationsMatch: covers, LocalMatches: localMatches,
            Added: [.. proposed.Members.Except(original)], Removed: [.. original.Except(proposed.Members)],
            PreviousClaims: _approved?.Claims ?? [], CurrentClaims: proposed.Claims);
        DurableFiles.Publish(destination, "membership.json", bytes);
        Sha256Digest changes = DurableFiles.Publish(destination, "changes.json", delta, ExecutionJsonContext.Default.MembershipDelta);
        return new ComparisonSummary(State: state, Proposal: digest, Added: delta.Added.Length,
            Removed: delta.Removed.Length, ObligationsMatch: covers, LocalMatches: localMatches) { Changes = changes };
    }

    private static Sha256Digest? Digest(PolicyFile? file) => file is null ? null : Sha256Digest.Compute(file.Content.Span);

    private static bool Same(PolicyFile? before, PolicyFile? after) => before is null ? after is null :
        after is not null && before.Status.SameVersion(after.Status) && before.Content.Span.SequenceEqual(after.Content.Span);
}
