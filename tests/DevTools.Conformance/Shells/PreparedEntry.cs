using System.Security.Cryptography;
using System.Text;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Shells;

/// <summary>Bind the evaluated Release output and all product inputs before the read-only trial.</summary>
internal sealed record PreparedEntry(string Host, string Entry, string HostDigest, string EntryDigest)
{
    private const string _receipt = "/binding/entry-v1";

    internal static async Task<PreparedEntry> BindAsync(RepositoryLayout layout, QualificationBaseline baseline, bool prepare)
    {
        ProjectContract cli = layout.Projects(baseline).Single(project => project.Role == ProjectRole.Cli);
        BuildProperties properties = await BuildEvaluation.ReadAsync(project: cli, baseline: baseline);
        RuntimeTrial.Verify(project: cli, build: properties, baseline: baseline);
        string host = Path.Combine(Environment.GetEnvironmentVariable("DOTNET_ROOT") ?? throw new InvalidDataException(), "dotnet");
        var binding = new PreparedEntry(
            Host: host, Entry: properties.TargetPath, HostDigest: Digest(host), EntryDigest: Digest(properties.TargetPath));
        if (Environment.Version != baseline.RuntimeVersion)
        {
            throw new InvalidDataException("Unreviewed shell runtime.");
        }
        string[] records = [host, properties.TargetPath, binding.HostDigest, binding.EntryDigest,
            Environment.Version.ToString(), .. Inputs(properties.TargetPath).Order(StringComparer.Ordinal)
                .Select(file => Digest(file) + " " + file)];
        if (prepare)
        {
            using var stream = new FileStream(_receipt, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            foreach (string record in records)
            {
                writer.WriteLine(record);
            }
        }
        else if (!File.ReadAllLines(_receipt).SequenceEqual(records))
        {
            throw new InvalidDataException("Stale completion entry, runtime or input generation.");
        }
        return binding;
    }

    private static IEnumerable<string> Inputs(string entry)
    {
        string[] configuration = [".editorconfig", "Directory.Build.props", "Directory.Packages.props", "NuGet.Config", "global.json"];
        return configuration.Concat(Directory.EnumerateFiles("src", "*", SearchOption.AllDirectories)
                .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj")))
            .Concat(Directory.EnumerateFiles(Path.GetDirectoryName(entry)!, "*", SearchOption.AllDirectories));
    }

    private static string Digest(string path)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.LinkTarget is not null || path.Any(char.IsControl))
        {
            throw new InvalidDataException("Unsafe completion input.");
        }
        using FileStream stream = file.OpenRead();
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
