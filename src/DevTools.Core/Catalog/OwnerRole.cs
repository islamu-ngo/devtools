using DevTools.Core.Identity;

namespace DevTools.Core.Catalog;

/// <summary>Accountability for a declaration, independent of any project's execution role.</summary>
public readonly record struct OwnerRole
{
    private OwnerRole(string value) => Value = value;

    public string Value { get; }
    public bool IsValid => Value is not null;

    public static bool TryCreate(string value, out OwnerRole role)
    {
        role = IdentifierRules.IsIdentifier(value) ? new OwnerRole(value) : default;
        return role.IsValid;
    }
}
