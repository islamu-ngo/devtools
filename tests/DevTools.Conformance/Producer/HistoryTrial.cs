using System.Collections.Immutable;
using DevTools.Conformance.Producer.Expectations;

namespace DevTools.Conformance.Producer;

internal sealed class HistoryTrial(FixtureModule module, ExpectedHistories expected)
{
    private readonly CompanionReport _reports = new(module);

    internal async Task VerifyAsync()
    {
        var discovery = new FixtureLaunch(Module: module, Selection: TrialFilter.DiscoveryOnly);
        ImmutableArray<DiscoveredCase> rows = await discovery.DiscoverAsync();
        string[] required = [expected.Method, expected.Sentinel, expected.Override.Method,
            expected.Suppressed.Method, expected.Skipped.Method, expected.Cancelled.Method, expected.Cooperative.Method];
        if (!required.Order(StringComparer.Ordinal).SequenceEqual(rows.Select(row => row.Method).Order(StringComparer.Ordinal)))
        {
            throw new InvalidDataException("Alpha discovery changed.");
        }

        DiscoveredCase original = rows.Single(row => row.Method == expected.Method);
        await VerifyRetriesAsync(original);
        await VerifyOverrideAsync(rows.Single(row => row.Method == expected.Override.Method));
        await VerifyMissingResultsAsync(rows);
        await VerifyReporterDisabledAsync(original);
        Console.WriteLine("Alpha: original failures, repeated attempts, override and omissions distinguished.");
    }

    private async Task VerifyRetriesAsync(DiscoveredCase original)
    {
        var launch = new FixtureLaunch(Module: module, Selection: TrialFilter.Tree(expected.Filter));
        if ((await launch.DiscoverAsync()).Single().Uid != original.Uid ||
            !expected.Trials.Select(trial => trial.Scenario).SequenceEqual([Scenario.Clean, Scenario.RetryOnce, Scenario.RetryTwice]))
        {
            throw new InvalidDataException("Missing combined filter identity or retry control.");
        }

        NativeRun? clean = null;
        foreach (RetryHistory trial in expected.Trials)
        {
            NativeRun run = await (launch with { Scenario = trial.Scenario }).ExecuteAsync();
            run.RequireExit(expected: 0);
            run.RequireBodies(trial.Bodies.Select(outcome => new BodyEntry(Occurrence: expected.Occurrence, Outcome: outcome)));
            if (trial.Scenario == Scenario.Clean)
            {
                clean = run;
            }
            else if (trial.Scenario == Scenario.RetryOnce)
            {
                // Simulate post-processing with a genuine final-only companion from the same test.
                FileInfo passingReport = clean?.Results.EnumerateFiles("*.tunit-report.json").Single()
                    ?? throw new InvalidDataException("Missing clean consolidation control.");
                DirectoryInfo merged = run.Results.CreateSubdirectory("merged");
                passingReport.CopyTo(Path.Combine(merged.FullName, passingReport.Name));
                if (!expected.Consolidated.Merged.SequenceEqual(clean.Bodies.Select(entry => entry.Outcome)))
                {
                    throw new InvalidDataException("The merged control must show only a clean final attempt.");
                }
            }

            NativeHistory history = _reports.Reconcile(run: run, selected: [original])[original.Uid];
            if (history.Conclusion != trial.Conclusion || !history.Attempts.SequenceEqual(trial.Bodies) ||
                history.Attempts[^1] != AttemptOutcome.Passed)
            {
                throw new InvalidDataException("Counts-only success hid original attempts.");
            }

            if (trial.Scenario == Scenario.RetryOnce &&
                (!history.Attempts.SequenceEqual(expected.Consolidated.Original) ||
                 history.Conclusion != expected.Consolidated.Conclusion))
            {
                throw new InvalidDataException("Consolidation replaced the original failure.");
            }
        }
    }

