using Bullseye;
using DevTools.Core.Execution;

namespace DevTools.Execution.Operations;

internal static class ExecutionGraph
{
    private const string _check = "execute";
    private const string _accept = "accept";

    internal static async Task<ExecutionOutcome> ExecuteAsync(Func<Task<ExecutionOutcome>> run)
    {
        var targets = new Targets();
        ExecutionOutcome? observed = null;
        bool accepted = false;
        targets.Add(name: _check, action: async () =>
        {
            observed = await run();
            if (observed != ExecutionOutcome.Passed)
            {
                throw new InvalidOperationException("Operation did not qualify.");
            }
        });
        targets.Add(name: _accept, dependsOn: [_check], action: () => { accepted = true; });
        var options = new Options
        {
            Host = Host.Console, Parallel = false, DryRun = false, Clear = false,
            NoColor = true, SkipDependencies = false,
        };
        try
        {
            await targets.RunWithoutExitingAsync(targets: [_accept], options: options, unknownOptions: null,
                showHelp: false, messageOnly: _ => true, getMessagePrefix: () => string.Empty,
                outputWriter: TextWriter.Null, diagnosticsWriter: TextWriter.Null);
        }
        catch (TargetFailedException)
        {
            return observed is { } refusal && refusal != ExecutionOutcome.Passed && !accepted
                ? refusal : ExecutionOutcome.Unresolved;
        }
        return accepted && observed == ExecutionOutcome.Passed ? ExecutionOutcome.Passed : ExecutionOutcome.Unresolved;
    }
}
