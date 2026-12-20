namespace DevTools.Core.Selection;

public enum SelectionProblemKind
{
    InvalidRequest = 1,
    UnknownResource,
    AmbiguousResource,
    SelectionRequired,
    IncompatibleSelection,
    WouldNarrowClaim,
}
