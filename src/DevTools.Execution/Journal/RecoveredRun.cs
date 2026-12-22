using DevTools.Core.Execution;

namespace DevTools.Execution.Journal;

/// <summary>Individually sealed evidence. A valid settlement is not necessarily a successful build.</summary>
internal sealed record RecoveredRun(RunIntent Intent, RunReceipt Receipt)
{
    internal bool IsSourceFor(RunIntent discovery) =>
        discovery.Discovery is { } link && Intent.Run == link.BuildRun && Intent.Discovery is null &&
        Receipt.Completion == nameof(ExecutionCompletion.BuildInspected) &&
        Receipt.Outcome == nameof(ExecutionOutcome.Passed) && Receipt.OutputBinding == link.RuntimeDigest &&
        Intent.Root == discovery.Root && Intent.Repository == discovery.Repository && Intent.Profile == discovery.Profile &&
        Intent.Producer == discovery.Producer && Intent.Sandbox == discovery.Sandbox &&
        Intent.Declarations == discovery.Declarations && Intent.Policy == discovery.Policy &&
        Intent.Configuration == discovery.Configuration && Intent.Selection == discovery.Selection &&
        Intent.Build is { } source && discovery.Build is { } requested && source.Matches(requested);
}
