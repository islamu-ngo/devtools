using System.Runtime.Versioning;
using DevTools.Core.Catalog;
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
internal sealed class ModuleRun(PolicySnapshot policy, ExecutionHost host, TimeProvider clock, ResolvedRequest? suite = null)
{
    private readonly long _start = clock.GetTimestamp();
    private OperationDispatch? _active;
    private int _completed;
    private int _assertions;
    private int _discoveries;
    private int _passed;

    internal ExecutionResult Interrupted(ExecutionOutcome reason) =>
        Project(Aggregate(_active?.Result is { Run: not null } result ? result : new ExecutionResult(reason)));

    internal async Task<ExecutionResult> RunAsync(CancellationToken cancellation) =>
        Project(await ExecuteAsync(cancellation));

    private async Task<ExecutionResult> ExecuteAsync(CancellationToken cancellation)
    {
        var domain = new CandidateDomain(policy, host, focus: suite?.Plan);
        IReadOnlyList<NativeBinding> approved = [];
        if (suite is not null && (!domain.Proposal.Reviewed(out approved) || !Ready()))
        {
            return new ExecutionResult(ExecutionOutcome.Unavailable);
        }
        var discoveries = new Dictionary<ConfiguredModule, NativeDiscovery>();
        var assertions = new Dictionary<ConfiguredModule, NativeSuite>();
        ComparisonSummary? comparison = null;
        SelectionAuthorization? authorization = suite is null ? null : SelectionAuthorization.Create(suite, approved);
        ComparisonScope? scopeBinding = suite is null ? domain.Proposal.Begin(domain.Modules.Length) : null;
        var publications = new List<FrozenDiscovery>();
        PriorAssertion? previous = null;
        var obligations = suite?.Plan.Edges.ToLookup(edge => edge.Observation.Module, RequiredLabel.From);
        var observations = new MembershipComparison();
        using var limit = new CancellationTokenSource(policy.Declarations.Limits.Timeout, clock);
        var graph = new ExecutionGraph(cancellation, limit.Token);
        // Each reference binds configuration, purpose, axes and input generation. Only dependencies
        // determine execution order; the last owner is the end of the admitted serial chain.
        string scope = authorization?.Reference ?? "compare";
        string Build(CandidateModule module) => $"build:{scope}:{module.Request.Reference}";
        string Discover(CandidateModule module) => $"discover:{scope}:{module.Request.Reference}";
        string AssertBatch(CandidateModule module) => $"assert:{scope}:{module.Request.Reference}";
        string barrier = $"freeze:{scope}";
        CandidateModule last = domain.Modules[^1];
        CandidateModule? prior = null;
        foreach (CandidateModule module in domain.Modules)
        {
            graph.Add(Build(module), prior is null ? [] : [Build(prior)], () => BuildAsync(module));
            graph.Add(Discover(module), prior is null ? [Build(last)] : [Discover(prior), Build(module)],
                () => DiscoverAsync(module));
            if (suite is not null)
            {
                graph.Add(AssertBatch(module), prior is null ? [barrier] : [barrier, AssertBatch(prior)],
                    () => AssertAsync(module));
            }
            prior = module;
        }
        if (suite is not null)
        {
            graph.Add(barrier, [.. domain.Modules.Select(Discover)], () => Task.FromResult(Freeze(suite)));
        }
        ExecutionOutcome outcome = await graph.RunAsync(suite is null ? Discover(last) : AssertBatch(last));
        var terminal = _active?.Result ?? new ExecutionResult(outcome);
        return Aggregate(terminal with { Outcome = outcome, Comparison = comparison });

        async Task<ExecutionOutcome> BuildAsync(CandidateModule module)
        {
            _active = Dispatch(module, discovery: null);
            await _active.ExecuteAsync(cancellation: cancellation, invocationDeadline: limit.Token);
            if (_active.Result.Outcome != ExecutionOutcome.Passed)
            {
                return _active.Result.Outcome;
            }
            if (_active.Result is not { Sealed: true, Started: true, Run: { } buildRun } ||
                _active.Runtime is null || _active.Entry is null)
            {
                return ExecutionOutcome.Unresolved;
            }
            discoveries.Add(module.Owner, new NativeDiscovery(entry: _active.Entry, output: _active.Runtime, owner: module.Owner)
            {
                BuildRun = buildRun,
                Mapping = policy.Declarations.Traits,
                Observations = observations,
                Publications = publications,
                FinalProposal = scopeBinding is not null && module == last ? (domain.Proposal, scopeBinding) : null,
            });
            return Advance();
        }

        async Task<ExecutionOutcome> DiscoverAsync(CandidateModule module)
        {
            NativeDiscovery discovery = discoveries[module.Owner];
            _active = Dispatch(module, discovery);
            await _active.ExecuteAsync(cancellation: cancellation, invocationDeadline: limit.Token);
            if (_active.Result.Outcome != ExecutionOutcome.Passed)
            {
                return _active.Result.Outcome;
            }
            if (!_active.Result.Sealed || !_active.Result.Started)
            {
                return ExecutionOutcome.Unresolved;
            }
            if (suite is null && module == last)
            {
                comparison = discovery.Summary ?? throw new InvalidDataException("Missing final proposal.");
                return comparison.State switch
                {
                    ComparisonState.Changed => ExecutionOutcome.Drift,
                    ComparisonState.Unchanged => ExecutionOutcome.Passed,
                    _ => ExecutionOutcome.Unavailable,
                };
            }
            _discoveries++;
            return Advance();
        }

        ExecutionOutcome Freeze(ResolvedRequest request)
        {
            SelectionFreeze? frozen = SelectionFreeze.Admit(required: request.Plan.Edges,
                approved: approved, discovered: observations.Bindings);
            if (frozen is null || !Ready() || !domain.Unchanged())
            {
                return ExecutionOutcome.Drift;
            }
            var reportIds = new HashSet<Guid>();
            if (!VerifiedHistory.Reconciled(host.Store, reportIds))
            {
                return ExecutionOutcome.Unresolved;
            }
            // Materialize every command before releasing even the first batch.
            FrozenDiscovery[] peers = [.. publications];
            foreach (CandidateModule module in domain.Modules)
            {
                assertions.Add(module.Owner, new NativeSuite(module: discoveries[module.Owner], frozen: frozen,
                    selection: request.Reference, frozenDiscoveries: peers, publications: reportIds));
            }
            return ExecutionOutcome.Passed;
        }

        async Task<ExecutionOutcome> AssertAsync(CandidateModule module)
        {
            NativeSuite assertion = assertions[module.Owner];
            _active = Dispatch(module, discoveries[module.Owner], assertion);
            try
            {
                await _active.ExecuteAsync(cancellation: cancellation, invocationDeadline: limit.Token);
            }
            finally
            {
                // A failed receipt write cannot undo a release. A blocked launcher alone is not a batch.
                _assertions += _active.Result.AssertionBatches;
            }
            ExecutionResult result = _active.Result;
            if (result.Outcome != ExecutionOutcome.Passed)
            {
                return result.Outcome;
            }
            if (!result.Sealed || !result.Started || result.Evidence?.SuccessorBinding is not { } binding)
            {
                return ExecutionOutcome.Unresolved;
            }
            previous = binding;
            _passed += assertion.Intent.Uids.Length;
            return module == last ? ExecutionOutcome.Passed : Advance();
        }

        ExecutionOutcome Advance()
        {
            _completed++;
            _active = null;
            return ExecutionOutcome.Passed;
        }

        bool Ready() => suite is null || policy.Inspect(suite) is PolicyReviewed { Authority: AuthorityTier.Local };

        OperationDispatch Dispatch(CandidateModule module, NativeDiscovery? discovery, NativeSuite? assertion = null) =>
            new(snapshot: policy, host: host, request: module.Request, build: module.Build, clock: clock,
                discovery: discovery, suite: assertion)
            {
                Authorization = authorization,
                Comparison = scopeBinding,
                Previous = previous,
                Obligations = obligations is null ? null : [.. obligations[module.Owner]],
                DomainCheck = () => Ready() && domain.Unchanged() && discoveries.Values.All(item => item.Unchanged()),
            };
    }

    private ExecutionResult Project(ExecutionResult result) => suite is null ? result :
        result with { Request = suite, Requirements = policy.Declarations.Requirements };

    private ExecutionResult Aggregate(ExecutionResult result) => result with
    {
        OperationsStarted = _completed + result.OperationsStarted,
        AssertionBatches = _assertions,
        DiscoveriesCompleted = _discoveries,
        PassedObservations = _passed,
        ElapsedMilliseconds = (long)clock.GetElapsedTime(_start).TotalMilliseconds,
    };
}
