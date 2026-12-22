using DevTools.Cli.Grammar;
using DevTools.Cli.Inspection;
using DevTools.Cli.Output;
using DevTools.Execution.Operations;

namespace DevTools.Cli;

internal static class CompositionRoot
{
    internal static async Task<int> RunAsync(string[] args, TimeProvider clock, CancellationToken cancellation)
    {
        using Stream output = Console.OpenStandardOutput();
        var writer = new ResultWriter(destination: output, cancellation: cancellation);
        var model = new CommandModel(writer: writer, inspection: new StaticInspection(clock), clock: clock,
            execution: OperatingSystem.IsLinux() ? new LocalExecution(clock) : null);
        try
        {
            return await model.InvokeAsync(args, cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return writer.Write(new InspectionResult(InspectionPurpose.Usage).Refuse(Refusal.Cancelled));
        }
        catch (Exception error)
        {
            // Static requests cannot create a log file or expose paths on either public channel.
            System.Diagnostics.Trace.WriteLine(error.GetType().Name);
            return writer.Write(new InspectionResult(InspectionPurpose.Usage).Refuse(Refusal.Infrastructure));
        }
    }
}
