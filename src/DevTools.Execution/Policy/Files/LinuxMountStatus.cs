using System.Runtime.InteropServices;

namespace DevTools.Execution.Policy.Files;

// Linux x64 statvfs: f_flag follows the nine 64-bit size, count and filesystem identity fields.
[StructLayout(LayoutKind.Explicit, Size = 128)]
internal struct LinuxMountStatus
{
    [FieldOffset(8)] internal ulong FragmentSize;
    [FieldOffset(32)] internal ulong AvailableBlocks;
    [FieldOffset(72)] internal ulong Flags;
}
