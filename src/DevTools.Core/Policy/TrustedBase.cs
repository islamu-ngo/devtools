namespace DevTools.Core.Policy;

public readonly record struct TrustedBase
{
    private TrustedBase(string reference, string revision)
    {
        Reference = reference;
        Revision = revision;
    }

    public string Reference { get; }
    public string Revision { get; }
    public bool IsValid => Reference is not null && Revision is not null;

    public static bool TryCreate(string reference, string revision, out TrustedBase identity)
    {
        identity = default;
        if (reference is not { Length: > 0 and <= 256 } || !char.IsAsciiLetterOrDigit(reference[0]) ||
            reference.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '-' or '_' or '/')) ||
            reference.Contains("..", StringComparison.Ordinal) || reference.Split('/').Any(part =>
                part.Length == 0 || part.StartsWith('.') || part.EndsWith('.') || part.EndsWith(".lock", StringComparison.Ordinal)) ||
            revision is not { Length: 40 or 64 } || !revision.All(char.IsAsciiHexDigitLower) || revision.All(c => c == '0'))
        {
            return false;
        }

        identity = new TrustedBase(reference: reference, revision: revision);
        return true;
    }
}
