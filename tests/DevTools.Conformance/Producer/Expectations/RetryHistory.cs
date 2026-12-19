using System.Collections.Immutable;

namespace DevTools.Conformance.Producer.Expectations;

internal sealed record RetryHistory(Scenario Scenario, ImmutableArray<AttemptOutcome> Bodies, Conclusion Conclusion);
