using DevTools.Core.Evidence;

namespace DevTools.Execution.Evidence;

/// <summary>Bind each attempt to its case and body, independently of publication completeness.</summary>
internal sealed class AttemptIndex
{
    private readonly record struct LinkedCase(ReportSpan Test, int? Position);

    private readonly Dictionary<string, ReportSpan?> _cases = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ReportSpan?> _bodies = new(StringComparer.Ordinal);
    private readonly HashSet<(string Trace, string? Span)> _collisions = [];
    private readonly HashSet<string> _observed = new(StringComparer.Ordinal);
    private readonly string _assembly;
    private readonly string _session;

    internal AttemptIndex(string assembly, ReportSpan session, IReadOnlyList<ReportSpan> spans)
    {
        _assembly = assembly;
        _session = session.Tag("tunit.session.id") ?? throw new InvalidDataException("Unbound session.");
        var addresses = new HashSet<(string Trace, string? Span)>();
        foreach (ReportSpan span in spans)
        {
            Defects |= span.Defects;
            // A second case or body competes for the role even when its own address is damaged.
            switch (span.SpanType)
            {
                case "test case": Register(_cases, span); break;
                case "test body": Register(_bodies, span); break;
                default: OtherFailure |= !span.Clean; break;
            }
            if (!span.AddressValid)
            {
                Defects |= CompanionDefect.Record;
                continue;
            }
            var address = (span.TraceId, span.SpanId);
            if (!addresses.Add(address))
            {
                Defects |= CompanionDefect.AmbiguousTrace;
                _collisions.Add(address);
            }
        }
        // Only walk a graph with unique, valid addresses.
        if (Defects == CompanionDefect.None && !ReportSpan.HasRootedTraces(spans))
        {
            Defects |= CompanionDefect.Ancestry;
        }
    }

    internal CompanionDefect Defects { get; private set; }
    internal bool OtherFailure { get; }
    internal bool Covered => _observed.Count == _cases.Count && _observed.Count == _bodies.Count;

    private void Register(Dictionary<string, ReportSpan?> entries, ReportSpan span)
    {
        if (!entries.TryAdd(span.TraceId, span))
        {
            Defects |= CompanionDefect.AmbiguousTrace;
            // Retain the contested role for coverage without choosing a winner by input order.
            entries[span.TraceId] = null;
        }
    }

    private ReportSpan? UniqueSpan(Dictionary<string, ReportSpan?> roles, string trace) =>
        roles.GetValueOrDefault(trace) is { AddressValid: true } span && !_collisions.Contains((trace, span.SpanId))
            ? span : null;

    internal OccurrenceHistory Bind(ObservedRow row)
    {
        bool clean = !row.HasDiagnostic;
        bool bodyFailed = false;
        var history = row.ClassifyHistory();
        var links = ResolveLinks(row, history);
        // The primary may be first or last. Reconcile all positions before applying the
        // terminal diagnostic; a truncated or padded array cannot identify its recipient.
        int? last = history == ObservedRow.HistoryKind.Retried
            ? row.FinalPosition(links.Select(link => link.Position)) : null;
        var owners = IndexPositions(links);
        foreach (var (test, position) in links)
        {
            // The case identifies a position. Only its unique child can establish a body failure.
            if (UniqueSpan(_bodies, test.TraceId) is not { } body || body.ParentSpanId != test.SpanId)
            {
                Defects |= CompanionDefect.Attempt;
                continue;
            }
            if (history == ObservedRow.HistoryKind.Single)
            {
                bodyFailed |= HasBodyFailure((test, body), row.Terminal, row.SingleException());
            }
            if (position is not int index || owners[index] is null || index >= row.Attempts.Length ||
                !test.MatchesOutcome(row.Attempts[index].Outcome))
            {
                Defects |= CompanionDefect.Attempt;
                continue;
            }
            var attempt = row.Attempts[index];
            clean &= test.Clean && body.Clean && attempt.Outcome == AttemptOutcome.Passed;
            if (history == ObservedRow.HistoryKind.Retried)
            {
                var identity = new ExceptionIdentity(attempt.ExceptionType);
                bodyFailed |= HasBodyFailure((test, body), attempt, index == last ? identity.Include(row.Terminal.ExceptionType) : identity);
            }
        }
        if (owners.Count != row.Attempts.Length || row.AdditionalTraces.Length + 1 != row.Attempts.Length)
        {
            Defects |= CompanionDefect.Attempt;
        }
        return new OccurrenceHistory(Attempts: [.. row.Attempts.Select(item => item.Outcome)], Terminal: row.Terminal.Outcome,
            RetryCount: row.RetryCount, BodyFailed: bodyFailed, TraceComplete: clean);
    }

    // Resolve ownership before inspecting any bodies. A repeated link prevents settlement,
    // but only a distinct case competes for the indexed exception.
    private Dictionary<int, string?> IndexPositions(List<LinkedCase> links)
    {
        var owners = new Dictionary<int, string?>();
        foreach (var (test, position) in links)
        {
            if (position is int index && !owners.TryAdd(index, test.TraceId))
            {
                Defects |= CompanionDefect.Attempt;
                if (owners[index] != test.TraceId)
                {
                    owners[index] = null;
                }
            }
        }
        return owners;
    }

    private List<LinkedCase> ResolveLinks(ObservedRow row, ObservedRow.HistoryKind history)
    {
        var links = new List<LinkedCase>();
        if (Resolve(row, row.PrimaryTrace, primary: true) is { } primary)
        {
            links.Add(primary);
        }
        if (history != ObservedRow.HistoryKind.Retried && !row.AdditionalTraces.IsEmpty)
        {
            Defects |= CompanionDefect.Attempt;
            return links;
        }
        foreach (var trace in row.AdditionalTraces)
        {
            if (Resolve(row, trace, primary: false) is { } additional)
            {
                links.Add(additional);
            }
        }
        return links;
    }

    private LinkedCase? Resolve(ObservedRow row, string? trace, bool primary)
    {
        if (trace is null || UniqueSpan(_cases, trace) is not { } test ||
            (primary && row.PrimarySpan != test.SpanId) || !test.MatchesCase(row, _assembly, _session))
        {
            Defects |= CompanionDefect.Attempt;
            return null;
        }
        if (!_observed.Add(trace))
        {
            Defects |= CompanionDefect.Coverage;
        }
        return new LinkedCase(test, test.RetryPosition(allowImplicitZero: row.HasImplicitAttempt));
    }

    private bool HasBodyFailure((ReportSpan Test, ReportSpan Body) link, ReportAttempt result, ExceptionIdentity diagnostic)
    {
        var identity = link.Test.Exception.Combine(link.Body.Exception).Combine(diagnostic);
        if (identity.Conflicting)
        {
            Defects |= CompanionDefect.Attempt;
        }
        return link.Body.HasException && link.Test.MatchesOutcome(result.Outcome) && result.SupportsBodyFailure(identity);
    }
}
