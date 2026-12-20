using System.Collections.Frozen;
using System.Globalization;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Documents;

namespace DevTools.Execution.Policy;

internal static class ApprovalReader
{
    internal static ExternalApproval Read(ReadOnlyMemory<byte> content)
    {
        ApprovalDocument record = PolicyDocument.Read(bytes: content, contract: PolicyJsonContext.Default.ApprovalDocument);
        if (record.SchemaVersion != 1 ||
            !TrustedBase.TryCreate(reference: record.BaseReference, revision: record.BaseRevision, identity: out var identity) ||
            !ProducerKey.TryCreate(value: record.Producer, key: out var producer))
        {
            throw new JsonException("Invalid approval binding.");
        }

        var configurations = record.Configurations.Select(DeclarationKeys.Configuration).ToFrozenSet();
        if (configurations.Count == 0 || configurations.Count != record.Configurations.Length)
        {
            throw new JsonException("Invalid approval configurations.");
        }

        return new ExternalApproval
        {
            RecordDigest = Sha256Digest.Compute(content.Span),
            Binding = new PolicyBinding
            {
                Authority = record.Authority switch
                {
                    "protected" => AuthorityTier.Protected,
                    "local" => AuthorityTier.Local,
                    _ => throw new JsonException("Unknown authority."),
                },
                Repository = new DeclarationKeys(record.Repository).Resource(kind: ResourceKind.Repository, id: record.Repository),
                RootIdentity = Digest(record.RootIdentity),
                Base = identity,
                Reviewer = DeclarationKeys.Owner(record.Reviewer),
                Producer = producer,
            },
            Declarations = new DeclarationDigests(
                Repository: Digest(record.RepositoryDigest),
                Requirements: Digest(record.RequirementsDigest)),
            MembershipDigest = Digest(record.MembershipDigest),
            Configurations = configurations,
            ValidFrom = Utc(record.ValidFrom),
            ValidUntil = Utc(record.ValidUntil),
            RevocationChecked = Utc(record.RevocationChecked),
        };
    }

    private static Sha256Digest Digest(string text) =>
        Sha256Digest.TryParse(text: text, digest: out var digest)
            ? digest
            : throw new JsonException("Malformed policy digest.");

    private static DateTimeOffset Utc(string text) =>
        DateTimeOffset.TryParseExact(text, "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var instant)
            ? instant
            : throw new JsonException("Expected a UTC timestamp.");
}
