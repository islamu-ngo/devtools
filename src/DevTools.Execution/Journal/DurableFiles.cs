using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DevTools.Core.Identity;
using DevTools.Execution.Custody;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Journal;

[SupportedOSPlatform("linux")]
internal static class DurableFiles
{
    internal static string CreateDirectory(string parent, string name)
    {
        string path = Path.Combine(parent, name);
        const uint OwnerOnly = 0x1c0;
        if (LinuxNativeMethods.CreateDirectory(path, OwnerOnly) != 0)
        {
            throw new IOException("Cannot reserve private run directory.");
        }
        Sync(parent);
        return path;
    }

    internal static Sha256Digest Publish<T>(string directory, string name, T record, JsonTypeInfo<T> contract)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(record, contract);
        Publish(directory, name, bytes);
        return Sha256Digest.Compute(bytes);
    }

    internal static void Publish(string directory, string name, ReadOnlySpan<byte> content)
    {
        string target = Path.Combine(directory, name);
        string temporary = target + ".pending";
        bool owned = false;
        try
        {
            using (var stream = new FileStream(temporary, new FileStreamOptions
            {
                Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None,
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
            }))
            {
                owned = true;
                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }
            File.Move(sourceFileName: temporary, destFileName: target, overwrite: false);
            owned = false;
            try
            {
                Sync(directory);
            }
            catch
            {
                // A failed directory flush must never leave a visible success seal.
                File.Delete(target);
                Sync(directory);
                throw;
            }
        }
        finally
        {
            if (owned)
            {
                File.Delete(temporary);
            }
        }
    }

    private static void Sync(string directory)
    {
        using var handle = LinuxPolicyFiles.OpenDirectory(directory);
        if (LinuxNativeMethods.Sync(handle) != 0)
        {
            throw new IOException("Directory durability was not confirmed.");
        }
    }
}