    private async Task VerifyOverrideAsync(DiscoveredCase row)
    {
        var launch = new FixtureLaunch(Module: module, Selection: TrialFilter.Exact(row.Uid));
        NativeRun clean = await launch.ExecuteAsync();
        clean.RequireExit(expected: 0);
        clean.RequireBodies([new BodyEntry(Occurrence: expected.Override.Occurrence, Outcome: AttemptOutcome.Passed)]);
        NativeHistory control = _reports.Reconcile(run: clean, selected: [row])[row.Uid];

        NativeRun changed = await (launch with { Scenario = Scenario.Override }).ExecuteAsync();
        changed.RequireExit(expected: 0);
        changed.RequireBodies(Entries(expected.Override));
        NativeHistory overridden = _reports.Reconcile(run: changed, selected: [row])[row.Uid];
        if (control.Conclusion != Conclusion.Clean || overridden.Conclusion != expected.Override.Conclusion ||
            !overridden.Attempts.SequenceEqual(control.Attempts))
        {
            throw new InvalidDataException("The overridden failure is not distinguishable from a clean assertion.");
        }
    }

    private async Task VerifyMissingResultsAsync(ImmutableArray<DiscoveredCase> rows)
    {
        DiscoveredCase hidden = rows.Single(row => row.Method == expected.Suppressed.Method);
        var suppress = new FixtureLaunch(Module: module, Selection: TrialFilter.Exact(hidden.Uid)) { Scenario = Scenario.Suppress };
        NativeRun missing = await suppress.ExecuteAsync();
        missing.RequireExit(expected: 8);
        missing.RequireBodies(Entries(expected.Suppressed));
        try
        {
            _reports.Reconcile(run: missing, selected: [hidden]);
            throw new InvalidDataException("Suppressed result counted as complete.");
        }
        catch (MissingOccurrenceException) when (expected.Suppressed.Conclusion == Conclusion.Incomplete)
        {
            Console.WriteLine("Suppressed result refused despite a witnessed body.");
        }

        await RequireIncompleteAsync(occurrence: expected.Skipped, exit: 0, terminal: AttemptOutcome.Skipped);
        await RequireIncompleteAsync(occurrence: expected.Cancelled, exit: 2, terminal: AttemptOutcome.Error);
        await RequireIncompleteAsync(occurrence: expected.Cooperative, exit: 2, terminal: AttemptOutcome.Cancelled);

        async Task RequireIncompleteAsync(ExpectedOccurrence occurrence, int exit, AttemptOutcome terminal)
        {
            DiscoveredCase row = rows.Single(candidate => candidate.Method == occurrence.Method);
            var launch = new FixtureLaunch(Module: module, Selection: TrialFilter.Exact(row.Uid));
            NativeRun run = await launch.ExecuteAsync();
            run.RequireExit(expected: exit);
            run.RequireBodies(Entries(occurrence));
            NativeHistory history = _reports.Reconcile(run: run, selected: [row])[row.Uid];
            if (history.Conclusion != occurrence.Conclusion || history.Attempts.Single() != terminal)
            {
                throw new InvalidDataException("Interrupted or skipped evidence counted as complete.");
            }
        }
    }

    private async Task VerifyReporterDisabledAsync(DiscoveredCase row)
    {
        var launch = new FixtureLaunch(Module: module, Selection: TrialFilter.Exact(row.Uid)) { SuppressCompanion = true };
        NativeRun run = await launch.ExecuteAsync();
        run.RequireExit(expected: 0);
        run.RequireBodies([new BodyEntry(Occurrence: expected.Occurrence, Outcome: AttemptOutcome.Passed)]);
        if (run.Results.EnumerateFiles("*.tunit-report.json").Any())
        {
            throw new InvalidDataException("Disabled reporter still produced a companion.");
        }
    }

    private static IEnumerable<BodyEntry> Entries(ExpectedOccurrence occurrence) =>
        occurrence.Bodies.Select(outcome => new BodyEntry(Occurrence: occurrence.Occurrence, Outcome: outcome));
}
