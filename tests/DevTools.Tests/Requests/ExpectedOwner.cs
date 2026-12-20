namespace DevTools.Tests.Requests;

/// <summary>Reviewed configured test module, not an exposing project or a count of scenario links.</summary>
internal sealed record ExpectedOwner(string Project, string Framework, string Profile, int Required)
{
    public string? Provider { get; init; }
    public string? Runtime { get; init; }
}
