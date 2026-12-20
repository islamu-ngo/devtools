using DevTools.Core.Selection;

namespace DevTools.Core.Policy;

/// <summary>Static disposition of an exact selection. Even reviewed intent is not execution evidence.</summary>
public sealed record OperationResult(ResolvedRequest Request, PolicyDecision Policy);
