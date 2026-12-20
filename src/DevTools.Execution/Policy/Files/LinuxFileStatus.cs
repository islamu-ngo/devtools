using System.Runtime.InteropServices;

namespace DevTools.Execution.Policy.Files;

// Linux statx ABI. Read only the fields whose presence is checked in LinuxPolicyFiles.
[StructLayout(LayoutKind.Explicit, Size = 256)]
internal struct LinuxFileStatus
{
    [FieldOffset(0)] internal uint Mask;
    [FieldOffset(16)] internal uint Links;
    [FieldOffset(20)] internal uint Owner;
    [FieldOffset(28)] internal ushort Mode;
    [FieldOffset(32)] internal ulong Inode;
    [FieldOffset(40)] internal ulong Length;
    [FieldOffset(96)] internal long ChangeSeconds;
    [FieldOffset(104)] internal uint ChangeNanoseconds;
    [FieldOffset(136)] internal uint DeviceMajor;
    [FieldOffset(140)] internal uint DeviceMinor;
    [FieldOffset(144)] internal ulong Mount;

    internal bool SameFile(LinuxFileStatus other) =>
        DeviceMajor == other.DeviceMajor && DeviceMinor == other.DeviceMinor && Inode == other.Inode;

    internal bool SameVersion(LinuxFileStatus other) =>
        SameFile(other) && Mount == other.Mount && ChangeSeconds == other.ChangeSeconds &&
        ChangeNanoseconds == other.ChangeNanoseconds && Length == other.Length;
}
