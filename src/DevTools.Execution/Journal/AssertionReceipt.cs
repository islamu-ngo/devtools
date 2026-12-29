using DevTools.Core.Evidence;

namespace DevTools.Execution.Journal;

internal sealed record AssertionReceipt(Guid Publication, EvidenceDecision Decision, bool CleanTransport)
{
    internal const string PayloadName = "assertions.json";
}
