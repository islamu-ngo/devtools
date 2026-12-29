using System.ComponentModel;
using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Execution;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Builds;
using DevTools.Execution.Custody;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Operations;

/// <summary>Resolve once, then revalidate the exact approved operation under the shared machine lease.</summary>
[SupportedOSPlatform("linux")]
public sealed class LocalExecution
{
    private readonly IHostCustody _custody;
    private readonly TimeProvider _clock;

    public LocalExecution(TimeProvider clock) : this(clock: clock, custody: new LinuxCustody()) { }

    internal LocalExecution(TimeProvider clock, IHostCustody custody)
    {
        _clock = clock;
        _custody = custody;
    }

    public async Task<ExecutionResult> CompareAsync(string? repository, CancellationToken cancellation)
    {
        ModuleRun? comparison = null;
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (IsAutomation())
            {
                return new ExecutionResult(ExecutionOutcome.Unavailable);
            }
            PolicySnapshot snapshot = new LocalProvisioning(_clock).Inspect(
                invocationDirectory: Environment.CurrentDirectory, requested: repository);
            if (snapshot.Execution is not { Comparison: not null } host ||
                snapshot.InspectDeclarations() is not PolicyReviewed { Authority: AuthorityTier.Local })
            {
                return new ExecutionResult(ExecutionOutcome.Unavailable);
            }
            using IDisposable? lease = _custody.TryAcquire(host.Store, snapshot.Declarations.Limits);
            if (lease is null)
            {
                return new ExecutionResult(ExecutionOutcome.Busy);
            }
            if (!VerifiedHistory.Reconciled(host.Store))
            {
                return new ExecutionResult(ExecutionOutcome.Unresolved);
            }
            comparison = new ModuleRun(snapshot, host, _clock);
            return await comparison.RunAsync(cancellation);
        }
        catch (OperationCanceledException)
        {
            ExecutionOutcome reason = cancellation.IsCancellationRequested ? ExecutionOutcome.Cancelled : ExecutionOutcome.TimedOut;
            return comparison?.Interrupted(reason) ?? new ExecutionResult(reason);
        }
        catch (Exception error) when (IsAdmissionFailure(error))
        {
            return comparison?.Interrupted(ExecutionOutcome.Unavailable) ?? new ExecutionResult(ExecutionOutcome.Unavailable);
        }
    }

    private static bool IsAutomation() => Environment.GetEnvironmentVariable("GITHUB_ACTIONS") is not null ||
        Environment.GetEnvironmentVariable("CI") is not null;

    private static bool IsAdmissionFailure(Exception error) => error is IOException or UnauthorizedAccessException or
        JsonException or Win32Exception or TimeoutException or InvalidDataException;

    public async Task<ExecutionResult> RunAsync(string? repository, SubjectSelector subject,
        Func<ResourceCatalog, SelectionConstraints?> bind, Action<ExecutionResult> requireVerificationCapacity,
        CancellationToken cancellation, SelectionReference? expected = null)
    {
        ArgumentNullException.ThrowIfNull(bind);
        ArgumentNullException.ThrowIfNull(requireVerificationCapacity);
        OperationDispatch? dispatch = null;
        ModuleRun? suite = null;
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (IsAutomation())
            {
                return new ExecutionResult(ExecutionOutcome.Unavailable);
            }
            var source = new LocalProvisioning(_clock);
            PolicySnapshot snapshot = source.Inspect(invocationDirectory: Environment.CurrentDirectory, requested: repository);
            if (subject.Operation is not (OperationKey.Build or OperationKey.Audit or OperationKey.Test or OperationKey.Verify) ||
                (expected.HasValue && subject.Operation != OperationKey.Verify) ||
                bind(snapshot.Declarations.Catalog) is not SelectionConstraints constraints)
            {
                return new ExecutionResult(ExecutionOutcome.InvalidSelection);
            }
            SelectionDecision selection = snapshot.Selection.Resolve(new SelectionRequest
            {
                Subject = subject, Strength = SelectionStrength.Verified, Constraints = constraints,
            }, subject.Operation == OperationKey.Verify ? snapshot.Declarations.Catalog.Resources.Keys.ToHashSet() : null);
            if (selection is not ResolvedRequest request || !request.Plan.SupportsLocalExecution)
            {
                return new ExecutionResult(ExecutionOutcome.InvalidSelection)
                {
                    Problem = subject.Operation == OperationKey.Verify ? selection as SelectionProblem : null,
                };
            }
            if (expected is { } pin && pin != request.Reference)
            {
                return new ExecutionResult(ExecutionOutcome.Drift);
            }
            PolicyDecision decision = snapshot.Prerequisites(request);
            if (subject.Operation == OperationKey.Verify && decision is PolicyBlocked
                { Configuration: not null, Reason: PolicyIssue.UnapprovedConfiguration or PolicyIssue.EffectDenied or
                    PolicyIssue.UnregisteredBuild or PolicyIssue.UnsupportedBuild or PolicyIssue.MissingBuild } blocked)
            {
                return new ExecutionResult(ExecutionOutcome.Unavailable)
                {
                    Request = request, Requirements = snapshot.Declarations.Requirements, Blocked = blocked,
                };
            }
            if (snapshot.Execution is not { } host || decision is not PolicyReviewed { Authority: AuthorityTier.Local })
            {
                return new ExecutionResult(ExecutionOutcome.Unavailable);
            }
            using IDisposable? lease = _custody.TryAcquire(host.Store, snapshot.Declarations.Limits);
            if (lease is null)
            {
                return new ExecutionResult(ExecutionOutcome.Busy);
            }
            if (!VerifiedHistory.Reconciled(host.Store))
            {
                return new ExecutionResult(ExecutionOutcome.Unresolved);
            }
            ConfigurationRow row = request.Plan.Selected;
            if (row.Operation is OperationKey.Test or OperationKey.Verify)
            {
                if (request.Plan.Owners.IsEmpty ||
                    snapshot.Prerequisites(request) is not PolicyReviewed
                        { Authority: AuthorityTier.Local, Membership: MembershipKnowledge.Reviewed })
                {
                    return new ExecutionResult(ExecutionOutcome.Unavailable);
                }
                if (row.Operation == OperationKey.Verify)
                {
                    // Budget the same resolved request that will execute, never a separate preview.
                    requireVerificationCapacity(new ExecutionResult(ExecutionOutcome.Unavailable)
                    {
                        Request = request, Requirements = snapshot.Declarations.Requirements,
                    });
                }
                suite = new ModuleRun(snapshot, host, _clock, suite: request);
                return await suite.RunAsync(cancellation);
            }
            SdkBuild? build = null;
            if (row.Operation == OperationKey.Build)
            {
                if (request.Plan.BuildRoots.Length != 1 || !host.Builds.TryGetValue(row.Key, out var registration) ||
                    !snapshot.Declarations.Effects[row.Key].SetEquals([PlannedEffect.Build]))
                {
                    return new ExecutionResult(ExecutionOutcome.Unavailable);
                }
                build = new SdkBuild(policy: snapshot, plan: request.Plan, registration: registration);
            }
            dispatch = new OperationDispatch(snapshot: snapshot, host: host, request: request, build: build, clock: _clock);
            var graph = new ExecutionGraph(cancellation);
            string target = $"{row.Operation}:{request.Reference}";
            graph.Add(target, [], async () =>
            {
                await dispatch.ExecuteAsync(cancellation);
                return dispatch.Result.Outcome;
            });
            ExecutionOutcome outcome = await graph.RunAsync(target);
            return dispatch.Result with { Outcome = outcome };
        }
        catch (OperationCanceledException)
        {
            ExecutionOutcome reason = cancellation.IsCancellationRequested ? ExecutionOutcome.Cancelled : ExecutionOutcome.TimedOut;
            return suite?.Interrupted(reason) ?? (dispatch?.Result.Run is not null ? dispatch.Result : new ExecutionResult(reason));
        }
        catch (Exception error) when (IsAdmissionFailure(error))
        {
            return suite?.Interrupted(ExecutionOutcome.Unavailable) ?? dispatch?.Result ?? new ExecutionResult(ExecutionOutcome.Unavailable);
        }
    }
}
