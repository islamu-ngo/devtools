using System.ComponentModel;
using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Execution;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Custody;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Audits;

/// <summary>One externally registered declaration check. No command, path or checker arguments from the checkout.</summary>
[SupportedOSPlatform("linux")]
public sealed class LocalAudit
{
    private readonly IHostCustody _custody;
    private readonly TimeProvider _clock;

    public LocalAudit(TimeProvider clock) : this(clock: clock, custody: new LinuxCustody()) { }

    internal LocalAudit(TimeProvider clock, IHostCustody custody)
    {
        _clock = clock;
        _custody = custody;
    }

    public async Task<AuditResult> RunAsync(string? repository, SubjectSelector subject, CancellationToken cancellation)
    {
        AuditDispatch? dispatch = null;
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") is not null ||
                Environment.GetEnvironmentVariable("CI") is not null)
            {
                return new AuditResult(AuditOutcome.Unavailable);
            }
            var source = new LocalProvisioning(_clock);
            PolicySnapshot snapshot = source.Inspect(invocationDirectory: Environment.CurrentDirectory, requested: repository);
            if (subject.Operation != OperationKey.Audit || snapshot.Audits is not { } host ||
                snapshot.Selection.Resolve(new SelectionRequest { Subject = subject, Strength = SelectionStrength.Verified })
                    is not ResolvedRequest { Plan.Rows.Length: 1 } request ||
                !host.Checks.TryGetValue(request.Plan.Rows[0].Subject, out var registration) ||
                snapshot.Inspect(request) is not PolicyReviewed { Authority: AuthorityTier.Local })
            {
                return new AuditResult(AuditOutcome.Unavailable);
            }
            using IDisposable? lease = _custody.TryAcquire(host.Store, snapshot.Declarations.Limits);
            if (lease is null)
            {
                return new AuditResult(AuditOutcome.Busy);
            }
            if (!RunStore.Reconciled(host.Store))
            {
                return new AuditResult(AuditOutcome.Unresolved);
            }
            dispatch = new AuditDispatch(snapshot: snapshot, host: host, request: request, registration: registration, clock: _clock);
            await dispatch.ExecuteAsync(cancellation);
            return dispatch.Result;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return dispatch?.Result.Run is not null ? dispatch.Result : new AuditResult(AuditOutcome.Cancelled);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or
            ArgumentException or InvalidOperationException or Win32Exception or TimeoutException or NotSupportedException)
        {
            return dispatch?.Result ?? new AuditResult(AuditOutcome.Unavailable);
        }
    }
}
