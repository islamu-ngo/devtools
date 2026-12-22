using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Execution.Builds;
using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Custody;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Operations;

[SupportedOSPlatform("linux")]
internal sealed class OperationDispatch(PolicySnapshot snapshot, ExecutionHost host, ResolvedRequest request,
    SdkBuild? build, TimeProvider clock)
{
    private readonly LinuxSandbox _sandbox = new(host, build);
    private readonly long _start = clock.GetTimestamp();
    private OwnedChild? _child;
    private Settlement? _settlement;

    internal ExecutionResult Result { get; private set; } = new(ExecutionOutcome.Unavailable);
    private Sha256Digest Checker => host.Checks[request.Plan.Selected.Subject].Checker;

    internal async Task ExecuteAsync(CancellationToken cancellation)
    {
        _sandbox.ValidateLauncher();
        ReadOnlyMemory<byte> checker = build is null ? host.ReadChecker(Checker) : default;
        if (!Reviewed())
        {
            Result = new ExecutionResult(ExecutionOutcome.Drift);
            return;
        }
        cancellation.ThrowIfCancellationRequested();
        if (!RunKey.TryParse(Guid.NewGuid().ToString("N"), out RunKey run))
        {
            throw new IOException("Unable to create run identity.");
        }
        Result = new ExecutionResult(ExecutionOutcome.Unresolved) { Run = run, Request = request };
        var store = new RunStore(store: host.Store, key: run, intent: Intent(run));
        if (build is null)
        {
            PrepareAudit(store, checker);
        }
        else
        {
            build.Snapshot.Materialize(DurableFiles.CreateDirectory(store.Payload, "source"));
        }
        ResourceLimits limits = snapshot.Declarations.Limits;
        var group = host.DelegatedCgroup ? new DelegatedGroup(run, limits.MemoryMiB) : null;
        _child = new OwnedChild(store: store, sandbox: _sandbox, group: group, clock: clock);
        using var timeout = new CancellationTokenSource(limits.Timeout, clock);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellation);
        ExecutionCompletion completion = default;
        ExecutionOutcome outcome = await ExecutionGraph.ExecuteAsync(async () =>
        {
            _settlement = await _child.RunAsync(revalidate: ValidateBeforeRelease, cancellation: deadline.Token);
            if (!_settlement.Settled)
            {
                return ExecutionOutcome.Unresolved;
            }
            if (build is not null)
            {
                _settlement = _settlement with { AcceptedReply = false, FailedReply = false };
                if (_settlement is { ExitCode: 0, Signaled: false } && !deadline.IsCancellationRequested)
                {
                    _settlement = _settlement with { OutputBinding = InspectOutput(build, store) };
                }
            }
            completion = cancellation.IsCancellationRequested ? ExecutionCompletion.CallerCancelled
                : timeout.IsCancellationRequested ? ExecutionCompletion.DeadlineExpired
                : !Reviewed() ? ExecutionCompletion.ReviewLost
                : build is null ? ExecutionCompletion.ReviewConfirmed : ExecutionCompletion.BuildInspected;
            if (completion != ExecutionCompletion.BuildInspected)
            {
                _settlement = _settlement with { OutputBinding = default };
            }
            return _settlement.Decide(completion);
        });
        long elapsed = (long)clock.GetElapsedTime(_start).TotalMilliseconds;
        Result = Result with { Started = _child.Started, ElapsedMilliseconds = elapsed };
        if (_settlement is not { Settled: true } settled || outcome == ExecutionOutcome.Unresolved)
        {
            return;
        }
        store.Finish(new RunReceipt
        {
            SchemaVersion = 1, Run = run.Value, Completion = completion.ToString(), Outcome = outcome.ToString(),
            Finished = clock.GetUtcNow(), ElapsedMilliseconds = elapsed,
            ExitCode = settled.ExitCode, Signal = _child.Signal?.ToString(), Contained = settled.Contained,
            StdoutClosed = settled.StandardOutputClosed, StderrClosed = settled.StandardErrorClosed,
            AcceptedReply = settled.AcceptedReply, FailedReply = settled.FailedReply,
            OutputBinding = settled.OutputBinding.IsValid ? settled.OutputBinding.Hex : null,
        });
        Result = Result with
        {
            Outcome = outcome, Sealed = true, Evidence = store, Output = settled.OutputBinding,
            Sdk = settled.OutputBinding.IsValid ? build?.Registration.Sdk : null,
        };
    }

    private static Sha256Digest InspectOutput(SdkBuild build, RunStore store)
    {
        try
        {
            var outputs = new BuildInspection(build, store).Inspect();
            return outputs.Unchanged() ? outputs.Digest : default;
        }
        catch (Exception error) when (error is JsonException or IOException or InvalidOperationException or
            InvalidDataException or KeyNotFoundException or ArgumentException or UnauthorizedAccessException)
        {
            return default;
        }
    }

    private void ValidateBeforeRelease()
    {
        _sandbox.ValidateLauncher();
        if (build is null)
        {
            _ = host.ReadChecker(Checker);
        }
        if (!Reviewed())
        {
            throw new IOException("Selection drift.");
        }
    }

    private bool Reviewed() => snapshot.Inspect(request) is PolicyReviewed { Authority: AuthorityTier.Local } &&
        (build is null || build.Snapshot.Unchanged());

    private void PrepareAudit(RunStore store, ReadOnlyMemory<byte> checker)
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

    private RunIntent Intent(RunKey run) => new()
    {
        SchemaVersion = 1, Run = run.Value, Created = clock.GetUtcNow(), Root = snapshot.Root.Identity.Hex,
        Repository = snapshot.Declarations.Catalog.Repository.Id, Selection = request.Reference.ToString(),
        Declarations = request.Generation.Declarations.Hex, Policy = request.Generation.Policy.Hex,
        Producer = snapshot.Producer.Value, Configuration = request.Plan.Selected.Key.Value,
        Profile = request.Plan.Selected.Profile.Id, Sandbox = host.Sandbox.Hex,
        Audit = build is null ? request.Plan.Selected.Subject.Id : null, Checker = build is null ? Checker.Hex : null,
        Build = build is null ? null : new BuildIntent(
            ToolRuntime: Environment.Version.ToString(), ConsumerSdk: build.Registration.Sdk.ToString(),
            WorkingDirectory: SdkBuild.Source, Project: build.Project, Solution: request.Plan.Selected.Solution?.Id,
            Framework: build.Root.Framework.Id, Moniker: build.Registration.Framework.FullName,
            Runtime: build.Root.Runtime?.Id, OutputType: build.Registration.OutputType,
            Inputs: build.Registration.Inputs.ToDictionary(pair => pair.Key.Value, pair => pair.Value.Hex, StringComparer.Ordinal)),
    };
}
