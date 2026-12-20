namespace DevTools.Core.Policy;

public sealed record PolicyReviewed(AuthorityTier Authority, MembershipKnowledge Membership) : PolicyDecision;
