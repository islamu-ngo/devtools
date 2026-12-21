using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Files;
using Microsoft.Win32.SafeHandles;

namespace DevTools.Execution.Custody;

[SupportedOSPlatform("linux")]
internal sealed class LinuxCustody : IHostCustody
{
    private const int _exclusiveNonblocking = 2 | 4;
    private const int _wouldBlock = 11;
    private const long _mebibyte = 1024 * 1024;
    private const ulong _diskReserve = 64 * _mebibyte;

    public IDisposable? TryAcquire(string store, ResourceLimits limits)
    {
        if (!limits.IsValid || limits.Timeout > TimeSpan.FromDays(1))
        {
            throw new IOException("Unsupported resource profile.");
        }
        SafeFileHandle directory = LinuxPolicyFiles.OpenDirectory(store);
        try
        {
            LinuxPolicyFiles.RequirePrivate(handle: directory, owner: LinuxPolicyNative.EffectiveUser(), protectedMount: false);
            if (LinuxNativeMethods.Lock(file: directory, operation: _exclusiveNonblocking) != 0)
            {
                if (Marshal.GetLastPInvokeError() != _wouldBlock)
                {
                    throw new IOException("Cannot establish host lease.");
                }
                directory.Dispose();
                return null;
            }

            if (LinuxPolicyNative.MountStatus(handle: directory, status: out var mount) != 0 ||
                mount.FragmentSize == 0 || mount.AvailableBlocks <= _diskReserve / mount.FragmentSize ||
                AvailableMemory() < limits.MemoryMiB * _mebibyte)
            {
                throw new IOException("Insufficient worker headroom.");
            }
            return directory;
        }
        catch
        {
            directory.Dispose();
            throw;
        }
    }

    internal static string CurrentGroup()
    {
        string? row = File.ReadLines("/proc/self/cgroup").SingleOrDefault(line => line.StartsWith("0::/", StringComparison.Ordinal));
        if (row is null || row[3..].Split('/').Any(part => part is "." or ".."))
        {
            throw new IOException("A visible unified hierarchy is required.");
        }
        return Path.TrimEndingDirectorySeparator("/sys/fs/cgroup" + row[3..]);
    }

    private static long AvailableMemory()
    {
        string? memory = File.ReadLines("/proc/meminfo").SingleOrDefault(line => line.StartsWith("MemAvailable:", StringComparison.Ordinal));
        if (memory?.Split(' ', StringSplitOptions.RemoveEmptyEntries) is not ["MemAvailable:", var available, "kB"])
        {
            throw new IOException("Memory availability is unknown.");
        }
        long remaining = checked(Count(available) * 1024);
        string group = CurrentGroup();
        while (group != "/sys/fs/cgroup")
        {
            string ceiling = File.ReadAllText(Path.Combine(group, "memory.max")).TrimEnd('\n');
            if (ceiling != "max")
            {
                long used = Count(File.ReadAllText(Path.Combine(group, "memory.current")).TrimEnd('\n'));
                remaining = Math.Min(remaining, Count(ceiling) - used);
            }
            group = Path.GetDirectoryName(group) ?? throw new IOException("Incomplete control group hierarchy.");
        }
        return remaining;
    }

    private static long Count(string value) =>
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long count)
            ? count : throw new IOException("Cannot establish resource usage.");
}
