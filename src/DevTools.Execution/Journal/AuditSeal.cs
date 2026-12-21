namespace DevTools.Execution.Journal;

internal sealed record AuditSeal(int SchemaVersion, string Run, string Intent, string Launch, string Receipt);
