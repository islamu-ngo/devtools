namespace DevTools.Execution.Evidence;

internal readonly record struct NativeUid
{
    private NativeUid(string value) => Value = value;
    internal string Value { get; }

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
