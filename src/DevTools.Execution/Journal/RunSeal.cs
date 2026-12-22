namespace DevTools.Execution.Journal;

internal sealed record RunSeal(int SchemaVersion, string Run, string Intent, string Launch, string Receipt);
