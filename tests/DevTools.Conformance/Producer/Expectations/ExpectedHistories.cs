using System.Collections.Immutable;
using System.Text.Json;

namespace DevTools.Conformance.Producer.Expectations;

internal sealed record ExpectedHistories
{
    public required string Module { get; init; }
    public required string Filter { get; init; }
    public required string Occurrence { get; init; }
    public required string Method { get; init; }
    public required ImmutableArray<RetryHistory> Trials { get; init; }
    public required string Sentinel { get; init; }
    public required ExpectedOccurrence Override { get; init; }
    public required ExpectedOccurrence Suppressed { get; init; }
    public required ExpectedOccurrence Skipped { get; init; }
    public required ExpectedOccurrence Cancelled { get; init; }
    public required ExpectedOccurrence Cooperative { get; init; }
    public required ExpectedMembership Membership { get; init; }
    public required RowOrder Reordering { get; init; }
    public required ConsolidatedHistory Consolidated { get; init; }
    public required ImmutableArray<JsonElement> RefusedConfiguration { get; init; }
    public required string RefusedManifest { get; init; }
}
