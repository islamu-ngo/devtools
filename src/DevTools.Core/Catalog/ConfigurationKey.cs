using DevTools.Core.Identity;

namespace DevTools.Core.Catalog;

public readonly record struct ConfigurationKey
{
    private ConfigurationKey(string value) => Value = value;

    public string Value { get; }
    public bool IsValid => Value is not null;

    public static bool TryCreate(string value, out ConfigurationKey key)
    {
        key = default;
        if (!IdentifierRules.IsIdentifier(value))
        {
            return false;
        }

        key = new ConfigurationKey(value);
        return true;
    }
}
