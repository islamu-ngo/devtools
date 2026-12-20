using DevTools.Core.Identity;

namespace DevTools.Core.Policy;

public readonly record struct DeclarationDigests(Sha256Digest Repository, Sha256Digest Requirements)
{
    public bool IsValid => Repository.IsValid && Requirements.IsValid;

    public Sha256Digest Generation => IsValid
        ? Sha256Digest.Compute(Convert.FromHexString(Repository.Hex + Requirements.Hex))
        : default;
}
