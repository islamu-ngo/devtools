using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace DevTools.Execution.Custody;

[SupportedOSPlatform("linux")]
internal sealed class SafePidFdHandle : SafeHandle
{
    private SafePidFdHandle(int descriptor) : base(invalidHandleValue: -1, ownsHandle: true) => SetHandle(descriptor);

    public override bool IsInvalid => handle == -1;

    internal static SafePidFdHandle Open(int pid)
    {
        int descriptor = LinuxNativeMethods.OpenProcess(pid: pid, flags: 0);
        return descriptor < 0 ? throw new IOException("Cannot bind child incarnation.") : new SafePidFdHandle(descriptor);
    }

    internal void Terminate(bool force)
    {
        const int Gone = 3;
        const int Kill = 9;
        const int Terminate = 15;
        if (LinuxNativeMethods.SendSignal(process: this, signal: force ? Kill : Terminate, info: 0, flags: 0) != 0 &&
            Marshal.GetLastPInvokeError() != Gone)
        {
            throw new IOException("Cannot signal owned child.");
        }
    }

    protected override bool ReleaseHandle() => LinuxNativeMethods.Close(handle) == 0;
}
