using System.Globalization;
using System.Runtime.Versioning;
using DevTools.Core.Identity;

namespace DevTools.Execution.Custody;

/// <summary>Never kill the caller's cgroup. Only an exclusively created child is eligible.</summary>
[SupportedOSPlatform("linux")]
internal sealed class DelegatedGroup
{
    private readonly string _path;

    internal DelegatedGroup(RunKey key, int memoryMiB)
    {
        _path = Path.Combine(LinuxCustody.CurrentGroup(), "devtools-" + key.Value);
        if (LinuxNativeMethods.CreateDirectory(path: _path, mode: 0x1c0) != 0)
        {
            throw new IOException("Unavailable cgroup delegation.");
        }
        Write("memory.max", (memoryMiB * 1024L * 1024).ToString(CultureInfo.InvariantCulture));
        Write("pids.max", "64");
    }

    internal void Attach(ProcessIncarnation process)
    {
        string pid = process.Pid.ToString(CultureInfo.InvariantCulture);
        Write("cgroup.procs", pid);
        if (ProcessIncarnation.Capture(process.Pid) != process ||
            !File.ReadLines(Path.Combine(_path, "cgroup.procs")).Contains(pid, StringComparer.Ordinal))
        {
            throw new IOException("Unconfirmed containment.");
        }
    }

    internal bool Retire()
    {
        if (!Empty())
        {
            Write("cgroup.kill", "1");
            if (!Empty())
            {
                return false;
            }
        }
        Directory.Delete(_path, recursive: false);
        return true;
    }

    private void Write(string file, string value) => File.WriteAllText(Path.Combine(_path, file), value);

    private bool Empty() => File.ReadLines(Path.Combine(_path, "cgroup.events"))
        .Any(line => line == "populated 0");
}
