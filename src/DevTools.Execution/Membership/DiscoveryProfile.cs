using System.Collections.Frozen;
using System.Runtime.Versioning;

namespace DevTools.Execution.Membership;

/// <summary>One qualified producer tuple for discovery, independent of the consumer's proposed package graph.</summary>
internal static class DiscoveryProfile
{
    internal static readonly Version Sdk = new(11, 0, 101);
    internal static readonly FrameworkName Framework = new(".NETCoreApp,Version=v11.0");
    internal const string ReportVersion = "1.95.8.0";
    internal const string FeedDirectory = ".feed";

    internal static bool Supports(string sdk, string moniker, string outputType) =>
        sdk == Sdk.ToString() && moniker == Framework.FullName && outputType == "Exe";

    internal static readonly FrozenSet<string> Libraries = new[]
    {
        "TUnit.Core/1.95.8", "TUnit.Engine/1.95.8", "TUnit.Assertions/1.95.8",
        "Microsoft.Testing.Platform/2.5.3", "Microsoft.Testing.Platform.MSBuild/2.5.3",
        "Microsoft.Testing.Extensions.TrxReport.Abstractions/2.5.3",
    }.ToFrozenSet(StringComparer.Ordinal);

    internal static readonly FrozenSet<string> Archives = Libraries
        .Select(identity => identity.Replace('/', '.').ToLowerInvariant() + ".nupkg").ToFrozenSet(StringComparer.Ordinal);
}
