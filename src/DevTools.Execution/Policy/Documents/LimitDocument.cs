namespace DevTools.Execution.Policy.Documents;

internal sealed record LimitDocument(int MemoryMiB, int TimeoutSeconds);
