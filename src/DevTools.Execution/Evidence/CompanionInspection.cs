using DevTools.Core.Evidence;

namespace DevTools.Execution.Evidence;

/// <summary>Attribution can survive damage that disqualifies the publication from settlement.</summary>
public sealed record CompanionInspection(Guid? Publication, EvidenceDecision Decision, CompanionDefect Defects)
{
    public bool Bound => Publication.HasValue && Defects == CompanionDefect.None;

    internal EvidenceDecision WithTransport(bool clean) =>
        !clean && Decision == EvidenceDecision.Clean ? EvidenceDecision.Incomplete : Decision;

    internal static CompanionInspection Rejected(CompanionDefect reason) =>
        new(Publication: null, Decision: EvidenceDecision.Incomplete, Defects: reason);
}
