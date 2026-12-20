using DevTools.Core.Identity;

namespace DevTools.Core.Selection;

/// <summary>Equality with a previously resolved intent. Never an authorization token.</summary>
public readonly record struct SelectionReference
{
    private const string _prefix = "v1:";

    private SelectionReference(Sha256Digest digest) => Digest = digest;

    public Sha256Digest Digest { get; }
    public bool IsValid => Digest.IsValid;

    public static bool TryParse(ReadOnlySpan<char> text, out SelectionReference reference)
    {
        reference = default;
        if (!text.StartsWith(_prefix, StringComparison.Ordinal) ||
            !Sha256Digest.TryParse(text: text[_prefix.Length..], digest: out var digest))
        {
            return false;
        }

        reference = new SelectionReference(digest);
        return true;
    }

    internal static SelectionReference Create(ResolvedRequest request) =>
        new(SelectionCommitment.Compute(request));

    public override string ToString() => IsValid ? _prefix + Digest.Hex : string.Empty;
}
