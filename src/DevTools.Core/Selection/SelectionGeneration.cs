using DevTools.Core.Identity;

namespace DevTools.Core.Selection;

public readonly record struct SelectionGeneration(Sha256Digest Declarations, Sha256Digest Policy)
{
    public bool IsValid => Declarations.IsValid && Policy.IsValid;
}
