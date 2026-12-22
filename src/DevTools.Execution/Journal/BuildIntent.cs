namespace DevTools.Execution.Journal;

internal sealed record BuildIntent(string ToolRuntime, string ConsumerSdk, string WorkingDirectory,
    string Project, string? Solution, string Framework, string Moniker, string? Runtime, string OutputType,
    Dictionary<string, string> Inputs)
{
    // Deserialization creates separate dictionaries; their insertion order is not part of the build identity.
    internal bool Matches(BuildIntent other) =>
        ToolRuntime == other.ToolRuntime && ConsumerSdk == other.ConsumerSdk && WorkingDirectory == other.WorkingDirectory &&
        Project == other.Project && Solution == other.Solution && Framework == other.Framework && Moniker == other.Moniker &&
        Runtime == other.Runtime && OutputType == other.OutputType && Inputs.Count == other.Inputs.Count &&
        Inputs.All(pair => other.Inputs.TryGetValue(pair.Key, out string? digest) && digest == pair.Value);
}
