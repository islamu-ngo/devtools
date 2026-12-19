using System.Collections.Immutable;

namespace DevTools.Conformance.Producer.Expectations;

internal sealed record RowOrder(
    string Method,
    ImmutableArray<string> Forward,
    ImmutableArray<string> Reverse,
    Conclusion Conclusion);
