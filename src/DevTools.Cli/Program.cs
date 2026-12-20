using System.Runtime.InteropServices;
using DevTools.Cli.Output;

namespace DevTools.Cli;

internal static class Program
{
    public static Task<int> Main(string[] args) => RunAsync(args);

    private static async Task<int> RunAsync(string[] args)
    {
        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += Cancel;
        try
        {
            using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Signal);
            using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Signal);
            using var hangup = OperatingSystem.IsWindows() ? null : PosixSignalRegistration.Create(PosixSignal.SIGHUP, Signal);
            return await CompositionRoot.RunAsync(args: args, clock: TimeProvider.System, cancellation: cancellation.Token);
        }
        catch (IOException)
        {
            return (int)ExitCode.Delivery;
        }
        finally
        {
            Console.CancelKeyPress -= Cancel;
        }

        void Cancel(object? sender, ConsoleCancelEventArgs signal)
        {
            signal.Cancel = true;
            cancellation.Cancel();
        }

        void Signal(PosixSignalContext signal)
        {
            signal.Cancel = true;
            cancellation.Cancel();
        }
    }
}
