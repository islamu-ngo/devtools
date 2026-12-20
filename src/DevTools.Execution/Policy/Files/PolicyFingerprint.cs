using DevTools.Core.Identity;

namespace DevTools.Execution.Policy.Files;

internal readonly record struct PolicyFingerprint(LinuxFileStatus Status, Sha256Digest Digest)
{
    internal bool Matches(PolicyFile file) =>
        Status.SameVersion(file.Status) && Digest == Sha256Digest.Compute(file.Content.Span);
}
