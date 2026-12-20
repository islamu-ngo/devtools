using DevTools.Core.Catalog;

namespace DevTools.Core.Policy;

public sealed record PolicyBlocked(PolicyIssue Reason, ConfigurationKey? Configuration = null) : PolicyDecision;
