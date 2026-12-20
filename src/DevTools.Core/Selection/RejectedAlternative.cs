using System.Collections.Immutable;
using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

public sealed record RejectedAlternative(ConfigurationRow Row, ImmutableArray<ResourceKind> Conflicts);
