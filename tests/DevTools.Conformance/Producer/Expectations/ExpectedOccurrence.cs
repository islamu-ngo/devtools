using System.Collections.Immutable;

namespace DevTools.Conformance.Producer.Expectations;

internal sealed record ExpectedOccurrence(
    string Occurrence,
    string Method,
    ImmutableArray<AttemptOutcome> Bodies,
    Conclusion Conclusion);
