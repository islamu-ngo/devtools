using System.Diagnostics;

namespace DevTools.Conformance;

internal static class SdkProbe
{
    internal static async Task<string> RunAsync(string directory, string[] arguments)
    {
        var (exit, output, _) = await ExecuteAsync(directory, arguments);
        if (exit != 0)
        {
            throw new InvalidDataException($"SDK {arguments[0]} prerequisite failed ({exit}).");
        }

        return output.Trim();
    }

    internal static async Task ExpectErrorAsync(string directory, string[] arguments, string diagnostic)
    {
        var (exit, output, errors) = await ExecuteAsync(directory, arguments);
        if (exit != 1 || !(output + errors).Contains($"error {diagnostic}:", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Expected {diagnostic}, observed SDK exit {exit} without the required refusal.");
        }

        Console.WriteLine($"Observed {diagnostic}.");
    }

    private static async Task<(int Exit, string Output, string Errors)> ExecuteAsync(string directory, string[] arguments)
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
            WorkingDirectory = directory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment.Clear();
        foreach (string key in new[] { "DOTNET_ROOT", "DOTNET_CLI_HOME", "HOME", "USERPROFILE", "SystemRoot",
            "TMPDIR", "TMP", "TEMP", "NUGET_PACKAGES" })
        {
            if (Environment.GetEnvironmentVariable(key) is string value)
            {
                start.Environment.Add(key, value);
            }
        }

        start.Environment["GITHUB_ACTIONS"] = "true";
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
        using Process child = Process.Start(start) ?? throw new InvalidOperationException();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        try
        {
            Task<string> output = ReadAsync(child.StandardOutput, limit.Token);
            Task<string> errors = ReadAsync(child.StandardError, limit.Token);
            await child.WaitForExitAsync(limit.Token);
            await Task.WhenAll(output, errors);
            return (child.ExitCode, await output, await errors);
        }
        catch (OperationCanceledException)
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
                using var shutdown = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await child.WaitForExitAsync(shutdown.Token);
            }

            throw;
        }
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
