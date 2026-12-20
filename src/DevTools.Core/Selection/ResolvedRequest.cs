using System.Collections.Immutable;

namespace DevTools.Core.Selection;

public sealed record ResolvedRequest : SelectionDecision
{
    internal ResolvedRequest(
        SelectionOptions options,
        WorkPlan plan,
        SelectionStrength strength,
        SelectionGeneration generation,
        ImmutableArray<SelectionFact> facts) : base(options)
    {
        Plan = plan;
        Strength = strength;
        Generation = generation;
        Facts = facts;
        Reference = SelectionReference.Create(this);
    }

    public WorkPlan Plan { get; }
    public SelectionStrength Strength { get; }
    public SelectionGeneration Generation { get; }
    public ImmutableArray<SelectionFact> Facts { get; }
    public SelectionReference Reference { get; }
}
