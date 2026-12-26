using System.Runtime.Versioning;
using DevTools.Core.Evidence;
using DevTools.Core.Execution;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Evidence;
using DevTools.Execution.Journal;
using DevTools.Execution.Operations;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Membership;

/// <summary>Reuse the admitted launch path under one lease. No discovery until every build has settled.</summary>
[SupportedOSPlatform("linux")]
internal sealed class ModuleRun(PolicySnapshot policy, ExecutionHost host, TimeProvider clock)
{
    private readonly long _start = clock.GetTimestamp();
    private OperationDispatch? _active;
    private int _completed;
    private int _assertions;
    private int _passed;

    internal ExecutionResult Interrupted(ExecutionOutcome reason) =>
        Aggregate(_active?.Result is { Run: not null } result ? result : new ExecutionResult(reason));

    internal async Task<ExecutionResult> RunAsync(CancellationToken cancellation, ResolvedRequest? suite = null)
    {
        var domain = new CandidateDomain(policy, host, focus: suite?.Plan);
        IReadOnlyList<NativeBinding> approved = [];
        if (suite is not null && (!domain.Proposal.Reviewed(out approved) || !Ready()))
        {
            return new ExecutionResult(ExecutionOutcome.Unavailable);
        }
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
                Mapping = policy.Declarations.Traits,
                Observations = observations,
                FinalProposal = suite is null && module == domain.Modules[^1] ? domain.Proposal : null,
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
        if (suite is null)
        {
            throw new InvalidDataException("Missing final proposal.");
        }
        SelectionFreeze? frozen = SelectionFreeze.Admit(required: suite.Plan.Edges,
            approved: approved, discovered: observations.Bindings);
        if (frozen is null || !Ready() || !domain.Unchanged())
        {
            return Aggregate(new ExecutionResult(ExecutionOutcome.Drift));
        }
        var publications = new HashSet<Guid>();
        if (!RunStore.Reconciled(host.Store, publications))
        {
            return Aggregate(new ExecutionResult(ExecutionOutcome.Unresolved));
        }
        // Materialize every command before releasing even the first batch.
        NativeSuite[] assertions = [.. batch.Select(item => new NativeSuite(module: item.Discovery, frozen: frozen,
            selection: suite.Reference, publications: publications))];
        for (int i = 0; i < batch.Count; i++)
        {
            (CandidateModule module, NativeDiscovery discovery) = batch[i];
            _active = Dispatch(module, discovery, assertions[i]);
            await _active.ExecuteAsync(deadline.Token);
            ExecutionResult result = _active.Result;
            _assertions += result.OperationsStarted;
            if (result is not { Outcome: ExecutionOutcome.Passed, Sealed: true, Started: true })
            {
                return Aggregate(result);
            }
            _passed += assertions[i].Intent.Uids.Length;
            if (i == batch.Count - 1)
            {
                return Aggregate(result);
            }
            _completed++;
            _active = null;
        }
        throw new InvalidDataException("Missing required suite execution.");

        bool Ready() => suite is null || policy.Inspect(suite) is PolicyReviewed { Authority: AuthorityTier.Local };

        OperationDispatch Dispatch(CandidateModule module, NativeDiscovery? discovery, NativeSuite? assertion = null) =>
            new(snapshot: policy, host: host, request: module.Request, build: module.Build, clock: clock,
                discovery: discovery, suite: assertion)
            {
                // Seal the reviewed parent before discovery is reconciled. The later batch carries its own claim.
                AuthorizedSuite = assertion is null ? suite?.Reference : null,
                DomainCheck = () => Ready() && domain.Unchanged() && batch.All(item => item.Discovery.Unchanged()),
            };
    }

    private ExecutionResult Aggregate(ExecutionResult result) => result with
    {
        OperationsStarted = _completed + result.OperationsStarted,
        AssertionBatches = _assertions,
        PassedObservations = _passed,
        ElapsedMilliseconds = (long)clock.GetElapsedTime(_start).TotalMilliseconds,
    };
}
