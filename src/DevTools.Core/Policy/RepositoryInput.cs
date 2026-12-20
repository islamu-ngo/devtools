using System.Buffers;
using System.Text;

namespace DevTools.Core.Policy;

/// <summary>A portable declaration locator. The execution layer must still prove physical containment.</summary>
public readonly record struct RepositoryInput
{
    private static readonly SearchValues<char> _forbidden = SearchValues.Create("\\:*?\"<>|");

    private RepositoryInput(string value) => Value = value;

    public string Value { get; }
    public bool IsValid => Value is not null;

    public static bool TryCreate(string value, out RepositoryInput input)
    {
        input = default;
        if (string.IsNullOrWhiteSpace(value) || !value.IsNormalized(NormalizationForm.FormC) ||
            value.AsSpan().ContainsAny(_forbidden) || value.Any(char.IsControl))
        {
            return false;
        }

        foreach (Range segment in value.AsSpan().Split('/'))
        {
            ReadOnlySpan<char> part = value.AsSpan(segment);
            if (part.IsEmpty || part[^1] is ' ' or '.' || part[0] == ' ')
            {
                return false;
            }
        }

        input = new RepositoryInput(value);
        return true;
    }
}
