using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.Versioning;
using DevTools.Core.Execution;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Custody;

/// <summary>Bind the blocked launcher before sending its final mount. A caller token never owns cleanup.</summary>
[SupportedOSPlatform("linux")]
internal sealed class OwnedChild(RunStore store, LinuxSandbox sandbox, DelegatedGroup? group, TimeProvider clock)
{
    private static readonly TimeSpan _grace = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan _settlement = TimeSpan.FromSeconds(10);

    private enum Launch { None, Started, Recorded, Released }
    private Launch _launch;
    internal Core.Identity.RunKey Run => store.Key;
    internal bool Started => _launch != Launch.None;
    internal bool Released => _launch == Launch.Released;
    internal ReadOnlyMemory<byte> Discovery { get; private set; }
    internal bool CleanStreams { get; private set; }
    internal System.Runtime.InteropServices.PosixSignal? Signal { get; private set; }

    internal async Task<Settlement> RunAsync(Action revalidate, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        using var release = new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.None);
        using Process child = Process.Start(sandbox.Prepare(store, release)) ?? throw new IOException("No launcher.");
        _launch = Launch.Started;
        release.DisposeLocalCopyOfClientHandle();
        child.StandardInput.Close();
        using var drainage = new CancellationTokenSource();
        var stdout = sandbox.IsDiscovery ? new ChildPipe(DiscoveryReader.MaximumBytes) : new ChildPipe();
        var stderr = new ChildPipe();
        Task output = stdout.DrainAsync(child.StandardOutput.BaseStream, drainage.Token);
        Task errors = stderr.DrainAsync(child.StandardError.BaseStream, drainage.Token);
        Task<ProcessExitStatus> exit = child.WaitForExitStatusAsync(drainage.Token);
        using var timer = new CancellationTokenSource(Timeout.InfiniteTimeSpan, clock);
        CancellationToken cleanup = timer.Token;
        try
        {
            ProcessIncarnation identity = ProcessIncarnation.Capture(child.Id);
            using SafePidFdHandle pid = identity.Bind(Environment.ProcessId);
            if (exit.IsCompleted || child.HasExited)
            {
                return new Settlement();
            }
            group?.Attach(identity);
            store.RecordLaunch(new LaunchReceipt(SchemaVersion: 1, Run: store.Key.Value,
                Boot: Guid.Parse(File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim()),
                Pid: identity.Pid, StartTicks: identity.StartTicks));
            _launch = Launch.Recorded;
            revalidate();
            if (!cancellation.IsCancellationRequested)
            {
                sandbox.Release(release, store);
                _launch = Launch.Released;
            }
            else
            {
                // EOF without mount arguments cannot run the payload. Let the blocked launcher exit
                // normally rather than racing namespace discovery against its shutdown.
                release.Close();
                try
                {
                    await exit.WaitAsync(_grace, clock, CancellationToken.None);
                }
                catch (TimeoutException)
                {
                    pid.Terminate(force: true);
                }
            }
            try
            {
                if (Released)
                {
                    await exit.WaitAsync(cancellation);
                }
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                // Keep the supervisor alive to reap the namespace init. PID 1 may ignore TERM.
                using SafePidFdHandle? leader = identity.BindNamespaceLeader();
                SafePidFdHandle recipient = leader ?? pid;
                recipient.Terminate(force: false);
                try
                {
                    await exit.WaitAsync(_grace, clock, CancellationToken.None);
                }
                catch (TimeoutException)
                {
                    recipient.Terminate(force: true);
                }
            }
            timer.CancelAfter(_settlement);
            ProcessExitStatus observed = await exit.WaitAsync(cleanup);
            await Task.WhenAll(output, errors).WaitAsync(cleanup);
            if (observed.Canceled)
            {
                return new Settlement();
            }
            Signal = observed.Signal;
            CleanStreams = stderr.Empty && !stdout.Overflow;
            if (sandbox.IsDiscovery && stderr.Empty)
            {
                Discovery = stdout.Content;
            }
            return new Settlement
            {
                ExitCode = observed.ExitCode, Signaled = observed.Signal.HasValue,
                StandardOutputClosed = output.IsCompletedSuccessfully,
                StandardErrorClosed = errors.IsCompletedSuccessfully,
                Contained = group?.Retire() ?? true,
                Reply = sandbox.IsAudit ? stdout.Reply : CheckerReply.None,
            };
        }
        finally
        {
            // EOF before the mount cannot execute the checker. Observe even a failed preparation.
            release.Close();
            drainage.CancelAfter(_settlement);
            await Task.WhenAll(exit, output, errors).WaitAsync(_settlement, clock, CancellationToken.None);
        }
    }
}
