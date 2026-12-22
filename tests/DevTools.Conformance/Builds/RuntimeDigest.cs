using System.Security.Cryptography;
using System.Text;

namespace DevTools.Conformance.Builds;

/// <summary>Independent observation of the complete runtime tree, without product references.</summary>
internal sealed class RuntimeDigest
{
    internal RuntimeDigest(DirectoryInfo root)
    {
        const int MaximumEntries = 4096;
        const int MaximumDepth = 32;
        const int MaximumFileBytes = 32 * 1024 * 1024;
        const int MaximumTreeBytes = 128 * 1024 * 1024;

        using var manifest = new MemoryStream();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long remaining = MaximumTreeBytes;
        Visit(root, depth: 0);
        if (manifest.Length == 0)
        {
            throw new InvalidDataException("Empty runtime directory.");
        }
        manifest.Position = 0;
        Hex = Convert.ToHexStringLower(SHA256.HashData(manifest));

        void Visit(DirectoryInfo directory, int depth)
        {
            // Sort siblings, not the flattened paths: a directory's contents precede its next sibling.
            foreach (FileSystemInfo entry in directory.EnumerateFileSystemInfos()
                .Take(MaximumEntries - names.Count + 1).OrderBy(item => item.Name, StringComparer.Ordinal))
            {
                string relative = Path.GetRelativePath(root.FullName, entry.FullName);
                if (depth > MaximumDepth || names.Count >= MaximumEntries || !names.Add(relative) ||
                    entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    throw new InvalidDataException("Unsafe or excessive runtime entries.");
                }
                if (entry is DirectoryInfo child)
                {
                    Visit(child, depth + 1);
                    continue;
                }
                if (entry is not FileInfo file || file.Length > MaximumFileBytes || file.Length > remaining)
                {
                    throw new InvalidDataException("Unexpected runtime file or size.");
                }
                remaining -= file.Length;
                using FileStream content = file.OpenRead();
                manifest.Write(Encoding.UTF8.GetBytes(relative));
                manifest.WriteByte(0);
                manifest.Write(SHA256.HashData(content));
            }
        }
    }

    internal string Hex { get; }
}
