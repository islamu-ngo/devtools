using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using DevTools.Core.Identity;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Custody;

/// <summary>Only the separate host profile chooses the checker. The sandbox has no checkout or policy mount.</summary>
[SupportedOSPlatform("linux")]
internal sealed class AuditSandbox(AuditHost host)
{
    private const string _launcher = "/usr/bin/bwrap";

    internal void ValidateLauncher()
    {
        using var directory = LinuxPolicyFiles.OpenDirectory(Path.GetDirectoryName(_launcher)!);
        PolicyFile launcher = LinuxPolicyFiles.Read(directory: directory, name: Path.GetFileName(_launcher));
        const int WritableByOthers = 0x12;
        if (launcher.Status.Owner is not (0 or 65534) ||
            (launcher.Status.Mode & WritableByOthers) != 0 || Sha256Digest.Compute(launcher.Content.Span) != host.Sandbox)
        {
            throw new IOException("Unapproved isolation host.");
        }
    }

    internal ProcessStartInfo Prepare(RunStore store, AnonymousPipeServerStream release)
    {
        ValidateLauncher();
        DirectoryInfo runtime = new(Path.TrimEndingDirectorySeparator(RuntimeEnvironment.GetRuntimeDirectory()));
        string root = runtime.Parent?.Parent?.Parent?.FullName ?? throw new IOException("Missing runtime.");
        var start = new ProcessStartInfo(_launcher)
        {
            UseShellExecute = false, KillOnParentExit = true, WorkingDirectory = store.Payload,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            InheritedHandles = [release.ClientSafePipeHandle],
        };
        start.Environment.Clear();
        foreach (string token in new[]
        {
            "--unshare-user", "--unshare-pid", "--unshare-net", "--unshare-uts", "--unshare-ipc",
            "--disable-userns", "--die-with-parent", "--as-pid-1", "--new-session",
            "--ro-bind", "/usr", "/usr", "--ro-bind", "/lib", "/lib", "--ro-bind", "/lib64", "/lib64",
            "--ro-bind", Path.Combine(root, "dotnet"), "/runtime/dotnet",
            "--ro-bind", Path.Combine(root, "host"), "/runtime/host",
            "--ro-bind", runtime.FullName, "/runtime/shared/Microsoft.NETCore.App/" + runtime.Name,
            "--dev", "/dev", "--proc", "/proc", "--bind", store.Scratch, "/tmp",
            "--args", release.GetClientHandleAsString(), "--remount-ro", "/", "--chdir", "/audit",
            "--", "/runtime/dotnet", "/audit/checker.dll", "audit-v1",
        })
        {
            start.ArgumentList.Add(token);
        }
        var environment = start.Environment;
        environment["HOME"] = "/tmp";
        environment["TMPDIR"] = "/tmp";
        environment["LANG"] = "C.UTF-8";
        environment["DOTNET_ROOT"] = "/runtime";
        environment["DOTNET_EnableDiagnostics"] = "0";
        environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        environment["DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER"] = "1";
        environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        environment["DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"] = "true";
        environment["DOTNET_PROCESSOR_COUNT"] = "2";
        environment["DOTNET_GCConserveMemory"] = "5";
        environment["MSBUILDDISABLENODEREUSE"] = "1";
        environment["TESTINGPLATFORM_TELEMETRY_OPTOUT"] = "1";
        environment["TUNIT_DISABLE_GITHUB_REPORTER"] = "true";
        environment["TUNIT_DISABLE_JUNIT_REPORTER"] = "true";
        environment["TUNIT_DISABLE_LOGO"] = "true";
        environment["TUNIT_DISABLE_ARTIFACT_UPLOAD"] = "true";
        environment["TUNIT_AGGREGATE_REPORTS"] = "off";
        return start;
    }

    internal static void Release(AnonymousPipeServerStream release, RunStore store)
    {
        // --block-fd alone also unblocks on EOF. Without this final mount, /audit cannot exist.
        byte[] mount = Encoding.UTF8.GetBytes($"--ro-bind\0{store.Payload}\0/audit\0");
        if (mount.Length > 4096)
        {
            throw new IOException("Unbounded payload mount.");
        }
        release.Write(mount);
        release.Close();
    }
}
