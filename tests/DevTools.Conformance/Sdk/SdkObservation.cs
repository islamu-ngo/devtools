namespace DevTools.Conformance.Sdk;

internal sealed record SdkObservation(int ExitCode, string StandardOutput, string StandardError)
{
    internal string RequireSuccess()
    {
        if (ExitCode != 0)
        {
            throw new InvalidDataException($"SDK prerequisite failed (exit {ExitCode}).");
        }

        return StandardOutput.Trim();
    }

    internal void RequireRejection(SdkDiagnostic diagnostic)
    {
        bool observed = false;
        string expected = $"error {diagnostic}:";
        foreach (string stream in new[] { StandardOutput, StandardError })
        {
            foreach (ReadOnlySpan<char> line in stream.AsSpan().EnumerateLines())
            {
                int offset = line.IndexOf("error ", StringComparison.Ordinal);
                if (offset < 0)
                {
                    continue;
                }

                if (!line[offset..].StartsWith(expected, StringComparison.Ordinal))
                {
                    throw new InvalidDataException($"Unrelated compiler error during the {diagnostic} probe.");
                }

                observed = true;
            }
        }

        if (ExitCode != 1 || !observed)
        {
            throw new InvalidDataException($"Expected {diagnostic}, observed SDK exit {ExitCode} without the required refusal.");
        }

        Console.WriteLine($"Observed {diagnostic}.");
    }

    public override string ToString() => $"SDK exit: {ExitCode}";
}
