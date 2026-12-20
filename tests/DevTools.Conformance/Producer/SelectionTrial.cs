using System.Collections.Immutable;
using DevTools.Conformance.Producer.Expectations;

namespace DevTools.Conformance.Producer;

internal sealed class SelectionTrial(FixtureModule module, ExpectedMembership expected)
{
    private readonly CompanionReport _reports = new(module);

    internal async Task VerifyAsync(RowOrder order)
    {
        var all = new FixtureLaunch(Module: module, Selection: TrialFilter.DiscoveryOnly);
        ImmutableArray<DiscoveredCase> discovery = await all.DiscoverAsync();
        var fixedRows = discovery.Where(row => !row.Parameterized).ToDictionary(row => row.Method, StringComparer.Ordinal);
        if (!SameMembers(fixedRows.Keys, expected.Cases) ||
            SameMembers(expected.Overlap.Selected, expected.LateSubstitution) ||
            expected.Overlap.Selected.Length != expected.LateSubstitution.Length)
        {
            throw new InvalidDataException("A missing or substituted requirement was accepted.");
        }

        DiscoveredCase singleton = fixedRows[expected.Singleton.Selected.Single()];
        DiscoveredCase variant = fixedRows[expected.CaseDistinct.Selected.Single()];
        if (!singleton.Traits.Where(trait => trait.Key == "Role").Select(trait => trait.Value)
                .SequenceEqual(["reader", "writer"], StringComparer.Ordinal) ||
            expected.Overlap.Selected.Select(name => fixedRows[name].Display).Distinct(StringComparer.Ordinal).Count() != 1)
        {
            throw new InvalidDataException("Repeated traits or colliding displays were lost.");
        }

        await VerifyTreeAsync(selection: expected.Singleton, matches: [singleton, variant], shouldMatchClaim: false);
        await VerifyTreeAsync(selection: expected.CaseDistinct, matches: [singleton, variant], shouldMatchClaim: false);
        await VerifyTreeAsync(
            selection: expected.Overlap,
            matches: [.. expected.Overlap.Selected.Select(name => fixedRows[name])],
            shouldMatchClaim: true);
        await VerifyNonMatchAsync();
        foreach (ExpectedSelection claim in new[] { expected.Singleton, expected.CaseDistinct, expected.Overlap })
        {
            await VerifyExactAsync([.. claim.Selected.Select(name => fixedRows[name])]);
        }

        var conflict = new FixtureLaunch(Module: module,
            Selection: TrialFilter.Conflicting(expression: expected.Singleton.Filter, identity: singleton.Uid));
        NativeRun rejected = await conflict.ExecuteAsync();
        rejected.RequireExit(expected: 5);
        rejected.RequireBodies(expected: []);
        await VerifyReorderingAsync(discovery: discovery, expectedOrder: order);
        Console.WriteLine("Beta: exact UID binding confirmed; case-folding trait filters and unstable rows excluded.");
    }

    private async Task VerifyTreeAsync(
        ExpectedSelection selection,
        ImmutableArray<DiscoveredCase> matches,
        bool shouldMatchClaim)
    {
        var launch = new FixtureLaunch(Module: module, Selection: TrialFilter.Tree(selection.Filter));
        ImmutableArray<DiscoveredCase> observed = await launch.DiscoverAsync();
        if (!SameMembers(observed.Select(row => row.Uid), matches.Select(row => row.Uid)))
        {
            throw new InvalidDataException("Native trait filter behavior changed; requalification required.");
        }

        // The observed broader matches are a negative control, never an execution selection.
        bool matchesClaim = SameMembers(observed.Select(row => row.Method), selection.Selected);
        if (matchesClaim != shouldMatchClaim)
        {
            throw new InvalidDataException("A case-distinct claim was widened or the overlap lost an owner.");
        }

        if (!matchesClaim)
        {
            Console.WriteLine("Refused widened trait selection before execution.");
        }
    }

    private async Task VerifyNonMatchAsync()
    {
        var absent = new FixtureLaunch(Module: module, Selection: TrialFilter.Tree(expected.Absent.Filter));
        NativeRun run = await absent.ExecuteAsync();
        run.RequireExit(expected: 8);
        run.RequireBodies(expected: []);
        if (!expected.Absent.Selected.IsEmpty || run.Results.EnumerateFiles().Any())
        {
            throw new InvalidDataException("Nonmatching request produced execution evidence.");
        }
    }

