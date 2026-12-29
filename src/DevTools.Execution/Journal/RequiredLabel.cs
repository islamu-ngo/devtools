using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Selection;

namespace DevTools.Execution.Journal;

/// <summary>A scenario edge in the enclosing intent's configured module, not a physical test ID.</summary>
internal sealed record RequiredLabel(string Source, string Scenario, string Occurrence)
{
    internal static RequiredLabel From(ProofEdge edge) =>
        new(Source: edge.Source.Value, Scenario: edge.Scenario.Id, Occurrence: edge.Observation.Occurrence.Value);

    internal bool Valid() => ConfigurationKey.TryCreate(Source, out _) && IdentifierRules.IsQualified(Scenario) &&
        OccurrenceKey.TryCreate(Occurrence, out _);

    internal ProofEdge Bind(ConfiguredModule owner)
    {
        if (!ConfigurationKey.TryCreate(Source, out var source) ||
            !ResourceKey.TryCreate(owner.Project.Repository, ResourceKind.Scenario, Scenario, out var scenario) ||
            !OccurrenceKey.TryCreate(Occurrence, out var occurrence))
        {
            throw new InvalidDataException("Invalid frozen obligation.");
        }
        return new ProofEdge(Source: source, Scenario: scenario,
            Observation: new ObservationKey(Module: owner, Occurrence: occurrence));
    }
}
