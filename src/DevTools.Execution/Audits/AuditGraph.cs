using Bullseye;
using DevTools.Core.Execution;

namespace DevTools.Execution.Audits;

internal static class AuditGraph
{
    private const string _check = "audit";
    private const string _accept = "accept";

    internal static async Task<AuditOutcome> ExecuteAsync(Func<Task<AuditOutcome>> run)
    {
        var targets = new Targets();
        AuditOutcome? observed = null;
        bool accepted = false;
        targets.Add(name: _check, action: async () =>
        {
            observed = await run();
            if (observed != AuditOutcome.Passed)
            {
                throw new InvalidOperationException("Audit did not qualify.");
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
            return observed is { } refusal && refusal != AuditOutcome.Passed && !accepted
                ? refusal : AuditOutcome.Unresolved;
        }
        return accepted && observed == AuditOutcome.Passed ? AuditOutcome.Passed : AuditOutcome.Unresolved;
    }
}
