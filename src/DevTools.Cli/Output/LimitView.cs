using DevTools.Core.Policy;

namespace DevTools.Cli.Output;

internal sealed class LimitView(ResourceLimits limits)
{
    public int MemoryMiB { get; } = limits.MemoryMiB;
    public int TimeoutSeconds { get; } = checked((int)limits.Timeout.TotalSeconds);
}
