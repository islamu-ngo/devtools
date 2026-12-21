using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Core.Selection;
using DevTools.Execution.Journal;

namespace DevTools.Execution.Audits;

public sealed record AuditResult(AuditOutcome Outcome)
{
    public ResolvedRequest? Request { get; internal init; }
    public RunKey? Run { get; internal init; }
    public bool Started { get; internal init; }
    public bool Sealed { get; internal init; }
    public long ElapsedMilliseconds { get; internal init; }
    internal RunStore? Evidence { get; init; }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    public void RecordDeliveryFailure()
    {
        if (Sealed)
        {
            Evidence?.RecordDeliveryFailure();
        }
    }
}
