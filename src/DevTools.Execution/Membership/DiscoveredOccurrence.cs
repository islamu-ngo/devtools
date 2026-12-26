using DevTools.Core.Membership;

namespace DevTools.Execution.Membership;

/// <summary>Ephemeral producer identity. The UID and display are never persisted in reviewed membership.</summary>
public sealed record DiscoveredOccurrence(string Uid, string Display, NativeBinding Binding);
