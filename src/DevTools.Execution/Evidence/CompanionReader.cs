using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DevTools.Core.Evidence;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Evidence;

/// <summary>Inspect original bytes once for both live and recorded assertions.</summary>
public static class CompanionReader
{
    public const int MaximumBytes = 32 * 1024 * 1024;
    private static ExecutionJsonContext Contracts => ExecutionJsonContext.Default;

    public static CompanionInspection Read(ReadOnlyMemory<byte> bytes, IReadOnlyList<DiscoveredOccurrence> expected,
        TraitMapping mapping, string assembly, DateTimeOffset started, DateTimeOffset finished, int exitCode,
        ISet<Guid> publications)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(publications);
        if (bytes.Length is 0 or > MaximumBytes || expected.Count == 0 || started > finished)
        {
            return CompanionInspection.Rejected(CompanionDefect.Envelope);
        }
        ProducerReport? report;
        try
        {
            using JsonDocument document = JsonDocument.Parse(bytes,
                new JsonDocumentOptions { MaxDepth = 32, AllowDuplicateProperties = false });
            report = document.RootElement.Deserialize(Contracts.ProducerReport);
        }
        catch (JsonException)
        {
            return CompanionInspection.Rejected(CompanionDefect.Envelope);
        }
        if (report is not { SchemaVersion: 1 } || report.AssemblyName != assembly ||
            report.TunitVersion != DiscoveryProfile.ReportVersion || report.RuntimeVersion != $".NET {Environment.Version}" ||
            !Guid.TryParseExact(report.PublicationGeneration, "N", out Guid generation) ||
            generation == Guid.Empty || !publications.Add(generation))
        {
            return CompanionInspection.Rejected(CompanionDefect.Envelope);
        }

        CompanionDefect defects = ProducerReport.ValidDuration(report.TotalDurationMs)
            ? CompanionDefect.None : CompanionDefect.Timing;
        var requested = expected.ToDictionary(item => item.Uid, StringComparer.Ordinal);
        var spans = new List<ReportSpan>();
        ReportSpan? session = null;
        foreach (var item in report.Spans)
        {
            if (SpanDecoder.Decode(item) is not { } span)
            {
                if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("spanType", out var type) &&
                    type.ValueKind == JsonValueKind.String && type.ValueEquals("test session"))
                {
                    return CompanionInspection.Rejected(CompanionDefect.Session);
                }
                defects |= CompanionDefect.Record;
                continue;
            }
            if (span.SpanType == "test session")
            {
                if (session is not null || !span.MatchesSession(string.Join(',', expected.Select(row => row.Uid))))
                {
                    return CompanionInspection.Rejected(CompanionDefect.Session);
                }
                session = span;
            }
            spans.Add(span);
        }
        if (session is null || spans.Count(span => span.TraceId == session.TraceId && span.SpanId == session.SpanId) != 1)
        {
            return CompanionInspection.Rejected(CompanionDefect.Session);
        }
        if (!session.HasCount(expected.Count))
        {
            defects |= CompanionDefect.Counters;
        }
        var index = new AttemptIndex(assembly, session, spans);
        var observed = new HashSet<string>(StringComparer.Ordinal);
        var all = new List<ObservedRow>();
        bool clean = exitCode == 0 && !index.OtherFailure;
        bool failed = false;
        foreach (JsonElement element in report.Groups)
        {
            if (Decode(element, Contracts.ReportGroup) is not { } group)
            {
                defects |= CompanionDefect.Record;
                continue;
            }
            var rows = new List<ObservedRow>(group.Tests.Length);
            foreach (JsonElement item in group.Tests)
            {
                if (Decode(item, Contracts.ReportRow) is not { } row)
                {
                    defects |= CompanionDefect.Record;
                    continue;
                }
                ObservedRow facts = row.Decode();
                rows.Add(facts);
                defects |= facts.Defects;
                if (row.StartTime < started || row.EndTime > finished || row.StartTime > row.EndTime ||
                    !requested.TryGetValue(row.Id, out var selected) || !Matches(selected, mapping, group, row))
                {
                    defects |= CompanionDefect.Coverage;
                    continue;
                }
                if (!observed.Add(row.Id))
                {
                    defects |= CompanionDefect.Coverage;
                }
                EvidenceDecision decision = index.Bind(facts).Decision;
                failed |= decision == EvidenceDecision.OriginalFailure;
                clean &= decision == EvidenceDecision.Clean;
            }
            all.AddRange(rows);
            if (Decode(group.Summary, Contracts.ReportCounters)?.Matches(rows) != true)
            {
                defects |= CompanionDefect.Counters;
            }
        }
        defects |= index.Defects;
        if (!index.Covered || observed.Count != requested.Count)
        {
            defects |= CompanionDefect.Coverage;
        }
        if (Decode(report.Summary, Contracts.ReportCounters)?.Matches(all) != true)
        {
            defects |= CompanionDefect.Counters;
        }
        EvidenceDecision result = failed ? EvidenceDecision.OriginalFailure :
            clean && defects == CompanionDefect.None ? EvidenceDecision.Clean : EvidenceDecision.Incomplete;
        return new CompanionInspection(Publication: generation, Decision: result, Defects: defects);
    }

    internal static T? Decode<T>(JsonElement item, JsonTypeInfo<T> contract) where T : class
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }
        try
        {
            return item.Deserialize(contract);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool Matches(DiscoveredOccurrence selected, TraitMapping mapping, ReportGroup group, ReportRow row)
    {
        NativeBinding prior = selected.Binding;
        if (selected.Display != row.DisplayName || prior.Method.Namespace != group.Namespace ||
            prior.Method.Type != group.ClassName || group.ClassName != row.ClassName || prior.Method.Method != row.MethodName ||
            row.CustomProperties.Any(pair => pair is null))
        {
            return false;
        }
        try
        {
            NativeBinding observed = NativeBinding.Bind(module: prior.Observation.Module, method: prior.Method, mapping: mapping,
                traits: row.CustomProperties.Select(pair => KeyValuePair.Create(pair.Key, pair.Value)));
            return prior.Observation == observed.Observation && prior.Claim == observed.Claim &&
                prior.Primary == observed.Primary && prior.Secondary.SequenceEqual(observed.Secondary);
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
