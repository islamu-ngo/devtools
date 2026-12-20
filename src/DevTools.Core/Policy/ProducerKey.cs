using DevTools.Core.Identity;

namespace DevTools.Core.Policy;

public readonly record struct ProducerKey
{
    private ProducerKey(string value) => Value = value;

    public string Value { get; }
    public bool IsValid => Value is not null;

    public static bool TryCreate(string value, out ProducerKey key)
    {
        key = IdentifierRules.IsIdentifier(value) ? new ProducerKey(value) : default;
        return key.IsValid;
    }
}
