using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Execution.Builds;
using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Custody;
using DevTools.Execution.Evidence;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Operations;

[SupportedOSPlatform("linux")]
internal sealed class OperationDispatch(PolicySnapshot snapshot, ExecutionHost host, ResolvedRequest request,
    SdkBuild? build, TimeProvider clock, NativeDiscovery? discovery = null, NativeSuite? suite = null)
{
    private readonly LinuxSandbox _sandbox = new(host, build, discovery, suite);
    private readonly long _start = clock.GetTimestamp();
    private readonly OperationInputs _inputs = new(snapshot, host, request, build, discovery, suite);

    internal ExecutionResult Result { get; private set; } = new(ExecutionOutcome.Unavailable);
    internal SelectionAuthorization? Authorization { get; init; }
    internal ComparisonScope? Comparison { get; init; }
    internal PriorAssertion? Previous { get; init; }
    internal RequiredLabel[]? Obligations { get; init; }
    internal Func<bool>? DomainCheck { get; init; }
    internal OutputBinding? Runtime { get; private set; }
    internal string? Entry { get; private set; }

    internal async Task ExecuteAsync(CancellationToken cancellation, CancellationToken invocationDeadline = default)
    {
        cancellation.ThrowIfCancellationRequested();
        invocationDeadline.ThrowIfCancellationRequested();
        _sandbox.ValidateLauncher();
        ReadOnlyMemory<byte> checker = build is null ? host.ReadChecker(_inputs.Checker) : default;
        bool reviewedInputs = Reviewed();
        cancellation.ThrowIfCancellationRequested();
        invocationDeadline.ThrowIfCancellationRequested();
        if (!reviewedInputs)
        {
            Result = new ExecutionResult(ExecutionOutcome.Drift);
            return;
        }
        if (!RunKey.TryParse(Guid.NewGuid().ToString("N"), out RunKey run))
        {
            throw new IOException("Unable to create run identity.");
        }
        RunIntent intent = _inputs.Describe(run, clock.GetUtcNow(), Previous) with
        {
            Authorization = Authorization, Comparison = Comparison, Obligations = Obligations,
        };
        ReadOnlyMemory<byte> encoded = RunStore.EncodeIntent(intent);
        bool admitted = suite is null || VerifiedHistory.MatchesFreeze(host.Store, intent);
        cancellation.ThrowIfCancellationRequested();
        invocationDeadline.ThrowIfCancellationRequested();
        if (!admitted)
        {
            Result = new ExecutionResult(ExecutionOutcome.Unresolved);
            return;
        }
        Result = new ExecutionResult(ExecutionOutcome.Unresolved) { Run = run, Request = request };
        var store = new RunStore(store: host.Store, key: run, intent: encoded);
        _inputs.Materialize(store, checker, intent);
        ResourceLimits limits = snapshot.Declarations.Limits;
        using var group = host.DelegatedCgroup ? new DelegatedGroup(run, limits.MemoryMiB) : null;
        var child = new OwnedChild(store: store, sandbox: _sandbox, group: group, clock: clock);
        using var timeout = new CancellationTokenSource(limits.Timeout, clock);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, invocationDeadline, cancellation);
        Settlement? observed = null;
        ExecutionCompletion completion = default;
        ExecutionOutcome outcome;
        try
        {
            outcome = await LaunchAsync();
        }
        finally
        {
            Result = Result with
            {
                Started = child.Started, OperationsStarted = child.Started ? 1 : 0,
                ElapsedMilliseconds = (long)clock.GetElapsedTime(_start).TotalMilliseconds,
                AssertionBatches = suite is not null && child.Released ? 1 : 0,
            };
        }
        if (observed is not { Drained: true } settled || (outcome == ExecutionOutcome.Unresolved && settled.Contained))
        {
            return;
        }
        Publish(store, Receipt(child, settled, completion, outcome), settled.OutputBinding, outcome);

        async Task<ExecutionOutcome> LaunchAsync()
        {
            var process = await child.RunAsync(revalidate: () => ValidateBeforeRelease(intent), cancellation: deadline.Token);
            if (!process.Drained || (!process.Contained && suite is null))
            {
                return ExecutionOutcome.Unresolved;
            }
            observed = Inspect(process, child, store, intent.Created, deadline.Token);
            // Policy and runtime review can take longer than the remaining budget.
            bool reviewed = !deadline.IsCancellationRequested && ReviewStillHolds();
            completion = cancellation.IsCancellationRequested ? ExecutionCompletion.CallerCancelled
                : timeout.IsCancellationRequested || invocationDeadline.IsCancellationRequested ? ExecutionCompletion.DeadlineExpired
                : reviewed ? intent.InspectedCompletion : ExecutionCompletion.ReviewLost;
            if (discovery is null && completion != ExecutionCompletion.BuildInspected)
            {
                observed = observed with { OutputBinding = default };
            }
            return observed.ObservedOutcome(completion);
        }
    }

    private void Publish(RunStore store, RunReceipt receipt, Sha256Digest binding, ExecutionOutcome outcome)
    {
        if (outcome == ExecutionOutcome.AssertionFailed)
        {
            Result = Result with { Outcome = outcome };
        }
        // A storage fault is not a malformed test response. Keep the observed outcome, but never seal it.
        if (suite?.Receipt is not null)
        {
            DurableFiles.Publish(store.Payload, AssertionReceipt.PayloadName, suite.Original.Span);
            if (!suite.RowsBound || receipt.Signal is not null)
            {
                return;
            }
        }
        bool sealedRun = store.Finish(receipt);
        Result = Result with
        {
            Outcome = outcome, Sealed = sealedRun, Evidence = store, Output = binding,
            Sdk = binding.IsValid ? build?.Registration.Sdk : null,
        };
    }

    private RunReceipt Receipt(OwnedChild child, Settlement settled, ExecutionCompletion completion, ExecutionOutcome outcome) => new()
    {
        SchemaVersion = 1, Run = child.Run.Value, Completion = completion.ToString(), Outcome = outcome.ToString(),
        Finished = clock.GetUtcNow(), ElapsedMilliseconds = Result.ElapsedMilliseconds,
        ExitCode = settled.ExitCode, Signal = child.Signal?.ToString(), Contained = settled.Contained,
        PayloadReleased = child.Released, StdoutClosed = settled.StandardOutputClosed, StderrClosed = settled.StandardErrorClosed,
        AcceptedReply = settled.Reply == CheckerReply.Accepted, FailedReply = settled.Reply == CheckerReply.Failed,
        OutputBinding = settled.OutputBinding.IsValid ? settled.OutputBinding.Hex : null,
        Discovery = suite is null && settled.OutputBinding.IsValid ? discovery?.Receipt : null,
        Assertion = suite?.Receipt,
    };

    private Settlement Inspect(Settlement process, OwnedChild child, RunStore store, DateTimeOffset started, CancellationToken deadline)
    {
        if (build is null || !child.Released)
        {
            return process;
        }
        // A drained launcher may have published a failure before a signal or lost containment.
        if (suite is not null && process.ExitCode is int exit)
        {
            Sha256Digest binding = suite.Inspect(store: store, mapping: snapshot.Declarations.Traits,
                started: started, finished: clock.GetUtcNow(), exitCode: exit, cleanStreams: child.CleanStreams);
            return process with
            {
                OutputBinding = binding,
                Assertions = suite.Receipt?.Decision ?? Core.Evidence.EvidenceDecision.Incomplete,
            };
        }
        if (process is not { ExitCode: 0, Signaled: false } || deadline.IsCancellationRequested)
        {
            return process;
        }
        if (discovery is not null)
        {
            return process with { OutputBinding = discovery.Inspect(bytes: child.Discovery, store: store) };
        }
        try
        {
            var inspection = new BuildInspection(build, store);
            Runtime = inspection.Inspect();
            Entry = inspection.Entry;
            return process with { OutputBinding = Runtime.Unchanged() ? Runtime.Digest : default };
        }
        catch (Exception error) when (error is JsonException or IOException or InvalidDataException or
            FormatException or BadImageFormatException or KeyNotFoundException)
        {
            return process;
        }
    }

    private void ValidateBeforeRelease(RunIntent intent)
    {
        _sandbox.ValidateLauncher();
        if (build is null)
        {
            _ = host.ReadChecker(_inputs.Checker);
        }
        if (!Reviewed() || (intent.Assertion is not null && !VerifiedHistory.MatchesFreeze(host.Store, intent)))
        {
            throw new IOException("Selection drift.");
        }
    }

    private bool ReviewStillHolds()
    {
        try
        {
            return Reviewed();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        {
            // A disappearing input invalidates the review, not the failed observation already captured.
            return false;
        }
    }

    private bool Reviewed() => snapshot.Inspect(request) is PolicyReviewed { Authority: AuthorityTier.Local } &&
        (DomainCheck?.Invoke() ?? true) && (build is null || build.Snapshot.Unchanged()) &&
        (discovery is null || discovery.Unchanged());

}
