namespace DevTools.Cli.Output;

internal sealed record EdgeView(string Source, string Scenario, string Outcome, string Owner, string Framework,
    string Profile, string? Provider, string? Runtime, string Occurrence);