    private async Task VerifyExactAsync(ImmutableArray<DiscoveredCase> selected)
    {
        ImmutableArray<NativeUid> ids = [.. selected.Select(row => row.Uid)];
        var exact = new FixtureLaunch(Module: module, Selection: TrialFilter.Exact(ids));
        ImmutableArray<DiscoveredCase> filtered = await exact.DiscoverAsync();
        if (!SameMembers(filtered.Select(row => row.Uid), ids) ||
            selected.Any(row => !SameBinding(row, filtered.Single(candidate => candidate.Uid == row.Uid))))
        {
            throw new InvalidDataException("UID discovery changed.");
        }

        NativeRun run = await exact.ExecuteAsync();
        run.RequireExit(expected: 0);
        var histories = _reports.Reconcile(run: run, selected: selected);
        if (histories.Values.Any(history => history.Conclusion != Conclusion.Clean) ||
            !SameMembers(run.Bodies, selected.Select(row => new BodyEntry(Occurrence: row.Method, Outcome: AttemptOutcome.Passed))))
        {
            throw new InvalidDataException("Selected UID histories or independent body identities disagree.");
        }
    }

    private async Task VerifyReorderingAsync(ImmutableArray<DiscoveredCase> discovery, RowOrder expectedOrder)
    {
        var reversed = new FixtureLaunch(Module: module, Selection: TrialFilter.DiscoveryOnly) { Direction = RowDirection.Reverse };
        ImmutableArray<DiscoveredCase> second = await reversed.DiscoverAsync();
        DiscoveredCase[] unstable = [.. discovery.Where(row => row.Parameterized)];
        if (unstable.Length != expectedOrder.Forward.Length || unstable.Length < 2 ||
            !SameMembers(unstable.Select(row => row.Uid), second.Where(row => row.Parameterized).Select(row => row.Uid)) ||
            expectedOrder.Conclusion != Conclusion.Incomplete)
        {
            throw new InvalidDataException("Missing unstable data-source controls.");
        }

        var forwardBodies = new List<string>();
        var reverseBodies = new List<string>();
        foreach (DiscoveredCase row in unstable)
        {
            DiscoveredCase counterpart = second.Single(other => other.Uid == row.Uid);
            if (row.Method != expectedOrder.Method || !SameBinding(row, counterpart))
            {
                throw new InvalidDataException("Expected an indistinguishable discovery pair.");
            }

            var launch = new FixtureLaunch(Module: module, Selection: TrialFilter.Exact(row.Uid));
            string first = await ObserveMarkerAsync(launch: launch, row: row);
            string last = await ObserveMarkerAsync(launch: launch with { Direction = RowDirection.Reverse }, row: counterpart);
            if (first == last)
            {
                throw new InvalidDataException("Reordered source did not switch semantic identity.");
            }

            forwardBodies.Add(first);
            reverseBodies.Add(last);
        }

        if (!SameMembers(forwardBodies, expectedOrder.Forward) || !SameMembers(reverseBodies, expectedOrder.Reverse))
        {
            throw new InvalidDataException("Incomplete semantic row controls.");
        }
    }

    private async Task<string> ObserveMarkerAsync(FixtureLaunch launch, DiscoveredCase row)
    {
        NativeRun run = await launch.ExecuteAsync();
        run.RequireExit(expected: 0);
        NativeHistory history = _reports.Reconcile(run: run, selected: [row])[row.Uid];
        BodyEntry entry = run.Bodies.Single();
        if (entry.Outcome != AttemptOutcome.Passed || history.Conclusion != Conclusion.Clean)
        {
            throw new InvalidDataException("The intentionally ambiguous pair must have identical passing results.");
        }

        return entry.Occurrence;
    }

    private static bool SameBinding(DiscoveredCase original, DiscoveredCase candidate) =>
        original.Uid == candidate.Uid && original.Method == candidate.Method &&
        original.Namespace == candidate.Namespace && original.ClassName == candidate.ClassName &&
        original.Display == candidate.Display &&
        original.Parameterized == candidate.Parameterized && original.Traits.SequenceEqual(candidate.Traits);

    private static bool SameMembers<T>(IEnumerable<T> observed, IEnumerable<T> required)
    {
        var remaining = required.ToHashSet();
        return remaining.Count == required.Count() && observed.All(remaining.Remove) && remaining.Count == 0;
    }
}
