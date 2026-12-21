using System.Runtime.InteropServices;
using DevTools.Core.Execution;

namespace DevTools.Execution.Journal;

internal sealed record AuditReceipt
{
    public required int SchemaVersion { get; init; }
    public required string Run { get; init; }
    public required string Completion { get; init; }
    public required string Outcome { get; init; }
    public required DateTimeOffset Finished { get; init; }
    public required long ElapsedMilliseconds { get; init; }
    public required int? ExitCode { get; init; }
    public required string? Signal { get; init; }
    public required bool StdoutClosed { get; init; }
    public required bool StderrClosed { get; init; }
    public required bool Contained { get; init; }
    public required bool AcceptedReply { get; init; }
    public required bool FailedReply { get; init; }

    internal bool SupportsSeal()
    {
        if (ElapsedMilliseconds < 0 ||
            !Enum.TryParse(Completion, out AuditCompletion completion) || completion.ToString() != Completion ||
            (Signal is not null && !IsLinuxSignal(Signal)))
        {
            return false;
        }

        var observed = new Settlement
        {
            ExitCode = ExitCode, Signaled = Signal is not null, Contained = Contained,
            StandardOutputClosed = StdoutClosed, StandardErrorClosed = StderrClosed,
            AcceptedReply = AcceptedReply, FailedReply = FailedReply,
        };
        AuditOutcome decision = observed.Decide(completion);
        return decision != AuditOutcome.Unresolved && decision.ToString() == Outcome;
    }

    // The launcher can report a native signal number without a portable enum name.
    private static bool IsLinuxSignal(string value) =>
        Enum.TryParse(value, out PosixSignal signal) && signal.ToString() == value &&
        (Enum.IsDefined(signal) || (int)signal is >= 1 and <= 64);
}
