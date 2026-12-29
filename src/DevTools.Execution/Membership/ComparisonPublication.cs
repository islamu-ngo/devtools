using System.Text.Json;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Documents;

namespace DevTools.Execution.Membership;

/// <summary>One canonical projection for publication and for independent reconstruction from sealed inputs.</summary>
internal sealed record ComparisonPublication(byte[] Membership, byte[] Changes, ComparisonSummary Summary)
{
    internal static ComparisonPublication Create(RepositoryPolicy declarations, ProducerKey producer,
        MembershipComparison observations, ComparisonScope scope, MembershipDocument? approved)
    {
        var proposed = MembershipDocument.From(declarations, producer, observations);
        byte[] content = JsonSerializer.SerializeToUtf8Bytes(proposed, PolicyJsonContext.Default.MembershipDocument);
        if (content.Length >= PolicyDocument.MaximumBytes)
        {
            throw new InvalidDataException("Oversized membership proposal.");
        }
        byte[] bytes = [.. content, (byte)'\n'];
        Sha256Digest digest = Sha256Digest.Compute(bytes);
        bool covers = observations.Covers(declarations.Catalog);
        bool localMatches = scope.Local == digest.Hex;
        ComparisonState state = approved is null ? ComparisonState.Initial
            : covers && localMatches && scope.Reference == digest.Hex ? ComparisonState.Unchanged : ComparisonState.Changed;
        MemberDocument[] original = approved?.Members ?? [];
        var delta = new MembershipDelta(
            SchemaVersion: 1, State: JsonNamingPolicy.CamelCase.ConvertName(state.ToString()), Proposal: digest.Hex,
            Reference: scope.Reference, Local: scope.Local, ObligationsMatch: covers, LocalMatches: localMatches,
            Added: [.. proposed.Members.Except(original)], Removed: [.. original.Except(proposed.Members)],
            PreviousClaims: approved?.Claims ?? [], CurrentClaims: proposed.Claims);
        byte[] changes = JsonSerializer.SerializeToUtf8Bytes(delta, ExecutionJsonContext.Default.MembershipDelta);
        var summary = new ComparisonSummary(State: state, Proposal: digest, Added: delta.Added.Length,
            Removed: delta.Removed.Length, ObligationsMatch: covers, LocalMatches: localMatches)
        {
            Changes = Sha256Digest.Compute(changes),
        };
        return new ComparisonPublication(bytes, changes, summary);
    }
}
