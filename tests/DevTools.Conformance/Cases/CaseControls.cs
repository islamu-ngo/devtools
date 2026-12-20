using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Cases;

internal static class CaseControls
{
    internal static void VerifyDiscovery(CaseInventory inventory, ImmutableArray<DiscoveredCase> rows)
    {
        DiscoveredCase first = rows[0];
        DiscoveredCase second = rows[1];
        if (inventory.Matches([.. rows.Where(row => row.ClassName != first.ClassName)]) ||
            inventory.Matches(rows.RemoveAt(0)) || inventory.Matches(rows.Add(first)) ||
            inventory.Matches(rows.SetItem(0, second)) ||
            inventory.Matches(rows.SetItem(0, first with { Uid = second.Uid })) ||
            inventory.Matches(rows.SetItem(0, first with { Namespace = first.Namespace + ".Other" })) ||
            inventory.Matches(rows.SetItem(0, first with { Traits = [] })) ||
            inventory.Matches(rows.SetItem(0, first with { Traits = second.Traits })
                .SetItem(1, second with { Traits = first.Traits })))
        {
            throw new InvalidDataException("Incomplete or reassigned case discovery was admitted.");
        }
    }

    internal static void VerifyResults(
        ImmutableArray<DiscoveredCase> rows,
        ImmutableDictionary<NativeUid, NativeHistory> histories,
        JsonElement report)
    {
        NativeUid id = rows[0].Uid;
        var extra = new NativeUid("unreviewed-case");
        NativeHistory clean = histories[id];
        if (CaseTrial.IsCurrent(report: report, admitted: DateTimeOffset.MaxValue) ||
            CaseTrial.AllPassed(rows, histories.Remove(id)) ||
            CaseTrial.AllPassed(rows, histories.Add(extra, clean)) ||
            CaseTrial.AllPassed(rows, histories.Remove(id).Add(extra, clean)) ||
            Accepts(Conclusion.Incomplete, AttemptOutcome.Skipped) ||
            Accepts(Conclusion.OriginalFailure, AttemptOutcome.Failed) ||
            Accepts(Conclusion.OriginalFailure, AttemptOutcome.Passed) ||
            Accepts(Conclusion.OriginalFailure, AttemptOutcome.Failed, AttemptOutcome.Passed))
        {
            throw new InvalidDataException("A stale, incomplete or unclean case receipt qualified.");
        }

        bool Accepts(Conclusion conclusion, params ImmutableArray<AttemptOutcome> attempts) =>
            CaseTrial.AllPassed(rows, histories.SetItem(id, new NativeHistory(Attempts: attempts, Conclusion: conclusion)));
    }
}
