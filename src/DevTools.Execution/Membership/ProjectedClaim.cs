namespace DevTools.Execution.Membership;

internal sealed record ProjectedClaim(
    string Configuration, string Kind, string Claim, bool IsDefault, bool Ambiguous, string[] Omissions,
    string[] Prerequisites, string[] Members, ProjectedObligation[] Obligations);
