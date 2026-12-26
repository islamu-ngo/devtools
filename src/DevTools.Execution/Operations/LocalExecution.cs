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
            if (!RunStore.Reconciled(host.Store))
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
        catch (Exception error) when (IsRefusal(error))
        {
            return comparison?.Interrupted(ExecutionOutcome.Unavailable) ?? new ExecutionResult(ExecutionOutcome.Unavailable);
        }
    }

    private static bool IsAutomation() => Environment.GetEnvironmentVariable("GITHUB_ACTIONS") is not null ||
        Environment.GetEnvironmentVariable("CI") is not null;

    private static bool IsRefusal(Exception error) => error is IOException or UnauthorizedAccessException or JsonException or
        ArgumentException or InvalidOperationException or Win32Exception or TimeoutException or NotSupportedException or InvalidDataException;

    public async Task<ExecutionResult> RunAsync(string? repository, SubjectSelector subject,
        Func<ResourceCatalog, SelectionConstraints?> bind, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(bind);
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
            if (subject.Operation is not (OperationKey.Build or OperationKey.Audit or OperationKey.Test) ||
                bind(snapshot.Declarations.Catalog) is not SelectionConstraints constraints ||
                snapshot.Selection.Resolve(new SelectionRequest
                {
                    Subject = subject, Strength = SelectionStrength.Verified, Constraints = constraints,
                }) is not ResolvedRequest { Plan.Rows.Length: 1 } request)
            {
                return new ExecutionResult(ExecutionOutcome.InvalidSelection);
            }
            if (snapshot.Execution is not { } host ||
                snapshot.Inspect(request) is not PolicyReviewed { Authority: AuthorityTier.Local })
            {
                return new ExecutionResult(ExecutionOutcome.Unavailable);
            }
            using IDisposable? lease = _custody.TryAcquire(host.Store, snapshot.Declarations.Limits);
            if (lease is null)
            {
                return new ExecutionResult(ExecutionOutcome.Busy);
            }
            if (!RunStore.Reconciled(host.Store))
            {
                return new ExecutionResult(ExecutionOutcome.Unresolved);
            }
            ConfigurationRow row = request.Plan.Selected;
            if (row.Operation == OperationKey.Test)
            {
                if (host.Comparison is not { Initial: false } ||
                    !snapshot.Declarations.Effects[row.Key].SetEquals([PlannedEffect.Build, PlannedEffect.Discover, PlannedEffect.Assert]))
                {
                    return new ExecutionResult(ExecutionOutcome.Unavailable);
                }
                suite = new ModuleRun(snapshot, host, _clock);
                ExecutionResult result = await suite.RunAsync(cancellation: cancellation, suite: request);
                return result with { Request = request };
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
            await dispatch.ExecuteAsync(cancellation);
            return dispatch.Result;
        }
        catch (OperationCanceledException)
        {
            ExecutionOutcome reason = cancellation.IsCancellationRequested ? ExecutionOutcome.Cancelled : ExecutionOutcome.TimedOut;
            return suite?.Interrupted(reason) ?? (dispatch?.Result.Run is not null ? dispatch.Result : new ExecutionResult(reason));
        }
        catch (Exception error) when (IsRefusal(error))
        {
            return suite?.Interrupted(ExecutionOutcome.Unavailable) ?? dispatch?.Result ?? new ExecutionResult(ExecutionOutcome.Unavailable);
        }
    }
}
