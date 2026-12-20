using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

public readonly record struct SelectionFact(ResourceKey Value, SelectionOrigin Origin, ConfigurationKey Source);
