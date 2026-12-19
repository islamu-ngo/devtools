using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Producer;

internal sealed record NativeRun(SdkObservation Process, ImmutableArray<BodyEntry> Bodies, DirectoryInfo Results)
{
    internal void RequireExit(int expected)
    {
        if (Process.ExitCode != expected || Process.StandardError.Length != 0)
        {
            throw new InvalidDataException($"Expected native exit {expected}, observed {Process.ExitCode} or unexpected stderr.");
        }
    }

    internal void RequireBodies(IEnumerable<BodyEntry> expected)
    {
        if (!Bodies.SequenceEqual(expected))
        {
            throw new InvalidDataException("Independent body history differs from the original expectation.");
        }
    }

    internal JsonDocument OpenCompanion()
    {
        FileInfo companion = Results.EnumerateFiles("*.tunit-report.json").Single();
        return NativeJson.Read(companion);
    }
}
