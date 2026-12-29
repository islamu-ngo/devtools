using System.Runtime.Versioning;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Evidence;

/// <summary>Observe the same bounded producer directory live and when reconciling its private copy.</summary>
[SupportedOSPlatform("linux")]
internal sealed record NativePublication(ReadOnlyMemory<byte> Bytes, bool ExactArtifacts)
{
    internal static NativePublication? Read(string scratchPath, string assembly)
    {
        using var scratch = LinuxPolicyFiles.OpenDirectory(scratchPath);
        uint owner = LinuxPolicyNative.EffectiveUser();
        LinuxPolicyFiles.RequirePrivate(scratch, owner, protectedMount: false);
        if (!LinuxPolicyFiles.Exists(scratch, "results"))
        {
            return null;
        }
        using var results = LinuxPolicyFiles.Child(scratch, "results");
        LinuxFileStatus before = LinuxPolicyFiles.Status(results);
        if (before.Owner != owner || before.Mount != LinuxPolicyFiles.Status(scratch).Mount)
        {
            throw new InvalidDataException("Unowned native result directory.");
        }

        string prefix = assembly + "-linux-net11.0";
        string report = prefix + ".tunit-report.json";
        string html = prefix + "-report.html";
        FileSystemInfo[] artifacts = [.. RunInventory.Entries(results).Take(3)];
        NativePublication? publication = null;
        if (artifacts.Length != 0)
        {
            bool exact = artifacts.Length <= 2 && artifacts.All(item => item is FileInfo && item.LinkTarget is null &&
                (item.Name == report || item.Name == html));
            var file = LinuxPolicyFiles.Read(directory: results, name: report, maximumBytes: CompanionReader.MaximumBytes);
            if (file.Status.Owner != owner)
            {
                throw new InvalidDataException("Unowned native publication.");
            }
            publication = new NativePublication(Bytes: file.Content, ExactArtifacts: exact);
        }
        return before.SameVersion(LinuxPolicyFiles.Status(results))
            ? publication : throw new IOException("Native results changed during inspection.");
    }
}
