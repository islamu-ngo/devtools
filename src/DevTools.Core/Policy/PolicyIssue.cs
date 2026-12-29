namespace DevTools.Core.Policy;

public enum PolicyIssue
{
    MissingApproval = 1,
    AuthorityMismatch,
    BindingMismatch,
    StaleApproval,
    StaleRevocation,
    DeclarationDrift,
    SelectionDrift,
    LimitExceeded,
    UnapprovedConfiguration,
    UnregisteredAudit,
    EffectDenied,
    UnregisteredBuild,
    UnsupportedBuild,
    MissingBuild,
    MembershipUnavailable,
}
