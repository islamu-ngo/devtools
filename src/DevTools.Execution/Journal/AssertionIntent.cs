namespace DevTools.Execution.Journal;

internal sealed record AssertionIntent(string DiscoveryRun, string DiscoveryDigest, string Selection, string[] Uids);
