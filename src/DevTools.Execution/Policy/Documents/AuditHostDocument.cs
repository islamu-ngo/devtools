using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record AuditHostDocument(
    string Store, string BubblewrapSha256, bool DelegatedCgroup, ImmutableArray<AuditDocument> Checks);
