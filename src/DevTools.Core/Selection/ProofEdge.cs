using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

public readonly record struct ProofEdge(ConfigurationKey Source, ResourceKey Scenario, ObservationKey Observation);
