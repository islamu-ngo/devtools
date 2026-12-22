using System.Runtime.Versioning;
using DevTools.Core.Execution;
using DevTools.Core.Membership;
using DevTools.Execution.Operations;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Membership;

/// <summary>Reuse the admitted launch path under one lease. No discovery until every build has settled.</summary>
[SupportedOSPlatform("linux")]
internal sealed class ComparisonRun(PolicySnapshot policy, ExecutionHost host, TimeProvider clock)
{
    private readonly long _start = clock.GetTimestamp();
    private OperationDispatch? _active;
    private int _completed;

    internal ExecutionResult Interrupted(ExecutionOutcome reason) =>
        Aggregate(_active?.Result is { Run: not null } result ? result : new ExecutionResult(reason));

    internal async Task<ExecutionResult> RunAsync(CancellationToken cancellation)
    {
        var domain = new CandidateDomain(policy, host);
        var batch = new List<(CandidateModule Module, NativeDiscovery Discovery)>();
        var observations = new MembershipComparison();
        using var limit = new CancellationTokenSource(policy.Declarations.Limits.Timeout, clock);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellation);
        foreach (CandidateModule module in domain.Modules)
        {
            _active = Dispatch(module, discovery: null);
            await _active.ExecuteAsync(deadline.Token);
            if (_active.Result is not { Outcome: ExecutionOutcome.Passed, Sealed: true, Started: true, Run: { } buildRun } ||
                _active.Runtime is null || _active.Entry is null)
            {
                return Aggregate(_active.Result);
            }
            batch.Add((module, new NativeDiscovery(entry: _active.Entry, output: _active.Runtime, owner: module.Owner)
            {
                BuildRun = buildRun,
                Observations = observations,
                FinalProposal = module == domain.Modules[^1] ? domain.Proposal : null,
            }));
            _completed++;
            _active = null;
        }

        foreach (var (module, discovery) in batch)
        {
            _active = Dispatch(module, discovery);
            await _active.ExecuteAsync(deadline.Token);
            ExecutionResult result = _active.Result;
            if (result is not { Outcome: ExecutionOutcome.Passed, Sealed: true, Started: true })
            {
                return Aggregate(result);
            }
            if (discovery.Summary is ComparisonSummary summary)
            {
                return Aggregate(result with
                {
                    Comparison = summary,
                    Outcome = summary.State switch
                    {
                        ComparisonState.Changed => ExecutionOutcome.Drift,
                        ComparisonState.Unchanged => ExecutionOutcome.Passed,
                        _ => ExecutionOutcome.Unavailable,
                    },
                });
            }
            _completed++;
            _active = null;
        }
        throw new InvalidDataException("Missing final proposal.");

        OperationDispatch Dispatch(CandidateModule module, NativeDiscovery? discovery) =>
            new(snapshot: policy, host: host, request: module.Request, build: module.Build, clock: clock, discovery: discovery)
            {
                DomainCheck = () => domain.Unchanged() && batch.All(item => item.Discovery.Unchanged()),
            };
    }

    private ExecutionResult Aggregate(ExecutionResult result) => result with
    {
        OperationsStarted = _completed + result.OperationsStarted,
        ElapsedMilliseconds = (long)clock.GetElapsedTime(_start).TotalMilliseconds,
    };
}
