using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

public readonly record struct ObservationKey(ConfiguredModule Module, OccurrenceKey Occurrence);
