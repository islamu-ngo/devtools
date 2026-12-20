namespace DevTools.Tests.Policy;

internal sealed class PolicyClock : TimeProvider
{
    internal DateTimeOffset Now { get; set; } = new(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
