using System.Runtime.Versioning;
using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Custody;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Audits;

[SupportedOSPlatform("linux")]
internal sealed class AuditDispatch(PolicySnapshot snapshot, AuditHost host, ResolvedRequest request,
    AuditRegistration registration, TimeProvider clock)
{
    private readonly AuditSandbox _sandbox = new(host);
    private readonly long _start = clock.GetTimestamp();
    private OwnedChild? _child;
    private Settlement? _settlement;

    internal AuditResult Result { get; private set; } = new(AuditOutcome.Unavailable);

    internal async Task ExecuteAsync(CancellationToken cancellation)
    {
        _sandbox.ValidateLauncher();
        ReadOnlyMemory<byte> checker = host.ReadChecker(registration.Checker);
        if (!Reviewed())
        {
            Result = new AuditResult(AuditOutcome.Drift);
            return;
        }
        cancellation.ThrowIfCancellationRequested();
        if (!RunKey.TryParse(Guid.NewGuid().ToString("N"), out RunKey run))
        {
            throw new IOException("Unable to create run identity.");
        }
        Result = new AuditResult(AuditOutcome.Unresolved) { Run = run, Request = request };
        var store = new RunStore(store: host.Store, key: run, intent: Intent(run));
        PreparePayload(store, checker);
        ResourceLimits limits = snapshot.Declarations.Limits;
        var group = host.DelegatedCgroup ? new DelegatedGroup(run, limits.MemoryMiB) : null;
        _child = new OwnedChild(store: store, sandbox: _sandbox, group: group, clock: clock);
        using var timeout = new CancellationTokenSource(limits.Timeout, clock);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellation);
        AuditCompletion completion = default;
        AuditOutcome outcome = await AuditGraph.ExecuteAsync(async () =>
        {
            _settlement = await _child.RunAsync(revalidate: ValidateBeforeRelease, cancellation: deadline.Token);
            if (!_settlement.Settled)
            {
                return AuditOutcome.Unresolved;
            }
            completion = cancellation.IsCancellationRequested ? AuditCompletion.CallerCancelled
                : timeout.IsCancellationRequested ? AuditCompletion.DeadlineExpired
                : Reviewed() ? AuditCompletion.ReviewConfirmed : AuditCompletion.ReviewLost;
            return _settlement.Decide(completion);
        });
        long elapsed = (long)clock.GetElapsedTime(_start).TotalMilliseconds;
        Result = Result with { Started = _child.Started, ElapsedMilliseconds = elapsed };
        if (_settlement is not { Settled: true } settled || outcome == AuditOutcome.Unresolved)
        {
            return;
        }
        store.Finish(new AuditReceipt
        {
            SchemaVersion = 1, Run = run.Value, Completion = completion.ToString(), Outcome = outcome.ToString(),
            Finished = clock.GetUtcNow(), ElapsedMilliseconds = elapsed,
            ExitCode = settled.ExitCode, Signal = _child.Signal?.ToString(), Contained = settled.Contained,
            StdoutClosed = settled.StandardOutputClosed, StderrClosed = settled.StandardErrorClosed,
            AcceptedReply = settled.AcceptedReply, FailedReply = settled.FailedReply,
        });
        Result = Result with { Outcome = outcome, Sealed = true, Evidence = store };
    }

    private void ValidateBeforeRelease()
    {
        _sandbox.ValidateLauncher();
        _ = host.ReadChecker(registration.Checker);
        if (!Reviewed())
        {
            throw new IOException("Selection drift.");
        }
    }

    private bool Reviewed() => snapshot.Inspect(request) is PolicyReviewed { Authority: AuthorityTier.Local };

    private void PreparePayload(RunStore store, ReadOnlyMemory<byte> checker)
    {
        var files = snapshot.Root.Capture();
        if (Sha256Digest.Compute(files.Repository.Content.Span) != snapshot.Declarations.Digests.Repository ||
            Sha256Digest.Compute(files.Requirements.Content.Span) != snapshot.Declarations.Digests.Requirements)
        {
            throw new IOException("Declaration drift.");
        }
        DurableFiles.Publish(store.Payload, "repository.json", files.Repository.Content.Span);
        DurableFiles.Publish(store.Payload, "requirements.json", files.Requirements.Content.Span);
        DurableFiles.Publish(store.Payload, "checker.dll", checker.Span);
        DurableFiles.Publish(store.Payload, "checker.runtimeconfig.json",
            """{"runtimeOptions":{"tfm":"net11.0","framework":{"name":"Microsoft.NETCore.App","version":"11.0.1"}}}"""u8);
    }

    private AuditIntent Intent(RunKey run) => new()
    {
        SchemaVersion = 1, Run = run.Value, Created = clock.GetUtcNow(), Root = snapshot.Root.Identity.Hex,
        Repository = snapshot.Declarations.Catalog.Repository.Id, Selection = request.Reference.ToString(),
        Declarations = request.Generation.Declarations.Hex, Policy = request.Generation.Policy.Hex,
        Producer = snapshot.Producer.Value, Audit = request.Plan.Rows[0].Subject.Id, Configuration = registration.Configuration.Value,
        Profile = registration.Profile.Id, Checker = registration.Checker.Hex, Sandbox = host.Sandbox.Hex,
    };
}
