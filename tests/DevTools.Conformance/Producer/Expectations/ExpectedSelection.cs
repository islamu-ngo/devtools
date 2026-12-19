using System.Collections.Immutable;

namespace DevTools.Conformance.Producer.Expectations;

internal sealed record ExpectedSelection(string Filter, ImmutableArray<string> Selected);
