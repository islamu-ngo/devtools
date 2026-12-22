using System.Collections.Immutable;
using System.Diagnostics;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Producer;

/// <summary>One lab invocation. No public user arguments, repository config or retry policy.</summary>
internal sealed record FixtureLaunch(FixtureModule Module, TrialFilter Selection)
{
    internal Scenario Scenario { get; init; }
    internal RowDirection Direction { get; init; }
    internal bool SuppressCompanion { get; init; }

    internal async Task<ImmutableArray<DiscoveredCase>> DiscoverAsync()
    {
        string content = await DiscoverJsonAsync();
        return DiscoveredCase.Read(content: content, assembly: Module.FullName);
    }

    internal async Task<string> DiscoverJsonAsync()
    {
        NativeRun discovery = await LaunchAsync(discovery: true);
        discovery.RequireExit(expected: 0);
        discovery.RequireBodies(expected: []);
        return discovery.Process.StandardOutput;
    }

    internal Task<NativeRun> ExecuteAsync()
    {
        if (Selection.Arguments.IsDefaultOrEmpty)
        {
            throw new InvalidDataException("An empty selection must not start a test application.");
        }

        return LaunchAsync(discovery: false);
    }

    private async Task<NativeRun> LaunchAsync(bool discovery)
    {
        DirectoryInfo attempt = Directory.CreateTempSubdirectory("devtools-native-");
        DirectoryInfo results = attempt.CreateSubdirectory("results");
        string config = Path.Combine(attempt.FullName, "isolated.json");
        string body = Path.Combine(attempt.FullName, "body");
        File.WriteAllText(path: config, contents: "{}");
        ProcessStartInfo start = Sdk.SdkProbe.IsolatedHost(workingDirectory: attempt.FullName);
        ConfigureEnvironment(start: start, witness: body);
        start.ArgumentList.Add(Module.Assembly.FullName);
        start.ArgumentList.Add("--no-banner");
        start.ArgumentList.Add("--config-file");
        start.ArgumentList.Add(config);
        start.ArgumentList.Add("--results-directory");
        start.ArgumentList.Add(results.FullName);
        start.ArgumentList.Add("--maximum-parallel-tests");
        start.ArgumentList.Add("1");
        if (discovery)
        {
            start.ArgumentList.Add("--list-tests");
            start.ArgumentList.Add("json");
        }

        foreach (string argument in Selection.Arguments)
        {
            start.ArgumentList.Add(argument);
        }

        SdkObservation process = discovery
            ? await SdkProbe.DiscoverAsync(start)
            : await SdkProbe.ObserveProcessAsync(start);
        if (results.EnumerateFileSystemInfos().Any(IsUnexpectedArtifact) ||
            process.StandardOutput.Contains("::", StringComparison.Ordinal) ||
            File.Exists(start.Environment["GITHUB_STEP_SUMMARY"]))
        {
            throw new InvalidDataException("Unapproved native artifact or workflow command.");
        }

        ImmutableArray<BodyEntry> entries = File.Exists(body) ? [.. File.ReadLines(body).Select(BodyEntry.Parse)] : [];
        return new NativeRun(Process: process, Bodies: entries, Results: results);
    }

    private void ConfigureEnvironment(ProcessStartInfo start, string witness)
    {
        start.Environment["DEVTOOLS_BODY_WITNESS"] = witness;
        start.Environment["DEVTOOLS_TRIAL"] = Scenario.ToString();
        start.Environment["DEVTOOLS_ROW_ORDER"] = Direction.ToString().ToLowerInvariant();
        start.Environment["TESTINGPLATFORM_TELEMETRY_OPTOUT"] = "1";
        start.Environment["TUNIT_DISABLE_GITHUB_REPORTER"] = "true";
        start.Environment["TUNIT_DISABLE_JUNIT_REPORTER"] = "true";
        start.Environment["TUNIT_DISABLE_LOGO"] = "true";
        start.Environment["TUNIT_DISABLE_ARTIFACT_UPLOAD"] = "true";
        start.Environment["TUNIT_AGGREGATE_REPORTS"] = "off";
        start.Environment["GITHUB_STEP_SUMMARY"] = Path.Combine(start.WorkingDirectory, "synthetic-summary");
        if (SuppressCompanion)
        {
            start.Environment["TUNIT_DISABLE_JSON_REPORT"] = "true";
        }
    }

    internal static bool IsUnexpectedArtifact(FileSystemInfo entry) =>
        entry is not FileInfo || entry.LinkTarget is not null ||
        !(entry.Name.EndsWith(".tunit-report.json", StringComparison.Ordinal) ||
          entry.Name.EndsWith(".html", StringComparison.Ordinal));
}
