using DevTools.Core.Policy;

namespace DevTools.Execution.Journal;

internal sealed record DiscoveryIntent(string BuildRun, string RuntimeDigest, bool Final,
    string Module, string Assembly, TraitMapping Mapping);
