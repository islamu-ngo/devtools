namespace DevTools.Execution.Evidence;

[Flags]
public enum CompanionDefect
{
    None = 0,
    Envelope = 1,
    Session = 2,
    Record = 4,
    Coverage = 8,
    Counters = 16,
    Ancestry = 32,
    AmbiguousTrace = 64,
    Attempt = 128,
    Timing = 256,
}
