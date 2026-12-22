using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Builds;

/// <summary>Bind the complete runtime directory, not just the entry assembly or its timestamp.</summary>
[SupportedOSPlatform("linux")]
public sealed class OutputBinding
{
    private readonly string _directory;
    private readonly Dictionary<string, PolicyFingerprint> _files = new(StringComparer.OrdinalIgnoreCase);

    public OutputBinding(string directory)
    {
        _directory = directory;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long remaining = 128 * 1024 * 1024;
        int entries = 4096;
        Capture(directory, depth: 0);
        if (_files.Count == 0)
        {
            throw new InvalidDataException("No runtime outputs.");
        }
        Digest = Sha256Digest.FromHash(hash.GetHashAndReset());

        void Capture(string parent, int depth)
        {
            using var handle = LinuxPolicyFiles.OpenDirectory(parent);
            foreach (string path in Directory.EnumerateFileSystemEntries(parent).Take(4097).Order(StringComparer.Ordinal))
            {
                string relative = Path.GetRelativePath(directory, path);
                if (--entries < 0 || depth > 32 || !RepositoryInput.TryCreate(relative, out _) ||
                    File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                {
                    throw new InvalidDataException("Unqualified runtime path.");
                }
                if (Directory.Exists(path))
                {
                    Capture(path, depth + 1);
                    continue;
                }
                if (_files.Count == 4096 ||
                    path.EndsWith(".testingplatformextensions.json", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetFileName(path).Equals("testconfig.json", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".testconfig.json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("Unapproved runtime configuration.");
                }
                PolicyFile file = LinuxPolicyFiles.Read(directory: handle, name: Path.GetFileName(path),
                    maximumBytes: (int)Math.Min(remaining, 32 * 1024 * 1024));
                remaining -= file.Content.Length;
                var fingerprint = new PolicyFingerprint(Status: file.Status, Digest: Sha256Digest.Compute(file.Content.Span));
                if (!_files.TryAdd(relative, fingerprint))
                {
                    throw new InvalidDataException("Aliased runtime output.");
                }
                hash.AppendData(Encoding.UTF8.GetBytes(relative));
                hash.AppendData([0]);
                hash.AppendData(Convert.FromHexString(fingerprint.Digest.Hex));
            }
        }
    }

    public Sha256Digest Digest { get; }

    public bool Unchanged()
    {
        var current = new OutputBinding(_directory);
        return Digest == current.Digest && _files.All(pair =>
            current._files.TryGetValue(pair.Key, out var item) && pair.Value.Status.SameVersion(item.Status));
    }
}
