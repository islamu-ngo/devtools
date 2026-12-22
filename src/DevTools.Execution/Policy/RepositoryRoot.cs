using System.Runtime.Versioning;
using System.Text;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Files;
using Microsoft.Win32.SafeHandles;

namespace DevTools.Execution.Policy;

/// <summary>Bind once to one provisioned directory. No search outside the provisioned boundary.</summary>
[SupportedOSPlatform("linux")]
public sealed class RepositoryRoot
{
    private readonly string _directory;
    private readonly string _invocation;
    private readonly LinuxFileStatus _identity;

    private RepositoryRoot(string directory, string invocation, LinuxFileStatus identity)
    {
        _directory = directory;
        _invocation = invocation;
        _identity = identity;
        Identity = Sha256Digest.Compute(Encoding.UTF8.GetBytes(FormattableString.Invariant(
            $"linux-root-v1|{identity.DeviceMajor}:{identity.DeviceMinor}|{identity.Inode}|{directory}")));
    }

    public Sha256Digest Identity { get; }

    internal void RequireResolutionFiles(string relativeDirectory, IReadOnlySet<string> approved)
    {
        string path = Path.Combine(_directory, relativeDirectory);
        using var directory = LinuxPolicyFiles.OpenDirectory(path);
        if (LinuxPolicyFiles.Status(directory).Mount != _identity.Mount)
        {
            throw new IOException("Build resolution crossed a mount.");
        }
        foreach (string name in _resolutionFiles)
        {
            if (LinuxPolicyFiles.Exists(directory, name) != approved.Contains(Path.Combine(relativeDirectory, name)))
            {
                throw new IOException("Build resolution differs from review.");
            }
        }
    }

    private static readonly string[] _resolutionFiles =
    [
        "global.json", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props",
        "Directory.Build.rsp", "MSBuild.rsp", "NuGet.Config", "NuGet.config", "nuget.config",
    ];

    internal PolicyFile ReadInput(RepositoryInput input)
    {
        string[] parts = input.Value.Split('/');
        using SafeFileHandle directory = LinuxPolicyFiles.OpenDirectory(_directory);
        LinuxFileStatus current = LinuxPolicyFiles.Status(directory);
        if (!_identity.SameFile(current) || _identity.Mount != current.Mount)
        {
            throw new IOException("Build root changed.");
        }
        return ReadAt(directory, 0);

        PolicyFile ReadAt(SafeFileHandle parent, int index)
        {
            if (index == parts.Length - 1)
            {
                return LinuxPolicyFiles.Read(directory: parent, name: parts[index]);
            }
            using var next = LinuxPolicyFiles.Child(directory: parent, name: parts[index]);
            if (LinuxPolicyFiles.Status(next).Mount != current.Mount)
            {
                throw new IOException("Build input crossed a mount.");
            }
            return ReadAt(next, index + 1);
        }
    }

    public static RepositoryRoot Bind(IEnumerable<string> provisionedRoots, string invocationDirectory, string? requested = null)
    {
        ArgumentNullException.ThrowIfNull(provisionedRoots);
        string invocation = Canonical(invocationDirectory);
        string target = requested is null ? invocation : Path.GetFullPath(path: requested, basePath: invocation);
        string? match = null;
        foreach (string path in provisionedRoots)
        {
            string root = Canonical(path);
            if (root == "/" || !Contains(parent: root, child: target))
            {
                continue;
            }
            if (match is not null)
            {
                throw new IOException("Competing repository roots.");
            }
            match = root;
        }

        if (match is null || (requested is not null && Path.TrimEndingDirectorySeparator(target) != match))
        {
            throw new IOException("The requested directory is not a provisioned root.");
        }

        using SafeFileHandle rootHandle = LinuxPolicyFiles.OpenDirectory(match);
        var bound = new RepositoryRoot(directory: match, invocation: invocation, identity: LinuxPolicyFiles.Status(rootHandle));
        bound.CheckInvocation();
        return bound;
    }

    internal DeclarationSnapshot Capture()
    {
        CheckInvocation();
        using SafeFileHandle root = LinuxPolicyFiles.OpenDirectory(_directory);
        LinuxFileStatus current = LinuxPolicyFiles.Status(root);
        if (!_identity.SameFile(current) || _identity.Mount != current.Mount)
        {
            throw new IOException("Repository identity changed.");
        }

        using SafeFileHandle metadata = LinuxPolicyFiles.Child(directory: root, name: ".islamu");
        using SafeFileHandle declarations = LinuxPolicyFiles.Child(directory: metadata, name: "devtools");
        if (LinuxPolicyFiles.Status(metadata).Mount != current.Mount ||
            LinuxPolicyFiles.Status(declarations).Mount != current.Mount ||
            LinuxPolicyFiles.Exists(directory: declarations, name: "approval.json"))
        {
            throw new IOException("Redirected declarations or candidate-owned approval.");
        }

        return new DeclarationSnapshot(
            Repository: LinuxPolicyFiles.Read(directory: declarations, name: "repository.json"),
            Requirements: LinuxPolicyFiles.Read(directory: declarations, name: "requirements.json"));
    }

    internal PolicyFile? ReadApproval(PolicyLocation location)
    {
        if (Contains(parent: _directory, child: location.Directory) ||
            Contains(parent: location.Directory, child: _directory))
        {
            throw new UnauthorizedAccessException("Policy and checkout must be disjoint.");
        }

        using SafeFileHandle directory = LinuxPolicyFiles.OpenDirectory(location.Directory);
        if (_identity.SameFile(LinuxPolicyFiles.Status(directory)))
        {
            throw new UnauthorizedAccessException("Aliased policy directory.");
        }
        LinuxPolicyFiles.RequirePrivate(handle: directory, owner: location.Owner, protectedMount: location.IsProtected);
        return LinuxPolicyFiles.Exists(directory: directory, name: "approval.json")
            ? LinuxPolicyFiles.Read(directory: directory, name: "approval.json", policy: location)
            : null;
    }

    private void CheckInvocation()
    {
        if (!Contains(parent: _directory, child: _invocation))
        {
            return;
        }

        string current = _invocation;
        while (current != _directory)
        {
            using SafeFileHandle child = LinuxPolicyFiles.OpenDirectory(current);
            if (LinuxPolicyFiles.Status(child).Mount != _identity.Mount ||
                LinuxPolicyFiles.Exists(directory: child, name: ".islamu") ||
                LinuxPolicyFiles.Exists(directory: child, name: "dotnet-tools.json"))
            {
                throw new IOException("Nested or redirected repository.");
            }
            if (LinuxPolicyFiles.Exists(directory: child, name: ".config"))
            {
                using SafeFileHandle config = LinuxPolicyFiles.Child(directory: child, name: ".config");
                if (LinuxPolicyFiles.Exists(directory: config, name: "dotnet-tools.json"))
                {
                    throw new IOException("Nested tool manifest.");
                }
            }
            current = Path.GetDirectoryName(current) ?? throw new IOException("Missing repository ancestor.");
        }
    }

    private static string Canonical(string path)
    {
        if (!Path.IsPathFullyQualified(path) || Path.GetFullPath(path) != path)
        {
            throw new IOException("Expected a canonical absolute directory.");
        }
        return Path.TrimEndingDirectorySeparator(path);
    }

    private static bool Contains(string parent, string child) =>
        child == parent || child.StartsWith(parent + "/", StringComparison.Ordinal);
}
