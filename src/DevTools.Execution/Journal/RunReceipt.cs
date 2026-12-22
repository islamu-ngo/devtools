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
    public required bool AcceptedReply { get; init; }
    public required bool FailedReply { get; init; }

    public string? OutputBinding { get; init; }
    public DiscoveryReceipt? Discovery { get; init; }

    internal bool SupportsSeal(RunIntent intent)
    {
        bool build = intent.Build is not null;
        bool discovery = intent.Discovery is not null;
        Sha256Digest binding = default;
        if (ElapsedMilliseconds < 0 ||
            !Enum.TryParse(Completion, out ExecutionCompletion completion) || completion.ToString() != Completion ||
            (build && (intent.Audit is not null || intent.Checker is not null || AcceptedReply || FailedReply ||
                completion == ExecutionCompletion.ReviewConfirmed)) ||
            (intent.Discovery is { } source && (!build || !Sha256Digest.TryParse(source.RuntimeDigest, out _) ||
                !RunKey.TryParse(source.BuildRun, out _) || source.BuildRun == Run ||
                completion == ExecutionCompletion.BuildInspected)) ||
            ((discovery && OutputBinding is not null) != (Discovery is not null)) ||
            (!discovery && completion == ExecutionCompletion.DiscoveryInspected) ||
            (!build && (intent.Audit is null || !Sha256Digest.TryParse(intent.Checker, out _) ||
                completion == ExecutionCompletion.BuildInspected)) ||
            (OutputBinding is not null && (completion is not (ExecutionCompletion.BuildInspected or ExecutionCompletion.DiscoveryInspected) || ExitCode != 0 ||
                Signal is not null || !Sha256Digest.TryParse(OutputBinding, out binding))) ||
            (Signal is not null && !IsLinuxSignal(Signal)))
        {
            return false;
        }

        var observed = new Settlement
        {
            ExitCode = ExitCode, Signaled = Signal is not null, Contained = Contained,
            StandardOutputClosed = StdoutClosed, StandardErrorClosed = StderrClosed,
            AcceptedReply = AcceptedReply, FailedReply = FailedReply,
            OutputBinding = binding,
        };
        ExecutionOutcome decision = observed.Decide(completion);
        return decision != ExecutionOutcome.Unresolved && decision.ToString() == Outcome;
    }

    // The launcher can report a native signal number without a portable enum name.
    private static bool IsLinuxSignal(string value) =>
        Enum.TryParse(value, out PosixSignal signal) && signal.ToString() == value &&
        (Enum.IsDefined(signal) || (int)signal is >= 1 and <= 64);
}
