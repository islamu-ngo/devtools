using System.Runtime.InteropServices;
using DevTools.Core.Execution;
using DevTools.Core.Identity;

namespace DevTools.Execution.Journal;

internal sealed record RunReceipt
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
    public required bool PayloadReleased { get; init; }
    public required bool AcceptedReply { get; init; }
    public required bool FailedReply { get; init; }

    public string? OutputBinding { get; init; }
    public DiscoveryReceipt? Discovery { get; init; }
    public AssertionReceipt? Assertion { get; init; }

    internal (ExecutionCompletion Completion, ExecutionOutcome Outcome, Sha256Digest Output)? SupportsSeal(RunIntent intent)
    {
        CheckerReply? reply = (AcceptedReply, FailedReply) switch
        {
            (false, false) => CheckerReply.None,
            (true, false) => CheckerReply.Accepted,
            (false, true) => CheckerReply.Failed,
            (true, true) => null,
        };
        if (reply is null || (reply != CheckerReply.None && (!PayloadReleased || intent.Build is not null)))
        {
            return null;
        }
        Sha256Digest binding = default;
        if (ElapsedMilliseconds < 0 || intent.Created == default || Finished < intent.Created ||
            !Enum.TryParse(Completion, out ExecutionCompletion completion) || !Enum.IsDefined(completion) ||
            completion.ToString() != Completion || !MatchesCompletion(intent, completion) ||
            !HasLinuxExit() ||
            (OutputBinding is not null && !Sha256Digest.TryParse(OutputBinding, out binding)))
        {
            return null;
        }

        var observed = new Settlement
        {
            ExitCode = ExitCode, Signaled = Signal is not null, Contained = Contained,
            StandardOutputClosed = StdoutClosed, StandardErrorClosed = StderrClosed,
            Reply = reply.Value,
            OutputBinding = binding,
            Assertions = Assertion?.Decision ?? Core.Evidence.EvidenceDecision.Incomplete,
        };
        ExecutionOutcome decision = observed.Decide(completion);
        return decision != ExecutionOutcome.Unresolved && decision.ToString() == Outcome
            ? (completion, decision, binding) : null;
    }

    private bool MatchesCompletion(RunIntent intent, ExecutionCompletion completion)
    {
        bool interrupted = completion is ExecutionCompletion.CallerCancelled or ExecutionCompletion.DeadlineExpired;
        if (!interrupted && completion != ExecutionCompletion.ReviewLost && completion != intent.InspectedCompletion)
        {
            return false;
        }
        if (!PayloadReleased && (!interrupted || OutputBinding is not null))
        {
            return false;
        }
        if (OutputBinding is null)
        {
            return Discovery is null && Assertion is null;
        }
        if (Signal is not null)
        {
            return false;
        }
        return intent.InspectedCompletion switch
        {
            ExecutionCompletion.AssertionsInspected => Discovery is null && Assertion is { } report &&
                report.Publication != Guid.Empty && Enum.IsDefined(report.Decision),
            ExecutionCompletion.DiscoveryInspected => ExitCode == 0 && Discovery is not null && Assertion is null,
            ExecutionCompletion.BuildInspected => ExitCode == 0 && completion == ExecutionCompletion.BuildInspected &&
                Discovery is null && Assertion is null,
            _ => false,
        };
    }

    private bool HasLinuxExit()
    {
        if (Signal is null)
        {
            return ExitCode is >= 0 and <= byte.MaxValue;
        }
        if (!Enum.TryParse(Signal, out PosixSignal signal) || signal.ToString() != Signal)
        {
            return false;
        }
        // ProcessExitStatus uses 128 + the native number. Portable enum names have
        // negative values; unnamed signals such as SIGKILL retain their native number.
        int number = signal switch
        {
            PosixSignal.SIGHUP => 1,
            PosixSignal.SIGINT => 2,
            PosixSignal.SIGQUIT => 3,
            PosixSignal.SIGTERM => 15,
            _ => (int)signal,
        };
        // On Linux x64 signals 17–23 and 28 notify, stop or resume, not terminate.
        return number is (>= 1 and <= 16) or (>= 24 and <= 27) or (>= 29 and <= 64) &&
            ExitCode == 128 + number;
    }
}
