using System.Globalization;
using System.Text;

namespace DevTools.Cli.Completion;

internal sealed record CompletionFrame(string[] Tokens, int Active, string Prefix)
{
    private const int _maximumBytes = 16 * 1024;
    private static readonly UTF8Encoding _strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    internal static async Task<CompletionFrame?> ReadAsync(Stream source, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[_maximumBytes + 1];
        int length = await source.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken);
        if (length is 0 or > _maximumBytes || buffer[length - 1] != '\n')
        {
            return null;
        }

        try
        {
            string[] lines = _strict.GetString(buffer, 0, length - 1).Split('\n');
            if (lines.Length is < 2 or > 129 || lines[0].Split(' ') is not ["v1", var slot, var size] ||
                !Number(slot, out int index) || index >= lines.Length - 1 || !Number(size, out int bytes))
            {
                return null;
            }
            string[] tokens = lines[1..];
            if (tokens.Any(token => token.Any(UnsafeCharacter)))
            {
                return null;
            }
            byte[] active = _strict.GetBytes(tokens[index]);
            return bytes > active.Length ? null : new CompletionFrame(
                Tokens: tokens, Active: index, Prefix: _strict.GetString(active, 0, bytes));
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static bool UnsafeCharacter(char value) =>
        char.IsControl(value) || char.GetUnicodeCategory(value) is UnicodeCategory.Format or
            UnicodeCategory.ParagraphSeparator or UnicodeCategory.LineSeparator ||
        value is '$' or '`' or ';' or '|' or '&' or '<' or '>' or '(' or ')' or '"' or '\'';

    private static bool Number(string value, out int number) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number) &&
        value == number.ToString(CultureInfo.InvariantCulture);
}
