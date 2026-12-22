using System.Globalization;
using System.Runtime.Versioning;

namespace DevTools.Execution.Custody;

[SupportedOSPlatform("linux")]
internal readonly record struct ProcessIncarnation(int Pid, int Parent, ulong StartTicks)
{
    internal static ProcessIncarnation Capture(int pid)
    {
        string stat = File.ReadAllText(FormattableString.Invariant($"/proc/{pid}/stat"));
        // The second field is parenthesized and may itself contain spaces or parentheses.
        int end = stat.LastIndexOf(')');
        if (end < 0 || !stat.StartsWith(FormattableString.Invariant($"{pid} ("), StringComparison.Ordinal))
        {
            throw new IOException("Missing child identity.");
        }
        string[] fields = stat[(end + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 20 || fields[0] is "Z" or "X" ||
            !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int parent) ||
            !ulong.TryParse(fields[19], NumberStyles.None, CultureInfo.InvariantCulture, out ulong ticks) || ticks == 0)
        {
            throw new IOException("Uncertain child identity.");
        }
        return new ProcessIncarnation(Pid: pid, Parent: parent, StartTicks: ticks);
    }

    internal SafePidFdHandle Bind(int expectedParent)
    {
        if (Parent != expectedParent)
        {
            throw new IOException("Child parent mismatch.");
        }
        SafePidFdHandle handle = SafePidFdHandle.Open(Pid);
        try
        {
            if (Capture(Pid) != this)
            {
                throw new IOException("Child identity changed.");
            }
            return handle;
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    internal SafePidFdHandle? BindNamespaceLeader()
    {
        // The supervisor's only child is namespace init. Never select among competing descendants.
        string path = FormattableString.Invariant($"/proc/{Pid}/task/{Pid}/children");
        try
        {
            string value = File.ReadAllText(path).Trim();
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int leader) ||
                leader <= 0 || Capture(Pid) != this)
            {
                return null;
            }
            ProcessIncarnation candidate = Capture(leader);
            return candidate.Bind(expectedParent: Pid);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }
}
