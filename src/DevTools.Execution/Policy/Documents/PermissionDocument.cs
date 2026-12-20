using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record PermissionDocument(string Configuration, ImmutableArray<string> Effects);
