using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using DevTools.Core.Identity;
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
        const ulong ReadOnly = 1;
        RequirePrivate(Status(handle), owner);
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

    internal static void RequirePrivate(LinuxFileStatus status, uint owner)
    {
        const ushort OtherAccess = 0x3f;
        if (status.Owner != owner)
        {
            throw new PolicyCustodyException(CustodyIssue.OwnerMismatch);
        }
        if ((status.Mode & OtherAccess) != 0)
        {
            throw new PolicyCustodyException(CustodyIssue.NonPrivatePermissions);
        }
    }

    internal static ReadOnlyMemory<byte> ReadPrivate(SafeFileHandle directory, string name, int maximumBytes = PolicyDocument.MaximumBytes)
    {
        using SafeFileHandle file = OpenFile(directory, name);
        LinuxFileStatus before = RequireRegular(directory, file, maximumBytes);
        RequirePrivate(before, LinuxPolicyNative.EffectiveUser());
        return ReadContent(file, before);
    }

    internal static PolicyFile Read(SafeFileHandle directory, string name, PolicyLocation? policy = null,
        int maximumBytes = PolicyDocument.MaximumBytes)
    {
        using SafeFileHandle file = OpenFile(directory, name);
        LinuxFileStatus before = RequireRegular(directory, file, maximumBytes);
        if (policy is not null)
        {
            RequirePrivate(handle: file, owner: policy.Owner, protectedMount: policy.IsProtected);
        }

        return new PolicyFile(Content: ReadContent(file, before), Status: before);
    }

    private static ReadOnlyMemory<byte> ReadContent(SafeFileHandle file, LinuxFileStatus before)
    {
        byte[] content = new byte[(int)before.Length];
        ReadExactly(file, content, offset: 0);
        RequireUnchanged(file, before);
        return content;
    }

    // History needs only a digest. Do not retain or repeatedly allocate whole package archives.
    internal static PolicyFingerprint FingerprintPrivate(SafeFileHandle directory, string name, int maximumBytes, Span<byte> buffer)
    {
        using SafeFileHandle file = OpenFile(directory, name);
        LinuxFileStatus before = RequireRegular(directory, file, maximumBytes);
        RequirePrivate(before, LinuxPolicyNative.EffectiveUser());
        ArgumentOutOfRangeException.ThrowIfZero(buffer.Length);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int offset = 0;
        while (offset < (int)before.Length)
        {
            Span<byte> slice = buffer[..Math.Min(buffer.Length, (int)before.Length - offset)];
            ReadExactly(file, slice, offset);
            hash.AppendData(slice);
            offset += slice.Length;
        }
        RequireUnchanged(file, before);
        return new PolicyFingerprint(Status: before, Digest: Sha256Digest.FromHash(hash.GetHashAndReset()));
    }

    private static SafeFileHandle OpenFile(SafeFileHandle directory, string name)
    {
        RequireSegment(name);
        return Handle(LinuxPolicyNative.OpenAt(directory: directory, name: name,
            flags: _noFollow | _closeOnExec | _nonBlocking));
    }

    private static LinuxFileStatus RequireRegular(SafeFileHandle directory, SafeFileHandle file, int maximumBytes)
    {
        const ushort FileType = 0xf000;
        const ushort Regular = 0x8000;
        LinuxFileStatus status = Status(file);
        if ((status.Mode & FileType) != Regular || status.Links != 1 || status.Mount != Status(directory).Mount ||
            maximumBytes <= 0 || status.Length == 0 || status.Length > (ulong)maximumBytes)
        {
            throw new IOException("Invalid declaration file.");
        }
        return status;
    }

    private static void ReadExactly(SafeFileHandle file, Span<byte> content, int offset)
    {
        while (!content.IsEmpty)
        {
            int read = RandomAccess.Read(handle: file, buffer: content, fileOffset: offset);
            if (read == 0)
            {
                throw new EndOfStreamException();
            }
            offset += read;
            content = content[read..];
        }
    }

    private static void RequireUnchanged(SafeFileHandle file, LinuxFileStatus before)
    {
        if (!before.SameVersion(Status(file)))
        {
            throw new IOException("Declaration changed while reading.");
        }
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
