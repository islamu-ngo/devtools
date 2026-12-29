using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Journal;

internal sealed record BuildIntent(string ToolRuntime, string ConsumerSdk, string WorkingDirectory,
    string Module, string Project, string? Solution, string Framework, string Moniker, string? Runtime, string OutputType,
    Dictionary<string, string> Inputs, Dictionary<string, string> Packages)
{
    // Both live snapshots and recovered maps must be admissible without opening the checkout.
    internal static bool SupportsInput(RepositoryInput input) =>
        input.Value.Length <= 1024 && input.Value.Count(c => c == '/') <= 32 &&
        !input.Value.Equals(DiscoveryProfile.FeedDirectory, StringComparison.OrdinalIgnoreCase) &&
        !input.Value.StartsWith(DiscoveryProfile.FeedDirectory + "/", StringComparison.OrdinalIgnoreCase) &&
        !input.Value.EndsWith(".rsp", StringComparison.OrdinalIgnoreCase) &&
        !input.Value.EndsWith("/global.json", StringComparison.OrdinalIgnoreCase);

    internal bool HasProjectInput() =>
        (Packages.Count == 0 || (DiscoveryProfile.Archives.SetEquals(Packages.Keys) &&
            Packages.Values.All(digest => Sha256Digest.TryParse(digest, out _)))) &&
        Project.EndsWith(".csproj", StringComparison.Ordinal) && !Project.AsSpan().ContainsAny(';', ',', '%') &&
        Inputs.Count is > 0 and <= 4096 && Inputs.ContainsKey("global.json") && Inputs.ContainsKey("NuGet.Config") &&
        Inputs.ContainsKey(Project) && Inputs.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() == Inputs.Count &&
        Inputs.All(input =>
            RepositoryInput.TryCreate(input.Key, out var path) && SupportsInput(path) && Sha256Digest.TryParse(input.Value, out _));

    // Deserialization creates separate dictionaries; their insertion order is not part of the build identity.
    internal bool Matches(BuildIntent other) =>
        ToolRuntime == other.ToolRuntime && ConsumerSdk == other.ConsumerSdk && WorkingDirectory == other.WorkingDirectory &&
        Module == other.Module && Project == other.Project && Solution == other.Solution &&
        Framework == other.Framework && Moniker == other.Moniker &&
        Runtime == other.Runtime && OutputType == other.OutputType && Inputs.Count == other.Inputs.Count &&
        Packages.Count == other.Packages.Count && Packages.All(pair => other.Packages.TryGetValue(pair.Key, out var pin) && pair.Value == pin) &&
        Inputs.All(pair => other.Inputs.TryGetValue(pair.Key, out string? digest) && digest == pair.Value);
}
