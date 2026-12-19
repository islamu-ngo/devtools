namespace DevTools.Witness;

/// <summary>Lab-only observations. No test framework or conformance reader is referenced here.</summary>
internal static class BodyWitness
{
    internal static void Record(string occurrence, BodyOutcome outcome)
    {
        string? path = Environment.GetEnvironmentVariable("DEVTOOLS_BODY_WITNESS");
        if (path is null || !Path.IsPathFullyQualified(path))
        {
            throw new InvalidOperationException("An isolated witness file is required.");
        }

        File.AppendAllText(path: path, contents: $"{occurrence}:{outcome}\n");
    }
}
