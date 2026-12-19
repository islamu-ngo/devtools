using System.Collections.Immutable;

namespace DevTools.Conformance.Producer.Expectations;

internal sealed record ConsolidatedHistory(
    ImmutableArray<AttemptOutcome> Original,
    ImmutableArray<AttemptOutcome> Merged,
    Conclusion Conclusion);
