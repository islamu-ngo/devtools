using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace DevTools.Execution.Policy.Files;

/// <summary>Open one component at a time. Never follow a link in an intermediate directory.</summary>
[SupportedOSPlatform("linux")]
internal static class LinuxPolicyFiles
{
    private const int _closeOnExec = 0x80000;
    private const int _noFollow = 0x20000;
    private const int _directory = 0x10000;
    private const int _nonBlocking = 0x800;
    private const int _directoryFlags = _directory | _noFollow | _closeOnExec;
    private const int _noFollowStatus = 0x100;
    private const int _emptyPath = 0x1000;
    private const int _notFound = 2;
    private const uint _basicAndMount = 0x17ff;

    internal static SafeFileHandle OpenDirectory(string absolutePath)
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64 || !Path.IsPathFullyQualified(absolutePath) ||
            absolutePath.Contains('\0'))
        {
            throw new IOException("An absolute path on a qualified host is required.");
        }

        SafeFileHandle current = Handle(LinuxPolicyNative.Open(path: "/", flags: _directoryFlags));
        try
        {
            foreach (string part in absolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                SafeFileHandle next = Child(directory: current, name: part);
                current.Dispose();
                current = next;
            }
            return current;
        }
        catch
        {
            current.Dispose();
            throw;
        }
    }

    internal static SafeFileHandle Child(SafeFileHandle directory, string name)
    {
        RequireSegment(name);
        return Handle(LinuxPolicyNative.OpenAt(directory: directory, name: name, flags: _directoryFlags));
    }

    internal static bool Exists(SafeFileHandle directory, string name)
    {
        RequireSegment(name);
        if (LinuxPolicyNative.Stat(directory: directory, name: name, flags: _noFollowStatus, mask: _basicAndMount, status: out _) == 0)
        {
            return true;
        }
        return Marshal.GetLastPInvokeError() == _notFound ? false : throw new IOException("Cannot inspect declaration path.");
    }

    internal static LinuxFileStatus Status(SafeFileHandle handle)
    {
        if (LinuxPolicyNative.Stat(directory: handle, name: "", flags: _emptyPath, mask: _basicAndMount, status: out var status) != 0 ||
            (status.Mask & _basicAndMount) != _basicAndMount)
        {
            throw new IOException("Cannot establish file identity.");
        }
        return status;
    }

    internal static void RequirePrivate(SafeFileHandle handle, uint owner, bool protectedMount)
    {
        const ushort OtherAccess = 0x3f;
        const ulong ReadOnly = 1;
        LinuxFileStatus status = Status(handle);
        if (status.Owner != owner)
        {
            throw new PolicyCustodyException(CustodyIssue.OwnerMismatch);
        }
        if ((status.Mode & OtherAccess) != 0)
        {
            throw new PolicyCustodyException(CustodyIssue.NonPrivatePermissions);
        }
        if (!protectedMount)
        {
            return;
        }
        if (LinuxPolicyNative.MountStatus(handle: handle, status: out var mount) != 0)
        {
            throw new PolicyCustodyException(CustodyIssue.MountStatusUnavailable);
        }
        if ((mount.Flags & ReadOnly) == 0)
        {
            throw new PolicyCustodyException(CustodyIssue.WritableMount);
        }
    }

    internal static PolicyFile Read(SafeFileHandle directory, string name, PolicyLocation? policy = null,
        int maximumBytes = PolicyDocument.MaximumBytes)
    {
        const ushort FileType = 0xf000;
        const ushort Regular = 0x8000;
        RequireSegment(name);
        using SafeFileHandle file = Handle(LinuxPolicyNative.OpenAt(
            directory: directory, name: name, flags: _noFollow | _closeOnExec | _nonBlocking));
        LinuxFileStatus before = Status(file);
        if ((before.Mode & FileType) != Regular || before.Links != 1 || before.Mount != Status(directory).Mount ||
            maximumBytes <= 0 || before.Length == 0 || before.Length > (ulong)maximumBytes)
        {
            throw new IOException("Invalid declaration file.");
        }
        if (policy is not null)
        {
            RequirePrivate(handle: file, owner: policy.Owner, protectedMount: policy.IsProtected);
        }

        byte[] content = new byte[(int)before.Length];
        int offset = 0;
        while (offset < content.Length)
        {
            int read = RandomAccess.Read(handle: file, buffer: content.AsSpan(offset), fileOffset: offset);
            if (read == 0)
            {
                throw new EndOfStreamException();
            }
            offset += read;
        }

        if (!before.SameVersion(Status(file)))
        {
            throw new IOException("Declaration changed while reading.");
        }

        return new PolicyFile(Content: content, Status: before);
    }

    private static void RequireSegment(string name)
    {
        if (name is "" or "." or ".." || name.AsSpan().ContainsAny('/', '\0'))
        {
            throw new IOException("Invalid path segment.");
        }
    }

    private static SafeFileHandle Handle(int descriptor) =>
        descriptor >= 0 ? new SafeFileHandle(preexistingHandle: descriptor, ownsHandle: true)
            : throw new IOException("Cannot open a policy input without redirection.");
}
