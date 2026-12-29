using System.Diagnostics;

namespace DevTools.Conformance.Sdk;

internal static class SdkProbe
{
    internal static Task<SdkObservation> ObserveAsync(SdkCommand command)
    {
        string directory = command.Project.DirectoryName ?? throw new InvalidDataException("Missing project directory.");
        ProcessStartInfo start = IsolatedHost(workingDirectory: directory);
        start.Environment["GITHUB_ACTIONS"] = "true";
        foreach (string argument in command.Arguments)
        {
            start.ArgumentList.Add(argument);
        }

        return ObserveProcessAsync(start);
    }

    internal static Task<SdkObservation> ObserveProcessAsync(ProcessStartInfo start, string? standardInput = null) =>
        ObserveProcessAsync(start, standardInput, discovery: false);

    internal static Task<SdkObservation> DiscoverAsync(ProcessStartInfo start) =>
        ObserveProcessAsync(start, standardInput: null, discovery: true);

    internal static Task<SdkObservation> ObserveControlledAsync(ProcessStartInfo start, Func<Process, CancellationToken, Task> control) =>
        ObserveProcessAsync(start, standardInput: null, discovery: false, control: control);

    internal static async Task<(SdkObservation Result, string[] Trace)> TraceLaunchesAsync(ProcessStartInfo start, string trace)
    {
        string host = start.FileName;
        string[] command = [host, .. start.ArgumentList];
        start.FileName = "/usr/bin/strace";
        start.ArgumentList.Clear();
        foreach (string token in new[] { "-f", "--seccomp-bpf", "-s", "4096", "-e", "trace=execve", "-o", trace, "--" }.Concat(command))
        {
            start.ArgumentList.Add(token);
        }
        SdkObservation result = await ObserveProcessAsync(start);
        var file = new FileInfo(trace);
        if (file.LinkTarget is not null || file.Length is <= 0 or > 4 * 1024 * 1024)
        {
            throw new InvalidDataException("Missing or oversized native launch witness.");
        }
        string[] lines = File.ReadAllLines(trace);
        // A truncated trace cannot establish that no runtime started.
        int separator = lines[0].IndexOf(' ');
        string exit = FormattableString.Invariant($"+++ exited with {result.ExitCode} +++");
        if (separator <= 0 || !lines[0][..separator].All(char.IsAsciiDigit) ||
            !lines[0][separator..].TrimStart().StartsWith($"execve(\"{host}\",", StringComparison.Ordinal) ||
            !lines.Any(line => line.StartsWith(lines[0][..(separator + 1)], StringComparison.Ordinal) &&
                line[separator..].TrimStart() == exit))
        {
            throw new InvalidDataException("Unconfirmed native command entry or exit.");
        }
        return (result, lines);
    }

    private static async Task<SdkObservation> ObserveProcessAsync(ProcessStartInfo start, string? standardInput, bool discovery,
        Func<Process, CancellationToken, Task>? control = null)
    {
        using Process child = Process.Start(start) ?? throw new InvalidOperationException();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        try
        {
            Task<string> output = discovery
                ? DiscoveryOutput.ReadAsync(source: child.StandardOutput.BaseStream, cancellation: limit.Token)
                : ReadAsync(stream: child.StandardOutput, token: limit.Token);
            Task<string> errors = ReadAsync(stream: child.StandardError, token: limit.Token);
            if (standardInput is not null)
            {
                await child.StandardInput.WriteAsync(standardInput.AsMemory(), limit.Token);
                child.StandardInput.Close();
            }
            if (control is not null)
            {
                await control(child, limit.Token);
            }
            await child.WaitForExitAsync(limit.Token);
            await Task.WhenAll(output, errors);
            return new SdkObservation(
                ExitCode: child.ExitCode,
                StandardOutput: await output,
                StandardError: await errors);
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
                using var shutdown = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await child.WaitForExitAsync(shutdown.Token);
            }
        }
    }

    internal static ProcessStartInfo IsolatedHost(string workingDirectory)
    {
        string host = Path.Combine(Environment.GetEnvironmentVariable("DOTNET_ROOT")
            ?? throw new InvalidDataException("Provision DOTNET_ROOT before running the laboratory."),
            OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        if (!Path.IsPathFullyQualified(host))
        {
            throw new InvalidDataException("The SDK host must be absolute.");
        }

        var start = new ProcessStartInfo(host)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment.Clear();
        foreach (string key in new[] { "DOTNET_ROOT", "DOTNET_CLI_HOME", "HOME", "USERPROFILE", "SystemRoot",
            "TMPDIR", "TMP", "TEMP", "NUGET_PACKAGES" })
        {
            if (Environment.GetEnvironmentVariable(key) is string value)
            {
                start.Environment.Add(key, value);
            }
        }

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"] = "true";
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
        start.Environment["DOTNET_GCConserveMemory"] = "5";
        start.Environment["DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER"] = "1";
        start.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["ISLAMU_EXECUTION_PROFILE"] = "constrained";
        start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en-US";
        return start;
    }

    private static async Task<string> ReadAsync(StreamReader stream, CancellationToken token)
    {
        const int Capacity = 65536;
        var buffer = new char[Capacity + 1];
        int length = await stream.ReadBlockAsync(buffer, token);
        if (length > Capacity)
        {
            while (await stream.ReadAsync(buffer, token) != 0)
            {
                // Drain excess without retaining it or blocking the other stream.
            }

            throw new InvalidDataException("SDK observation exceeded its bound.");
        }

        return new string(buffer, 0, length);
    }
}
