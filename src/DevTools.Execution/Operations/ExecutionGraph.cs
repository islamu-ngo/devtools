using Bullseye;
using System.Runtime.ExceptionServices;
using DevTools.Core.Execution;

namespace DevTools.Execution.Operations;

/// <summary>One private dependency graph per admitted invocation. A refusal stops every successor.</summary>
internal sealed class ExecutionGraph(CancellationToken cancellation, CancellationToken deadline = default)
{
    private readonly Targets _targets = new();
    private ExceptionDispatchInfo? _failure;
    private ExecutionOutcome _outcome = ExecutionOutcome.Unresolved;
    private string? _completed;

    internal void Add(string name, string[] dependsOn, Func<Task<ExecutionOutcome>> run)
    {
        _targets.Add(name: name, dependsOn: dependsOn, action: async () =>
        {
            try
            {
                cancellation.ThrowIfCancellationRequested();
                deadline.ThrowIfCancellationRequested();
                _outcome = await run();
            }
            catch (Exception error)
            {
                // Bullseye wraps target failures. Preserve the actual cause for the operation owner.
                _failure = ExceptionDispatchInfo.Capture(error);
                throw;
            }
            if (_outcome != ExecutionOutcome.Passed)
            {
                throw new InvalidOperationException("Operation did not qualify.");
            }
            _completed = name;
        });
    }

    internal async Task<ExecutionOutcome> RunAsync(string target)
    {
        var options = new Options
        {
            Host = Host.Console, Parallel = false, DryRun = false, Clear = false,
            NoColor = true, SkipDependencies = false,
        };
        try
        {
            await _targets.RunWithoutExitingAsync(targets: [target], options: options, unknownOptions: null,
                showHelp: false, messageOnly: _ => true, getMessagePrefix: () => string.Empty,
                outputWriter: TextWriter.Null, diagnosticsWriter: TextWriter.Null);
        }
        catch (TargetFailedException)
        {
            _failure?.Throw();
            return _outcome == ExecutionOutcome.Passed ? ExecutionOutcome.Unresolved : _outcome;
        }
        return _completed == target ? _outcome : ExecutionOutcome.Unresolved;
    }
}
