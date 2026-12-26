using System.Text.Json;
using DevTools.Core.Evidence;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Evidence;

/// <summary>Consume only a fresh original publication for the exact launched module and UID batch.</summary>
public static class CompanionReader
{
    public const int MaximumBytes = 32 * 1024 * 1024;

    public static EvidenceDecision Read(ReadOnlyMemory<byte> bytes, IReadOnlyList<DiscoveredOccurrence> expected,
        TraitMapping mapping, string assembly, DateTimeOffset started, DateTimeOffset finished, int exitCode,
        ISet<Guid> publications, out Guid publication)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(publications);
        publication = Guid.Empty;
        if (bytes.Length is 0 or > MaximumBytes || expected.Count == 0)
        {
            return EvidenceDecision.Incomplete;
        }
        using JsonDocument document = JsonDocument.Parse(bytes,
            new JsonDocumentOptions { MaxDepth = 32, AllowDuplicateProperties = false });
        RejectNulls(document.RootElement);
        ProducerReport report = document.RootElement.Deserialize(ExecutionJsonContext.Default.ProducerReport)
            ?? throw new InvalidDataException("Missing companion.");
        if (report.SchemaVersion != 1 || report.AssemblyName != assembly || report.TunitVersion != "1.95.8.0" ||
            report.RuntimeVersion != $".NET {Environment.Version}" ||
            !Guid.TryParseExact(report.PublicationGeneration, "N", out Guid generation) ||
            generation == Guid.Empty || !publications.Add(generation))
        {
            return EvidenceDecision.Incomplete;
        }
        publication = generation;
        var pending = expected.ToDictionary(item => item.Uid, StringComparer.Ordinal);
        var index = new AttemptIndex(report, expected.Select(item => item.Uid));
        bool complete = exitCode == 0 && report.Summary.Matches(report.Groups.SelectMany(group => group.Tests));
        bool failure = false;
        foreach (ReportGroup group in report.Groups)
        {
            complete &= group.Summary.Matches(group.Tests);
            foreach (ReportRow row in group.Tests)
            {
                if (!pending.Remove(row.Id, out var selected) || row.StartTime < started ||
                    row.EndTime > finished || row.StartTime > row.EndTime ||
                    !Matches(selected, mapping, group, row))
                {
                    complete = false;
                    continue;
                }
                EvidenceDecision decision = index.Consume(row).Decision;
                failure |= decision == EvidenceDecision.OriginalFailure;
                complete &= decision == EvidenceDecision.Clean;
            }
        }
        if (failure)
        {
            return EvidenceDecision.OriginalFailure;
        }
        return complete && pending.Count == 0 && index.Complete ? EvidenceDecision.Clean : EvidenceDecision.Incomplete;
    }

    private static void RejectNulls(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Null:
                throw new JsonException("Explicit null in companion evidence.");
            case JsonValueKind.Array:
                foreach (JsonElement value in element.EnumerateArray())
                {
                    RejectNulls(value);
                }
                break;
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    RejectNulls(property.Value);
                }
                break;
        }
    }

    private static bool Matches(DiscoveredOccurrence selected, TraitMapping mapping, ReportGroup group, ReportRow row)
    {
        NativeBinding prior = selected.Binding;
        if (selected.Display != row.DisplayName || prior.Method.Namespace != group.Namespace ||
            prior.Method.Type != group.ClassName || group.ClassName != row.ClassName || prior.Method.Method != row.MethodName)
        {
            return false;
        }
        NativeBinding observed = NativeBinding.Bind(module: prior.Observation.Module, method: prior.Method, mapping: mapping,
            traits: row.CustomProperties.Select(pair => KeyValuePair.Create(pair.Key, pair.Value)));
        return prior.Observation == observed.Observation && prior.Claim == observed.Claim &&
            prior.Primary == observed.Primary && prior.Secondary.SequenceEqual(observed.Secondary);
    }
}
