using System.Security.Cryptography;

namespace DevTools.Core.Identity;

public readonly record struct Sha256Digest
{
    private Sha256Digest(string hex) => Hex = hex;

    public string Hex { get; }
    public bool IsValid => Hex is not null;

    public static Sha256Digest Compute(ReadOnlySpan<byte> content) => FromHash(SHA256.HashData(content));

    internal static Sha256Digest FromHash(ReadOnlySpan<byte> hash)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(hash.Length, SHA256.HashSizeInBytes);
        return new Sha256Digest(Convert.ToHexStringLower(hash));
    }

    public static bool TryParse(ReadOnlySpan<char> text, out Sha256Digest digest)
    {
        digest = default;
        if (text.Length != SHA256.HashSizeInBytes * 2)
        {
            return false;
        }

        foreach (char character in text)
        {
            if (!char.IsAsciiHexDigitLower(character))
            {
                return false;
            }
        }

        digest = new Sha256Digest(text.ToString());
        return true;
    }
}
