namespace DevTools.Cli.Output;

internal sealed record NextAction(string Operation, string? Kind = null, string? Id = null);
