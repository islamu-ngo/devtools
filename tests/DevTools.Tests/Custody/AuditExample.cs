using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Tests.Requests;

namespace DevTools.Tests.Custody;

[SupportedOSPlatform("linux")]
internal sealed class AuditExample
{
    private static readonly string _root = Path.GetFullPath("../../../../..", AppContext.BaseDirectory);
    private readonly InspectionExample _sample = new();

    internal AuditExample(string scenario, string? sharedStore = null, int timeoutSeconds = 10, bool interruptLaunch = false)
    {
        Store = sharedStore ?? Directory.CreateTempSubdirectory("audit-store-").FullName;
        var host = InspectionExample.ReadObject(Path.Combine(_sample.PolicyDirectory, "host.json"));
        string checker = Path.Combine(_root, "tests", "fixtures", "DevTools.Child", "bin", "Release",
            new DirectoryInfo(AppContext.BaseDirectory).Name, "DevTools.Child.dll");
        string digest = Hash(checker);
        Checker = Path.Combine(_sample.PolicyDirectory, digest + ".dll");
        File.Copy(checker, Checker);
        File.SetUnixFileMode(Checker, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        host["executionHost"] = new JsonObject
        {
            ["store"] = Store, ["bubblewrapSha256"] = Hash("/usr/bin/bwrap"), ["delegatedCgroup"] = interruptLaunch,
            ["builds"] = new JsonArray(),
            ["checks"] = new JsonArray(new JsonObject
            {
                ["id"] = "dependencies", ["configuration"] = "audit-deps", ["profile"] = "unit",
                ["checkerSha256"] = digest,
            }),
        };
        host["permissions"]!.AsArray().Add(new JsonObject
        {
            ["configuration"] = "audit-deps", ["effects"] = new JsonArray("audit"),
        });
        _sample.Provision("host.json", host);
        JsonObject repository = InspectionExample.ReadObject(_sample.Repository);
        repository["limits"]!["timeoutSeconds"] = timeoutSeconds;
        repository["resources"]!.AsArray().Single(row => row!["kind"]!.GetValue<string>() == "audit")!["display"] = scenario;
        File.WriteAllText(_sample.Repository, repository.ToJsonString());
        _sample.Approve("audit-deps");
        if (interruptLaunch)
        {
            Delegation = Directory.CreateTempSubdirectory("delegation-").FullName;
        }
    }

    internal string Store { get; }
    internal string Checker { get; }
    internal string Run => Directory.EnumerateDirectories(Store).Single();
    internal string Scratch => Path.Combine(Run, "scratch");
    internal string Repository => _sample.Repository;

    internal string Trace => Path.Combine(_sample.Home, "files.trace");
    internal string? Delegation { get; }

    internal void ReplaceReceipt(JsonObject receipt)
    {
        string path = Path.Combine(Run, "receipt.json");
        string sealPath = Path.Combine(Run, "seal.json");
        JsonObject seal = InspectionExample.ReadObject(sealPath);
        File.WriteAllText(path, receipt.ToJsonString());
        seal["receipt"] = Hash(path);
        File.WriteAllText(sealPath, seal.ToJsonString());
    }

    internal async Task RequireMissingReplyAsync()
    {
        var receipt = InspectionExample.ReadObject(Path.Combine(Run, "receipt.json"));
        if (receipt["outcome"]!.ToString() != "InvalidResponse" || receipt["exitCode"]!.GetValue<int>() != 0 ||
            receipt["acceptedReply"]!.GetValue<bool>() || receipt["failedReply"]!.GetValue<bool>())
        {
            throw new InvalidDataException("Expected a sealed audit with neither reply.");
        }
        await new AuditExample("fast", sharedStore: Store).RequestAsync(exit: 0);

        // A missing reply and nonzero exit are consistent with infrastructure failure.
        // A signal must also explain that exit; the exit by itself cannot imply a signal.
        await RequireTerminationAsync(255, "SIGINT", null);
        await RequireTerminationAsync(143, "SIGINT", "SIGTERM");
        await RequireTerminationAsync(137, "SIGINT", "9");
        await RequireTerminationAsync(147, "19", null); // SIGSTOP cannot terminate the launcher.

        static async Task RequireTerminationAsync(int exit, string contradictory, string? valid)
        {
            var example = new AuditExample("empty");
            await example.RequestAsync(exit: 8);
            var record = InspectionExample.ReadObject(Path.Combine(example.Run, "receipt.json"));
            record["outcome"] = "Infrastructure";
            record["exitCode"] = exit;
            record["signal"] = contradictory;
            example.ReplaceReceipt(record);
            var refused = await example.RequestAsync(exit: 8);
            if (refused.GetProperty("operationsStarted").GetInt32() != 0 ||
                refused.GetProperty("reasons")[0].GetString() != "unresolved")
            {
                throw new InvalidDataException($"Accepted signal {contradictory} with exit {exit}.");
            }
            record["signal"] = valid;
            example.ReplaceReceipt(record);
            await new AuditExample("fast", sharedStore: example.Store).RequestAsync(exit: 0);
        }
    }

    internal async Task<int> FailDeliveryAsync()
    {
        string runtime = Environment.GetEnvironmentVariable("DOTNET_ROOT") ?? throw new InvalidOperationException();
        var start = new ProcessStartInfo("/usr/bin/bash")
        {
            WorkingDirectory = _sample.Checkout, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true,
        };
        start.Environment.Clear();
        start.Environment["HOME"] = _sample.Home;
        start.Environment["DOTNET_ROOT"] = runtime;
        start.Environment["TMPDIR"] = Path.GetTempPath();
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add("exec \"$@\" >/dev/full");
        start.ArgumentList.Add("delivery");
        start.ArgumentList.Add(Path.Combine(runtime, "dotnet"));
        start.ArgumentList.Add(Path.Combine(_root, "src", "DevTools.Cli", "bin", "Release",
            new DirectoryInfo(AppContext.BaseDirectory).Name, "DevTools.Cli.dll"));
        foreach (string token in new[] { "audit", "dependencies", "--format", "json" })
        {
            start.ArgumentList.Add(token);
        }
        using Process child = Process.Start(start) ?? throw new InvalidOperationException();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        Task<string> errors = child.StandardError.ReadToEndAsync(limit.Token);
        await child.WaitForExitAsync(limit.Token);
        return (await errors).Length == 0 ? child.ExitCode : throw new InvalidDataException("Unexpected fallback.");
    }

    internal async Task<JsonElement> RequestAsync(int exit, PosixSignal? signal = null, string marker = "entered",
        bool failIntent = false, bool ci = false)
    {
        string runtime = Environment.GetEnvironmentVariable("DOTNET_ROOT") ?? throw new InvalidOperationException();
        var start = new ProcessStartInfo(Path.Combine(runtime, "dotnet"))
        {
            WorkingDirectory = _sample.Checkout, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
        };
        start.Environment.Clear();
        start.Environment["HOME"] = _sample.Home;
        start.Environment["DOTNET_ROOT"] = runtime;
        start.Environment["DOTNET_EnableDiagnostics"] = "0";
        start.Environment["TMPDIR"] = Path.GetTempPath();
        start.Environment["GITHUB_OUTPUT"] = Path.Combine(_sample.Home, "forbidden");
        start.Environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = "https://canary.invalid";
        if (ci)
        {
            start.Environment["GITHUB_ACTIONS"] = "true";
        }
        if (Delegation is not null)
        {
            // Overlay only a private directory. No writable host cgroup and no real delegation required.
            string entry = File.ReadLines("/proc/self/cgroup").Single(line => line.StartsWith("0::/", StringComparison.Ordinal));
            string group = "/sys/fs/cgroup" + entry[3..];
            foreach (string name in new[] { "memory.max", "memory.current" })
            {
                File.WriteAllText(Path.Combine(Delegation, name), File.ReadAllText(Path.Combine(group, name)));
            }
            start.FileName = "/usr/bin/bwrap";
            foreach (string part in new[] { "--unshare-user", "--unshare-pid", "--unshare-net", "--die-with-parent",
                "--ro-bind", "/", "/", "--proc", "/proc", "--dev", "/dev", "--bind", Path.GetTempPath(), Path.GetTempPath(),
                "--bind", Delegation, group, "--chdir", _sample.Checkout, "--", "/usr/bin/strace", "-f", "-y",
                "-e", "trace=fsync,openat,execve", "-e", "inject=fsync:error=ENOSPC:when=14", "-o", Trace,
                "--", Path.Combine(runtime, "dotnet") })
            {
                start.ArgumentList.Add(part);
            }
        }
        else if (failIntent)
        {
            start.FileName = "/usr/bin/strace";
            foreach (string part in new[] { "-f", "-y", "-e", "trace=fsync,execve", "-e",
                "inject=fsync:error=ENOSPC:when=2", "-o", Trace, "--", Path.Combine(runtime, "dotnet") })
            {
                start.ArgumentList.Add(part);
            }
        }
        start.ArgumentList.Add(Path.Combine(_root, "src", "DevTools.Cli", "bin", "Release",
            new DirectoryInfo(AppContext.BaseDirectory).Name, "DevTools.Cli.dll"));
        foreach (string argument in new[] { "audit", "dependencies", "--format", "json" })
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start) ?? throw new InvalidOperationException();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        try
        {
            process.StandardInput.Close();
            Task<string> output = process.StandardOutput.ReadToEndAsync(limit.Token);
            Task<string> errors = process.StandardError.ReadToEndAsync(limit.Token);
            int? descendant = null;
            if (signal is { } stop)
            {
                await AwaitMarkerAsync(marker, limit.Token);
                int launcher = InspectionExample.ReadObject(Path.Combine(Run, "launch.json"))["pid"]!.GetValue<int>();
                descendant = OnlyChild(OnlyChild(launcher));
                process.Signal(stop);
            }
            await process.WaitForExitAsync(limit.Token);
            if (descendant is int pid && Directory.Exists(FormattableString.Invariant($"/proc/{pid}")))
            {
                throw new InvalidDataException("A descendant survived settlement.");
            }
            string text = await output;
            if (process.ExitCode != exit || (await errors).Length != 0 ||
                text.Contains("private-canary", StringComparison.Ordinal) || text.Contains(Store, StringComparison.Ordinal) ||
                text.Contains(_sample.Home, StringComparison.Ordinal) || File.Exists(Path.Combine(_sample.Home, "forbidden")) ||
                !ResultContract.Accepts(text))
            {
                throw new InvalidDataException($"Audit delivery: expected {exit}, received {process.ExitCode}.");
            }
            using var result = JsonDocument.Parse(text, new JsonDocumentOptions { AllowDuplicateProperties = false });
            return result.RootElement.Clone();
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }
    }

    private static int OnlyChild(int pid)
    {
        string path = FormattableString.Invariant($"/proc/{pid}/task/{pid}/children");
        return int.Parse(File.ReadAllText(path).Trim(), NumberStyles.None, CultureInfo.InvariantCulture);
    }

    internal async Task AwaitMarkerAsync(string marker, CancellationToken token)
    {
        while (!Directory.EnumerateDirectories(Store).Any(run => File.Exists(Path.Combine(run, "scratch", marker))))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(15), token);
        }
    }

    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}
