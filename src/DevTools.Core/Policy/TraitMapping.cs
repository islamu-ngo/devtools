using DevTools.Core.Identity;

namespace DevTools.Core.Policy;

public sealed record TraitMapping
{
    public required string Claim { get; init; }
    public required string Scenario { get; init; }
    public required string Occurrence { get; init; }
    public string? Secondary { get; init; }

    public bool IsValid
    {
        get
        {
            string[] keys = Secondary is null ? [Claim, Scenario, Occurrence] : [Claim, Scenario, Occurrence, Secondary];
            return keys.All(key => IdentifierRules.IsIdentifier(key)) &&
                keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() == keys.Length;
        }
    }
}
