using System.Buffers;

namespace DevTools.Core.Identity;

public static class IdentifierRules
{
    public const int MaximumLength = 128;
    private static readonly SearchValues<char> _allowed =
        SearchValues.Create("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-_.");

    public static bool IsToken(ReadOnlySpan<char> value) =>
        value.Length is > 0 and <= MaximumLength &&
        char.IsAsciiLetterOrDigit(value[0]) &&
        !value.ContainsAnyExcept(_allowed) &&
        !value.Contains('.');

    public static bool IsIdentifier(ReadOnlySpan<char> value)
    {
        if (value.Length is 0 or > MaximumLength)
        {
            return false;
        }

        foreach (Range segment in value.Split('.'))
        {
            if (!IsToken(value[segment]))
            {
                return false;
            }
        }

        return true;
    }

    public static bool IsQualified(ReadOnlySpan<char> value)
    {
        int separator = value.IndexOf('.');
        return value.Length <= MaximumLength && separator > 0 &&
            IsToken(value[..separator]) && IsToken(value[(separator + 1)..]);
    }
}
