namespace DevTools.Conformance.Verification;

internal enum VerificationFault
{
    DiscoveryReview,
    MissingInput,
    ReceiptCollision,
    PayloadCollision,
    LostOriginal,
    BeforeRelease,
    CancelledParent,
    Deadline,
    MalformedReport,
    DamagedRetry,
    SignalAfterReport,
}
