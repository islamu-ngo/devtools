using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Cases;

internal static class CaseControls
{
    internal static async Task VerifyTransportAsync()
    {
        const int Limit = 32 * 1024 * 1024;
        var buffer = new byte[Limit + 1];
        Array.Fill(buffer, (byte)' ');
        buffer[Limit - 1] = (byte)']';
        using var exact = new MemoryStream(buffer, index: 0, count: Limit, writable: false);
        string text = await DiscoveryOutput.ReadAsync(exact, CancellationToken.None);
        if (text.Length != Limit || text[^1] != ']')
        {
            throw new InvalidDataException("Discovery stdout was truncated.");
        }
        using var excess = new MemoryStream(buffer, writable: false);
        try
        {
            await DiscoveryOutput.ReadAsync(excess, CancellationToken.None);
            throw new InvalidOperationException("Oversized discovery stdout was accepted.");
        }
        catch (InvalidDataException) when (excess.Position == excess.Length)
        {
            // The producer cannot remain blocked writing the remainder.
        }
        using var invalid = new MemoryStream([0xff]);
        try
        {
            await DiscoveryOutput.ReadAsync(invalid, CancellationToken.None);
        }
        catch (DecoderFallbackException)
        {
            return;
        }
        throw new InvalidDataException("Malformed UTF-8 was silently replaced.");
    }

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
