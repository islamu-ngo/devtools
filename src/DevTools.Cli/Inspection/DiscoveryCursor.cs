using System.Globalization;
using System.Text;
using DevTools.Cli.Grammar;
using DevTools.Core.Identity;
using DevTools.Core.Selection;

namespace DevTools.Cli.Inspection;

/// <summary>Stateless consistency check, not an authorization token. Only identifier syntax enters the frame.</summary>
internal sealed class DiscoveryCursor(InspectionRequest request, SelectionGeneration generation, bool reviewed)
{
    internal string Encode(int position)
    {
        string offset = position.ToString(CultureInfo.InvariantCulture);
        var binding = new StringBuilder("local-discovery-v1|").Append(reviewed ? "reviewed|" : "withheld|");
        binding.Append(generation.Declarations.Hex).Append('|').Append(generation.Policy.Hex).Append('|')
            .Append(request.Purpose).Append('|').Append(request.Collection).Append('|').Append(request.Name);
        foreach (var (kind, id) in request.Filters.OrderBy(item => item.Key))
        {
            binding.Append('|').Append(kind).Append('=').Append(id);
        }
        binding.Append('|').Append(offset);
        return $"{offset}.{Sha256Digest.Compute(Encoding.UTF8.GetBytes(binding.ToString())).Hex}";
    }

    internal bool TryStart(int count, out int position)
    {
        position = 0;
        if (request.Cursor is not string token)
        {
            return true;
        }
        int separator = token.IndexOf('.');
        return separator > 0 &&
            int.TryParse(token.AsSpan(0, separator), NumberStyles.None, CultureInfo.InvariantCulture, out position) &&
            position > 0 && position < count && token == Encode(position);
    }
}
