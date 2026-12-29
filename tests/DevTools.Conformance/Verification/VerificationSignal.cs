using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal static class VerificationSignal
{
    internal static void RequireCancelled(SdkObservation result, string active, string[] runs)
    {
        using var document = NativeJson.Parse(result.StandardOutput);
        var answer = document.RootElement;
        int batches = answer.GetProperty("assertionBatches").GetInt32();
        if (result.ExitCode != 7 || result.StandardError.Length != 0 || answer.Text("settlement") != "settled" ||
            answer.GetProperty("reasons")[0].GetString() != "cancelled" || runs.Length != 5 ||
            answer.GetProperty("operationsStarted").GetInt32() != 5 || answer.Text("run") != Path.GetFileName(active) ||
            Directory.EnumerateFileSystemEntries(Path.Combine(active, "scratch")).Any() || batches != 0)
        {
            throw new InvalidDataException($"Blocked launcher: exit {result.ExitCode}, batches {batches}.");
        }
        using var seal = NativeJson.Read(new FileInfo(Path.Combine(active, "seal.json")));
        using var receipt = NativeJson.ReadSealed(new FileInfo(Path.Combine(active, "receipt.json")), seal.RootElement.Text("receipt"));
        if (receipt.RootElement.GetProperty("payloadReleased").GetBoolean() ||
            receipt.RootElement.Text("completion") != "CallerCancelled" || answer.Text("authority") != "none")
        {
            throw new InvalidDataException("A cancelled launcher released its payload.");
        }
        Console.WriteLine("Blocked launcher cancelled before the first assertion release.");
    }

    internal static void AfterReport(Process cli, string run, string[] paths)
    {
        var record = ComparisonFixture.Read(Path.Combine(run, "launch.json"));
        int pid = record["pid"]!.GetValue<int>();
        string proc = "/proc/" + pid.ToString(CultureInfo.InvariantCulture);
        using var launcher = Process.GetProcessById(pid);
        string stat = File.ReadAllText(Path.Combine(proc, "stat"));
        string[] fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ');
        var report = new FileInfo(Directory.GetFiles(Path.Combine(run, "scratch", "results"), "*.tunit-report.json").Single());
        using var publication = NativeJson.Read(report);
        if (paths.Length != 5 || publication.RootElement.GetProperty("summary").GetProperty("failed").GetInt32() != 1 ||
            fields[1] != cli.Id.ToString(CultureInfo.InvariantCulture) || fields[19] != record["startTicks"]!.ToString() ||
            launcher.ProcessName != "bwrap" || launcher.HasExited)
        {
            throw new InvalidDataException("Expected the live owned launcher and a published failure.");
        }
        launcher.Kill();
        Console.WriteLine("Signalled the bound assertion launcher after the original failure was published.");
    }

    internal static void RequireFailure(SdkObservation observed, string run, string[] paths)
    {
        using var result = NativeJson.Parse(observed.StandardOutput);
        var answer = result.RootElement;
        if (observed.ExitCode != 5 || answer.Text("settlement") != "unknown" || paths.Length != 5 ||
            answer.GetProperty("assertionBatches").GetInt32() != 1 || File.Exists(Path.Combine(run, "seal.json")))
        {
            throw new InvalidDataException($"Signalled failure: exit {observed.ExitCode}, settlement {answer.Text("settlement")}.");
        }
    }
}
