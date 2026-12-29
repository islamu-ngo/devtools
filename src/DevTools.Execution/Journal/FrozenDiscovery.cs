using DevTools.Core.Identity;

namespace DevTools.Execution.Journal;

/// <summary>Bind the original bytes of every peer, including owners that never reach execution.</summary>
internal sealed record FrozenDiscovery(string Run, string Digest, string RuntimeDigest)
{
    internal bool IsValid => RunKey.TryParse(Run, out _) && Sha256Digest.TryParse(Digest, out _) &&
        Sha256Digest.TryParse(RuntimeDigest, out _);
}
