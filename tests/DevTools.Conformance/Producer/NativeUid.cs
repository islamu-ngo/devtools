namespace DevTools.Conformance.Producer;

internal sealed record NativeUid
{
    internal NativeUid(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith('-') || value.Any(char.IsControl))
        {
            throw new InvalidDataException("Invalid opaque test identity.");
        }

        Value = value;
    }

    internal string Value { get; }
}
