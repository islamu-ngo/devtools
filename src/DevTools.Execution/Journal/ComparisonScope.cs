using DevTools.Core.Identity;

namespace DevTools.Execution.Journal;

/// <summary>Comparison has no assertion authority, but its owners still belong to one invocation.</summary>
internal sealed record ComparisonScope(Guid Invocation, int OwnerCount, string? Reference, string? Local)
{
    internal bool IsValid => Invocation != Guid.Empty && OwnerCount is > 0 and <= 64 &&
        (Reference is null ? Local is null : Sha256Digest.TryParse(Reference, out _)) &&
        (Local is null || Sha256Digest.TryParse(Local, out _));
}
