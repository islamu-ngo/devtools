namespace DevTools.Execution.Journal;

internal sealed record BuildIntent(string ToolRuntime, string ConsumerSdk, string WorkingDirectory,
    string Project, string? Solution, string Framework, string Moniker, string? Runtime, string OutputType,
    Dictionary<string, string> Inputs);
