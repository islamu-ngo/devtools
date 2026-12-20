using DevTools.Core.Identity;

namespace DevTools.Core.Catalog;

/// <summary>Reviewed semantic occurrence, never an opaque runner UID.</summary>
public readonly record struct OccurrenceKey
{
    private OccurrenceKey(string value) => Value = value;

    public string Value { get; }
    public bool IsValid => Value is not null;

    public static bool TryCreate(string value, out OccurrenceKey key)
    {
        key = IdentifierRules.IsIdentifier(value) ? new OccurrenceKey(value) : default;
        return key.IsValid;
    }
}
