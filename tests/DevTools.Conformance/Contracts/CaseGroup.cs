using System.Collections.Immutable;

namespace DevTools.Conformance.Contracts;

internal sealed record CaseGroup(
    string Namespace,
    string ClassName,
    ImmutableDictionary<string, string> Cases);
