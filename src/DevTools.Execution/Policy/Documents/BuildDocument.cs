using System.Collections.Immutable;

namespace DevTools.Execution.Policy.Documents;

internal sealed record BuildDocument(
    string Configuration, string SdkVersion, string FrameworkMoniker, string OutputType,
    ImmutableDictionary<string, string> Inputs);
