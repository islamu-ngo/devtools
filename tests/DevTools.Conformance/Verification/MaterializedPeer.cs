using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;

namespace DevTools.Conformance.Verification;

/// <summary>Give a synthetic, rehashed build matching physical inputs so only the semantic challenge remains.</summary>
[SupportedOSPlatform("linux")]
internal sealed class MaterializedPeer(string alpha, string beta)
{
    internal async Task WithMatchingInputsAsync(Func<Task> requireBlocked)
    {
        string source = Path.Combine(beta, "payload", "source");
        var build = ComparisonFixture.Read(Path.Combine(beta, "intent.json"))["build"]!;
        var expected = build["inputs"]!.AsObject().ToDictionary(pair => pair.Key, pair => pair.Value!.ToString(), StringComparer.Ordinal);
        foreach (var (archive, pin) in build["packages"]!.AsObject())
        {
            expected.Add(".feed/" + archive, pin!.ToString());
        }

        var originals = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string root in new[] { Path.Combine(alpha, "payload", "source"), source })
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            originals.TryAdd(ComparisonFixture.Digest(file), file);
        }

        string scratch = Path.Combine(beta, "scratch", Guid.NewGuid().ToString("N"));
        string replacement = Path.Combine(scratch, "replacement");
        string held = Path.Combine(scratch, "original");
        const UnixFileMode Private = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        foreach (var (name, digest) in expected)
        {
            if (name.Split('/').Any(part => part is "" or "." or "..") || !originals.TryGetValue(digest, out string? original))
            {
                throw new InvalidDataException("Challenge requires a known fixture file.");
            }
            string path = Path.Combine(replacement, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!, Private);
            File.Copy(original, path);
        }
        Directory.Move(source, held);
        try
        {
            Directory.Move(replacement, source);
            try
            {
                RequireExact(source, expected);
                Console.WriteLine($"Checking matching materialization: {expected.Count} source and feed files.");
                await requireBlocked();
            }
            finally
            {
                Directory.Move(source, replacement);
            }
        }
        finally
        {
            Directory.Move(held, source);
        }
    }

    private static void RequireExact(string source, Dictionary<string, string> expected)
    {
        var paths = new HashSet<string>(expected.Keys, StringComparer.Ordinal);
        foreach (string path in expected.Keys)
        {
            string? parent = Path.GetDirectoryName(path);
            while (!string.IsNullOrEmpty(parent) && paths.Add(parent))
            {
                parent = Path.GetDirectoryName(parent);
            }
        }
        foreach (var item in new DirectoryInfo(source).EnumerateFileSystemInfos("*", SearchOption.AllDirectories))
        {
            string path = Path.GetRelativePath(source, item.FullName);
            if (!paths.Remove(path) || item.LinkTarget is not null ||
                (item is FileInfo && (!expected.TryGetValue(path, out string? pin) ||
                    ComparisonFixture.Digest(item.FullName) != pin ||
                    item.UnixFileMode != (UnixFileMode.UserRead | UnixFileMode.UserWrite))) ||
                (item is DirectoryInfo && expected.ContainsKey(path)))
            {
                throw new InvalidDataException("Unexpected file in synthetic peer materialization.");
            }
        }
        if (paths.Count != 0)
        {
            throw new InvalidDataException("Incomplete synthetic peer materialization.");
        }
    }
}
