using DevTools.Witness;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Alpha;

[NotInParallel]
public sealed class HistoryCases
{
    private static TrialScenario Scenario => Environment.GetEnvironmentVariable("DEVTOOLS_TRIAL") switch
    {
        nameof(TrialScenario.Clean) => TrialScenario.Clean,
        nameof(TrialScenario.RetryOnce) => TrialScenario.RetryOnce,
        nameof(TrialScenario.RetryTwice) => TrialScenario.RetryTwice,
        nameof(TrialScenario.Override) => TrialScenario.Override,
        nameof(TrialScenario.Suppress) => TrialScenario.Suppress,
        _ => throw new InvalidOperationException("No reviewed synthetic scenario."),
    };

    [Test, Retry(2), Property("Claim", "original"), Property("Lane", "pure")]
    public async Task OriginalAttemptAsync()
    {
        int failures = Scenario switch
        {
            TrialScenario.RetryOnce => 1,
            TrialScenario.RetryTwice => 2,
            _ => 0,
        };
        int attempt = TestContext.Current?.Execution.CurrentRetryAttempt
            ?? throw new InvalidOperationException("No test execution context.");
        BodyWitness.Record(occurrence: "OriginalAttempt", outcome: attempt < failures ? BodyOutcome.Failed : BodyOutcome.Passed);
        await Assert.That(attempt).IsGreaterThanOrEqualTo(failures);
    }

    [Test, Property("Claim", "sentinel"), Property("Lane", "pure")]
    public void Excluded() => BodyWitness.Record(occurrence: nameof(Excluded), outcome: BodyOutcome.Passed);

    [Test, Property("Claim", "override")]
    public async Task OverrideCandidateAsync()
    {
        bool fail = Scenario == TrialScenario.Override;
        BodyWitness.Record(occurrence: "OverrideCandidate", outcome: fail ? BodyOutcome.Failed : BodyOutcome.Passed);
        await Assert.That(fail).IsFalse();
    }

    [Test, Property("Claim", "hidden")]
    public void HiddenResult()
    {
        BodyWitness.Record(occurrence: nameof(HiddenResult), outcome: BodyOutcome.Passed);
        if (Scenario == TrialScenario.Suppress)
        {
            TestContext context = TestContext.Current ?? throw new InvalidOperationException("No test execution context.");
            context.Execution.ReportResult = false;
        }
    }

    [Test, Skip("Synthetic omission"), Property("Claim", "skip")]
    public void NotRun() => BodyWitness.Record(occurrence: nameof(NotRun), outcome: BodyOutcome.Passed);

    [Test, Property("Claim", "cancel")]
    public void Interrupted()
    {
        BodyWitness.Record(occurrence: nameof(Interrupted), outcome: BodyOutcome.Cancelled);
        throw new OperationCanceledException("Synthetic interruption.");
    }

    [Test, Property("Claim", "cooperative")]
    public void CooperativeCancellation()
    {
        TestContext context = TestContext.Current ?? throw new InvalidOperationException("No test execution context.");
        context.Execution.Cancel();
        CancellationToken cancellation = context.Execution.CancellationToken;
        if (!cancellation.IsCancellationRequested)
        {
            throw new InvalidOperationException("The test did not observe cancellation.");
        }

        BodyWitness.Record(occurrence: nameof(CooperativeCancellation), outcome: BodyOutcome.Cancelled);
        cancellation.ThrowIfCancellationRequested();
    }

    [After(Test)]
    public void ReplaceFailure(TestContext context)
    {
        if (Scenario == TrialScenario.Override)
        {
            context.Execution.OverrideResult(state: TestState.Passed, reason: "Synthetic post-assertion override.");
        }
    }
}
