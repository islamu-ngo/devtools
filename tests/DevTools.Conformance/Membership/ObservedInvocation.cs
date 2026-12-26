using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Membership;

[SupportedOSPlatform("linux")]
internal sealed record ObservedInvocation(JsonElement Answer, string[] Launches, string[] Runs)
{
    internal static async Task<ObservedInvocation> CaptureAsync(ComparisonFixture fixture, string entry,
        int exit, int launches, params string[] arguments)
    {
        var start = SdkProbe.IsolatedHost(fixture.Checkout);
        start.Environment["HOME"] = fixture.Home;
        start.Environment["DOTNET_CLI_HOME"] = fixture.Home;
        string trace = Path.Combine(fixture.Home, Guid.NewGuid().ToString("N") + ".trace");
        string host = start.FileName;
        start.FileName = "/usr/bin/strace";
        foreach (string token in new[] { "-f", "-s", "4096", "-e", "trace=execve", "-o", trace, "--", host, entry }
            .Concat(arguments).Append("--format").Append("json"))
        {
            start.ArgumentList.Add(token);
        }
        var before = Directory.EnumerateDirectories(fixture.Store).ToHashSet(StringComparer.Ordinal);
        SdkObservation result = await SdkProbe.ObserveProcessAsync(start);
        string[] lines = [.. File.ReadLines(trace).Where(line => line.Contains("execve(\"/runtime/dotnet\"", StringComparison.Ordinal))];
        using JsonDocument document = NativeJson.Parse(result.StandardOutput);
        JsonElement answer = document.RootElement;
        string[] runs = [.. Directory.EnumerateDirectories(fixture.Store).Except(before)];
        if (result.ExitCode != exit || result.StandardError.Length != 0 ||
            answer.GetProperty("operationsStarted").GetInt32() != launches || runs.Length != launches ||
            result.StandardOutput.Contains(fixture.Home, StringComparison.Ordinal) ||
            result.StandardOutput.Contains("/module/", StringComparison.Ordinal) || result.StandardOutput.Contains("Synthetic.", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Expected exit {exit} with {launches} starts; saw {result.ExitCode} and {lines.Length} runtime entries.");
        }
        return new ObservedInvocation(Answer: answer.Clone(), Launches: lines, Runs: runs);
    }
}
