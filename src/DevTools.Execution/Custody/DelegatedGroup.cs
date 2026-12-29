using System.Globalization;
using System.Runtime.Versioning;
using DevTools.Core.Identity;

namespace DevTools.Execution.Custody;

/// <summary>Never kill the caller's cgroup. Only an exclusively created child is eligible.</summary>
[SupportedOSPlatform("linux")]
internal sealed class DelegatedGroup : IDisposable
{
    private readonly string _path;
    private bool _retirementAttempted;
    private bool _attached;

    internal DelegatedGroup(RunKey key, int memoryMiB)
    {
        _path = Path.Combine(LinuxCustody.CurrentGroup(), "devtools-" + key.Value);
        if (LinuxNativeMethods.CreateDirectory(path: _path, mode: 0x1c0) != 0)
        {
            throw new IOException("Unavailable cgroup delegation.");
        }
        try
        {
            Write("memory.max", (memoryMiB * 1024L * 1024).ToString(CultureInfo.InvariantCulture));
            Write("pids.max", "64");
        }
        catch
        {
            Dispose();
            throw;
        }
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
        _attached = true;
    }

    // The normal path records retirement in the settlement. Exceptional paths still own cleanup,
    // but neither retry a failed retirement nor promote an unresolved run to settled.
    public void Dispose()
    {
        if (!_retirementAttempted)
        {
            _ = Retire();
        }
    }

    internal bool Retire()
    {
        if (_retirementAttempted)
        {
            return false;
        }
        _retirementAttempted = true;
        try
        {
            if (!Empty())
            {
                if (!_attached)
                {
                    return false;
                }
                Write("cgroup.kill", "1");
                if (!Empty())
                {
                    return false;
                }
            }
            Directory.Delete(_path, recursive: false);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // A failed retirement is an explicit containment failure, never proof of settlement.
            return false;
        }
    }

    private void Write(string file, string value) => File.WriteAllText(Path.Combine(_path, file), value);

    private bool Empty() => File.ReadLines(Path.Combine(_path, "cgroup.events"))
        .Any(line => line == "populated 0");
}
