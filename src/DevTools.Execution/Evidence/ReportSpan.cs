using System.Globalization;

namespace DevTools.Execution.Evidence;

internal sealed record ReportSpan(string TraceId, string? SpanId, string? SpanType, string? ParentSpanId,
    string? Status, IReadOnlyDictionary<string, string?> Tags, bool HasEvents, bool HasException,
    ExceptionIdentity Exception, CompanionDefect Defects)
{
    internal bool AddressValid => TraceId.Length == 32 && SpanId is { Length: 16 } &&
        TraceId.All(char.IsAsciiHexDigitLower) && SpanId.All(char.IsAsciiHexDigitLower);

    internal bool Clean => Status == "Unset" && !HasEvents && Exception == default;

    // Counts, timings and diagnostics affect settlement, not the identity of this session.
    internal bool MatchesSession(string filter) => AddressValid &&
        Guid.TryParseExact(Tag("tunit.session.id"), "D", out Guid id) && id != Guid.Empty && Tag("tunit.filter") == filter;

    internal bool HasCount(int expected) => Tag("tunit.test.count") == expected.ToString(CultureInfo.InvariantCulture);

    internal bool MatchesCase(ObservedRow row, string assembly, string session) =>
        Tag("tunit.test.node_uid") == row.Uid && Tag("tunit.test.method") == row.Method &&
        Tag("tunit.assembly.name") == assembly && Tag("tunit.session.id") == session;

    internal int? RetryPosition(bool allowImplicitZero)
    {
        const string Key = "tunit.test.retry_attempt";
        if (allowImplicitZero && !Tags.ContainsKey(Key))
        {
            return 0;
        }
        return int.TryParse(Tag(Key), NumberStyles.None, CultureInfo.InvariantCulture, out int index) ? index : null;
    }

    internal bool MatchesOutcome(Core.Evidence.AttemptOutcome outcome) => outcome switch
    {
        Core.Evidence.AttemptOutcome.Passed => Status == "Unset" && Tag("test.case.result.status") == "pass",
        Core.Evidence.AttemptOutcome.Failed or Core.Evidence.AttemptOutcome.Error =>
            Status == "Error" && Tag("test.case.result.status") == "fail",
        _ => false,
    };

    // The qualified producer starts a separate trace for the session and for each case.
    // With unique addresses and one parent per child, a cycle or orphan cannot be reached from a root.
    internal static bool HasRootedTraces(IReadOnlyList<ReportSpan> spans)
    {
        var roots = new HashSet<string>(StringComparer.Ordinal);
        var reachable = new List<ReportSpan>();
        foreach (ReportSpan span in spans)
        {
            bool root = span.SpanType is "test session" or "test case";
            if (root != (span.ParentSpanId is null) || (root && !roots.Add(span.TraceId)))
            {
                return false;
            }
            if (root)
            {
                reachable.Add(span);
            }
        }
        var children = spans.ToLookup(span => (span.TraceId, span.ParentSpanId));
        for (int i = 0; i < reachable.Count; i++)
        {
            ReportSpan parent = reachable[i];
            reachable.AddRange(children[(parent.TraceId, parent.SpanId)]);
        }
        return reachable.Count == spans.Count;
    }

    internal string? Tag(string name) => Tags.GetValueOrDefault(name);
}
