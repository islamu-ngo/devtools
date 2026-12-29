using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Operations;

public sealed record ExecutionResult(ExecutionOutcome Outcome)
{
    public Version? Sdk { get; internal init; }
    public Sha256Digest Output { get; internal init; }
    public ResolvedRequest? Request { get; internal init; }
    public RequirementSet? Requirements { get; internal init; }
    public PolicyBlocked? Blocked { get; internal init; }
    public SelectionProblem? Problem { get; internal init; }
    public RunKey? Run { get; internal init; }
    public bool Started { get; internal init; }
    public int OperationsStarted { get; internal init; }
    public int AssertionBatches { get; internal init; }
    public int DiscoveriesCompleted { get; internal init; }
    public int PassedObservations { get; internal init; }
    public ComparisonSummary? Comparison { get; internal init; }
    public bool Sealed { get; internal init; }
    public long ElapsedMilliseconds { get; internal init; }
    internal RunStore? Evidence { get; init; }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    public void RecordDeliveryFailure()
    {
        if (Sealed)
        {
            Evidence?.RecordDeliveryFailure();
        }
    }
}
