using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace DevTools.Child;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args is ["descendant"])
        {
            File.WriteAllText("/tmp/descendant", "entered");
            await Task.Delay(TimeSpan.FromMinutes(1));
            File.WriteAllText("/tmp/escaped", "survived");
            return 1;
        }
        if (args is not ["audit-v1"] || Environment.ProcessId != 1 || Directory.Exists("/repo") ||
            Directory.Exists("/sdk") || Environment.CurrentDirectory != "/audit" ||
            Environment.GetEnvironmentVariable("GITHUB_ACTIONS") is not null ||
            Environment.GetEnvironmentVariable("GITHUB_OUTPUT") is not null ||
            Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT") is not null ||
            Environment.GetEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT") != "1" ||
            Environment.GetEnvironmentVariable("TESTINGPLATFORM_TELEMETRY_OPTOUT") != "1")
        {
            return 31;
        }
        File.WriteAllText("/tmp/entered", "yes");
        using JsonDocument repository = JsonDocument.Parse(File.ReadAllBytes("repository.json"));
        using JsonDocument requirements = JsonDocument.Parse(File.ReadAllBytes("requirements.json"));
        if (requirements.RootElement.GetProperty("claims").GetArrayLength() == 0)
        {
            return 32;
        }
        try
        {
            File.WriteAllText("/audit/unexpected-write", "writable");
            return 33;
        }
        catch (IOException error) when (error.HResult == 30) // EROFS
        {
            File.WriteAllText("/tmp/read-only", "confirmed");
        }
        string? scenario = repository.RootElement.GetProperty("resources").EnumerateArray()
            .Single(resource => resource.GetProperty("kind").GetString() == "audit").GetProperty("display").GetString();
        switch (scenario)
        {
            case "pressure":
                string payload = new('x', 512 * 1024);
                await Task.WhenAll(Console.Out.WriteAsync(payload), Console.Error.WriteAsync(payload));
                File.WriteAllText("/tmp/flooded", "yes");
                break;
            case "fail":
                Console.Error.WriteLine("::error::private-canary");
                Console.Write("audit-v1 fail\n");
                return 17;
            case "empty":
                return 0;
            case "wait":
                await Task.Delay(TimeSpan.FromMinutes(1));
                break;
            case "tree":
            {
                var shutdown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                using var handler = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
                {
                    context.Cancel = true;
                    shutdown.TrySetResult();
                });
                var start = new ProcessStartInfo("/runtime/dotnet") { UseShellExecute = false };
                start.ArgumentList.Add("/audit/checker.dll");
                start.ArgumentList.Add("descendant");
                using (Process.Start(start) ?? throw new InvalidOperationException())
                {
                    while (!File.Exists("/tmp/descendant"))
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(10));
                    }
                    await shutdown.Task.WaitAsync(TimeSpan.FromSeconds(30));
                    await Task.Delay(TimeSpan.FromMilliseconds(2200));
                    File.WriteAllText("/tmp/late-stream", "settled");
                    Console.Error.WriteLine("private-canary");
                }
                break;
            }
            case "late":
                await Task.Delay(TimeSpan.FromMilliseconds(500));
                break;
        }
        Console.Error.WriteLine("::group::private-canary");
        File.WriteAllText("/tmp/exiting", "yes");
        Console.Write("audit-v1 pass\n");
        return 0;
    }
}
