using System.Runtime.Versioning;

namespace DevTools.Execution.Policy.Files;

/// <summary>Supplied by host provisioning, never by the checkout or a public selector.</summary>
public sealed class PolicyLocation
{
    private PolicyLocation(string path, uint owner, bool isProtected)
    {
        if (!Path.IsPathFullyQualified(path) || Path.GetFullPath(path) != path || path == Path.GetPathRoot(path))
        {
            throw new ArgumentException("Expected a canonical external policy directory.", nameof(path));
        }

        Directory = Path.TrimEndingDirectorySeparator(path);
        Owner = owner;
        IsProtected = isProtected;
    }

    internal string Directory { get; }
    internal uint Owner { get; }
    internal bool IsProtected { get; }

    [SupportedOSPlatform("linux")]
    public static PolicyLocation Local(string path) =>
        new(path: path, owner: LinuxPolicyNative.EffectiveUser(), isProtected: false);

    public static PolicyLocation Protected(string path, uint provisionedOwner) =>
        new(path: path, owner: provisionedOwner, isProtected: true);
}
