namespace DevTools.Core.Identity;

public readonly record struct RunKey
{
    private RunKey(string value) => Value = value;

    public string Value { get; }
    public bool IsValid => Value is not null;

    public static bool TryParse(string value, out RunKey key)
    {
        key = value is { Length: 32 } && value.All(char.IsAsciiHexDigitLower) && value.Any(c => c != '0')
            ? new RunKey(value) : default;
        return key.IsValid;
    }
}
