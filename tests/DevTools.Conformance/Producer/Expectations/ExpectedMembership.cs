using System.Collections.Immutable;

namespace DevTools.Conformance.Producer.Expectations;

internal sealed record ExpectedMembership
{
    public required string Module { get; init; }
    public required ImmutableArray<string> Cases { get; init; }
    public required ExpectedSelection Singleton { get; init; }
    public required ExpectedSelection Overlap { get; init; }
    public required ExpectedSelection CaseDistinct { get; init; }
    public required ExpectedSelection Absent { get; init; }
    public required ImmutableArray<string> LateSubstitution { get; init; }
}
