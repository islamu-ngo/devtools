using DevTools.Core.Catalog;
using DevTools.Core.Identity;

namespace DevTools.Core.Selection;

/// <summary>Names a question, not a resolved resource. Only suites and capabilities admit shorthand here.</summary>
public readonly record struct SubjectSelector
{
    private SubjectSelector(OperationKey operation, ResourceKind kind, string name)
    {
        Operation = operation;
        Kind = kind;
        Name = name;
    }

    public OperationKey Operation { get; }
    public ResourceKind Kind { get; }
    public string Name { get; }
    public bool IsValid => Name is not null;

    public static bool TryCreate(OperationKey operation, string name, out SubjectSelector selector)
    {
        ResourceKind kind = operation switch
        {
            OperationKey.Verify => ResourceKind.Capability,
            OperationKey.Test => ResourceKind.Suite,
            OperationKey.Build => ResourceKind.Profile,
            OperationKey.Audit => ResourceKind.Audit,
            _ => default,
        };
        bool valid = ResourceKey.RequiresNamespace(kind)
            ? IdentifierRules.IsToken(name) || IdentifierRules.IsQualified(name)
            : IdentifierRules.IsIdentifier(name);
        selector = valid && kind != default
            ? new SubjectSelector(operation: operation, kind: kind, name: name)
            : default;
        return selector.IsValid;
    }
}
