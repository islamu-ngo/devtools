namespace DevTools.Execution.Journal;

internal sealed record LaunchReceipt(int SchemaVersion, string Run, Guid Boot, int Pid, ulong StartTicks);
