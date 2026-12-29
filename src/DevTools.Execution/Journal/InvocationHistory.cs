using DevTools.Core.Catalog;
using DevTools.Core.Execution;

namespace DevTools.Execution.Journal;

/// <summary>Check even a stopped prefix, without keeping the store's payloads or build input maps in memory.</summary>
internal sealed class InvocationHistory
{
    private enum Phase { Build, Discover, Assert }

    private sealed record Step(Phase Phase, string Configuration, bool Final, ulong StartTicks,
        DateTimeOffset Created, DateTimeOffset Finished, bool Passed)
    {
        // Different launchers may share a clock tick. They cannot run backwards under a single lease.
        internal bool CanPrecede(Step next) => Passed && Finished <= next.Created && StartTicks <= next.StartTicks;
    }

    private sealed record Parent(Guid Boot, RunIntent.Provenance Origin, ComparisonScope? Comparison, int Owners,
        string? Reference, string? Purpose, string? Subject, string? Configuration, string? ReviewedBindings);

    private readonly Dictionary<Guid, (Parent Binding, List<Step> Steps, PeerBindings Peers)> _invocations = [];
    private readonly HashSet<(Guid Boot, int Pid, ulong StartTicks)> _launchers = [];
    private readonly HashSet<(Guid Invocation, ConfiguredModule Owner)> _builds = [];

    internal bool Add(RecoveredRun run)
    {
        // PID reuse is normal. Reusing the exact boot and start tick as well is not independent work.
        if (!_launchers.Add(run.Launcher))
        {
            return false;
        }
        RunIntent intent = run.Intent;
        var parent = intent.Authorization;
        if ((parent?.Invocation ?? intent.Comparison?.Invocation) is not Guid invocation)
        {
            return true;
        }
        int owners = parent?.OwnerCount ?? intent.Comparison!.OwnerCount;
        var binding = new Parent(Boot: run.Launcher.Boot, Origin: intent.Origin, Comparison: intent.Comparison, Owners: owners,
            Reference: parent?.Reference, Purpose: parent?.Purpose, Subject: parent?.Subject,
            Configuration: parent?.Configuration, ReviewedBindings: parent?.ReviewedBindings);
        if (!_invocations.TryGetValue(invocation, out var history))
        {
            history = (binding, [], new PeerBindings());
            _invocations.Add(invocation, history);
        }
        if (history.Binding != binding || history.Steps.Count >= owners * 3 || !history.Peers.Accept(run))
        {
            return false;
        }
        Phase phase = intent.Assertion is not null ? Phase.Assert : intent.Discovery is not null ? Phase.Discover : Phase.Build;
        // Different configuration names must not stand in for different owners, even before discovery finishes.
        if (phase == Phase.Build && (run.Owner is not { } owner || !_builds.Add((invocation, owner))))
        {
            return false;
        }
        history.Steps.Add(new Step(Phase: phase, Configuration: run.Configuration.Value,
            Final: intent.Discovery is { Final: true }, StartTicks: run.Launcher.StartTicks,
            Created: intent.Created, Finished: run.Receipt.Finished, Passed: run.Outcome == ExecutionOutcome.Passed));
        return true;
    }

    internal bool IsSerial()
    {
        foreach (var (binding, steps, _) in _invocations.Values)
        {
            int owners = binding.Owners;
            var configurations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Step[] ordered = [.. steps.OrderBy(step => step.Phase).ThenBy(step => step.Configuration, StringComparer.Ordinal)];
            for (int i = 0; i < ordered.Length; i++)
            {
                Step current = ordered[i];
                // Every phase uses the same ordinal configuration order. Only the last phase may be partial.
                if ((int)current.Phase != i / owners || current.Configuration != ordered[i % owners].Configuration ||
                    current.Final != (binding.Comparison is not null && i == owners * 2 - 1) ||
                    (current.Phase == Phase.Build && !configurations.Add(current.Configuration)) ||
                    (i > 0 && !ordered[i - 1].CanPrecede(current)))
                {
                    return false;
                }
            }
        }
        return true;
    }
}
