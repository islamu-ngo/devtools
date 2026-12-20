namespace DevTools.Core.Catalog;

public readonly record struct RequiredOccurrence(
    ResourceKey Scenario,
    ConfiguredModule Module,
    OccurrenceKey Occurrence);
