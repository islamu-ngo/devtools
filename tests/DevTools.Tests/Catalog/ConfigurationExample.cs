namespace DevTools.Tests.Catalog;

internal sealed record ConfigurationExample(string Id, string Subject, string Profile, string Framework)
{
    public string? Provider { get; init; }
    public string? Runtime { get; init; }
}
