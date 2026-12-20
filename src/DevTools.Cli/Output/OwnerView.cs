namespace DevTools.Cli.Output;

internal sealed record OwnerView(string Project, string Framework, string Profile, string? Provider, string? Runtime, int Required);
