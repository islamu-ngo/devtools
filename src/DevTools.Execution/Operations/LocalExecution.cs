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

    public async Task<ExecutionResult> RunAsync(string? repository, SubjectSelector subject,
        Func<ResourceCatalog, SelectionConstraints?> bind, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(bind);
        OperationDispatch? dispatch = null;
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") is not null ||
                Environment.GetEnvironmentVariable("CI") is not null)
            {
                return new ExecutionResult(ExecutionOutcome.Unavailable);
            }
            var source = new LocalProvisioning(_clock);
            PolicySnapshot snapshot = source.Inspect(invocationDirectory: Environment.CurrentDirectory, requested: repository);
            if (subject.Operation is not (OperationKey.Build or OperationKey.Audit) ||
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
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return dispatch?.Result.Run is not null ? dispatch.Result : new ExecutionResult(ExecutionOutcome.Cancelled);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or
            ArgumentException or InvalidOperationException or Win32Exception or TimeoutException or NotSupportedException or
            InvalidDataException)
        {
            return dispatch?.Result ?? new ExecutionResult(ExecutionOutcome.Unavailable);
        }
    }
}
