namespace DevTools.Core.Policy;

public readonly record struct ResourceLimits(int MemoryMiB, TimeSpan Timeout)
{
    public bool IsValid => MemoryMiB > 0 && Timeout > TimeSpan.Zero;

    public bool FitsWithin(ResourceLimits ceiling) =>
        IsValid && MemoryMiB <= ceiling.MemoryMiB && Timeout <= ceiling.Timeout;
}
