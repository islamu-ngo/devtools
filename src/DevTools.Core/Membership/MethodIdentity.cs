using DevTools.Core.Identity;

namespace DevTools.Core.Membership;

public readonly record struct MethodIdentity(string Namespace, string Type, string Method)
{
    public bool IsValid => IdentifierRules.IsIdentifier(Namespace) &&
        IdentifierRules.IsToken(Type) && IdentifierRules.IsToken(Method);
}
