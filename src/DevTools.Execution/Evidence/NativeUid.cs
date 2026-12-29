using DevTools.Execution.Membership;

namespace DevTools.Execution.Evidence;

internal readonly record struct NativeUid
{
    private NativeUid(string value) => Value = value;
    internal string Value { get; }

    internal static bool IsSupportedBatch(DiscoveredOccurrence[] rows) =>
        rows.Length > 0 && rows.Sum(row => (long)row.Uid.Length + 1) <= 32 * 1024 &&
        rows.All(row => TryParse(row.Uid, out _));

    internal static bool TryParse(string value, out NativeUid id)
    {
        id = default;
        if (string.IsNullOrEmpty(value) || value.Length > 1024 || !char.IsAsciiLetterOrDigit(value[0]) ||
            value.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-')))
        {
            return false;
        }
        id = new NativeUid(value);
        return true;
    }
}
