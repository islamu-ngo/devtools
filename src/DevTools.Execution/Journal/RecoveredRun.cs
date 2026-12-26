using DevTools.Core.Execution;

namespace DevTools.Execution.Journal;

/// <summary>Individually sealed evidence. A valid settlement is not necessarily a successful build.</summary>
internal sealed record RecoveredRun(RunIntent Intent, RunReceipt Receipt)
{
    internal bool IsSourceFor(RunIntent discovery) =>
        discovery.Discovery is { } link && Intent.Run == link.BuildRun && Intent.Discovery is null && Intent.Assertion is null &&
        Intent.AuthorizedSuite == discovery.AuthorizedSuite &&
        Receipt.Completion == nameof(ExecutionCompletion.BuildInspected) &&
        Receipt.Outcome == nameof(ExecutionOutcome.Passed) && Receipt.OutputBinding == link.RuntimeDigest && SameModule(discovery);

    internal bool IsDiscoveryFor(RunIntent assertion) =>
        assertion.Assertion is { } link && Intent.Run == link.DiscoveryRun && Intent.Discovery is { Final: false } &&
        Intent.AuthorizedSuite is { } authorized && authorized == link.Selection &&
        Receipt.Completion == nameof(ExecutionCompletion.DiscoveryInspected) &&
        Receipt.Outcome == nameof(ExecutionOutcome.Passed) && Receipt.OutputBinding == link.DiscoveryDigest && SameModule(assertion);

    private bool SameModule(RunIntent other) =>
        Intent.Root == other.Root && Intent.Repository == other.Repository && Intent.Profile == other.Profile &&
        Intent.Producer == other.Producer && Intent.Sandbox == other.Sandbox &&
        Intent.Declarations == other.Declarations && Intent.Policy == other.Policy &&
        Intent.Configuration == other.Configuration && Intent.Selection == other.Selection &&
        Intent.Build is { } source && other.Build is { } requested && source.Matches(requested);
}
