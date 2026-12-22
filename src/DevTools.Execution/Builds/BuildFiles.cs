using System.Runtime.Versioning;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Builds;

/// <summary>Translate only canonical paths beneath this child's private artifacts mount.</summary>
[SupportedOSPlatform("linux")]
internal sealed class BuildFiles(string scratch)
{
    private const int _maximumBytes = 32 * 1024 * 1024;
    internal string Resolve(string path)
    {
        string normalized = Path.TrimEndingDirectorySeparator(path);
        if (!normalized.StartsWith(SdkBuild.Artifacts + "/", StringComparison.Ordinal) ||
            Path.GetFullPath(normalized) != normalized ||
            !RepositoryInput.TryCreate(normalized["/tmp/".Length..], out var relative))
        {
            throw new InvalidDataException("Output escaped the private artifacts mount.");
        }
        return Path.Combine(scratch, relative.Value);
    }

    internal void RequireDirectory(string path)
    {
        using var directory = LinuxPolicyFiles.OpenDirectory(Resolve(path));
    }

    internal ReadOnlyMemory<byte> Read(string path) => ReadLocal(Resolve(path));

    internal static ReadOnlyMemory<byte> ReadLocal(string path)
    {
        using var parent = LinuxPolicyFiles.OpenDirectory(Path.GetDirectoryName(path)!);
        return LinuxPolicyFiles.Read(directory: parent, name: Path.GetFileName(path), maximumBytes: _maximumBytes).Content;
    }
}
