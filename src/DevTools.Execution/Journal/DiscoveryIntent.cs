namespace DevTools.Execution.Journal;

internal sealed record DiscoveryIntent(string BuildRun, string RuntimeDigest, bool Final);
