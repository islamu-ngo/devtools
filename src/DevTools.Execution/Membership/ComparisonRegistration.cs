using System.Collections.Frozen;
using System.Text.Json;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Documents;

namespace DevTools.Execution.Membership;

internal sealed record ComparisonRegistration(RepositoryInput Domain, bool Initial, FrozenDictionary<string, Sha256Digest> Packages)
{
    internal static ComparisonRegistration Bind(ComparisonDocument document)
    {
        if (!RepositoryInput.TryCreate(document.Domain, out var domain) || domain.Value.Length > 1024 ||
            !DiscoveryProfile.Archives.SetEquals(document.Packages.Keys))
        {
            throw new JsonException("Invalid comparison boundary or producer.");
        }
        var packages = document.Packages.ToFrozenDictionary(pair => pair.Key,
            pair => Sha256Digest.TryParse(pair.Value, out var digest) ? digest : throw new JsonException("Invalid archive digest."),
            StringComparer.Ordinal);
        return new ComparisonRegistration(Domain: domain, Initial: document.Initial, Packages: packages);
    }
}
