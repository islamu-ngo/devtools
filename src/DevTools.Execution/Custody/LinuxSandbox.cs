using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using DevTools.Execution.Builds;
using DevTools.Execution.Evidence;
using DevTools.Core.Identity;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Custody;

/// <summary>Only mount captured inputs after launch binding. Never expose the checkout or policy.</summary>
[SupportedOSPlatform("linux")]
internal sealed class LinuxSandbox(ExecutionHost host, SdkBuild? build, NativeDiscovery? discovery, NativeSuite? suite)
{
    private const string _launcher = "/usr/bin/bwrap";
    internal bool IsDiscovery => discovery is not null && suite is null;
    internal bool IsAudit => build is null;

    internal static byte[] WorkerAccount() => Encoding.UTF8.GetBytes(FormattableString.Invariant(
        $"worker:x:{LinuxPolicyNative.EffectiveUser()}:{LinuxNativeMethods.EffectiveGroup()}::/tmp:/bin/false\n"));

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
            "--disable-userns", "--die-with-parent", "--new-session",
            "--ro-bind", "/usr", "/usr", "--ro-bind", "/lib", "/lib", "--ro-bind", "/lib64", "/lib64",
            "--dev", "/dev", "--proc", "/proc", "--bind", store.Scratch, "/tmp",
        })
        {
            start.ArgumentList.Add(token);
        }
        if (build is null)
        {
            start.ArgumentList.Add("--as-pid-1");
        }
        else
        {
            // MSBuild spawns compilers and needs a separate namespace init. NuGet also
            // needs a resolvable local account, never the host's real account database.
            DurableFiles.Publish(store.Payload, ".worker-passwd", WorkerAccount());
            start.ArgumentList.Add("--ro-bind");
            start.ArgumentList.Add(Path.Combine(store.Payload, ".worker-passwd"));
            start.ArgumentList.Add("/etc/passwd");
        }
        string[] mounts = build is null
            ? ["--ro-bind", Path.Combine(root, "dotnet"), "/runtime/dotnet",
               "--ro-bind", Path.Combine(root, "host"), "/runtime/host",
               "--ro-bind", runtime.FullName, "/runtime/shared/Microsoft.NETCore.App/" + runtime.Name]
            : ["--ro-bind", root, "/runtime"];
        foreach (string token in mounts)
        {
            start.ArgumentList.Add(token);
        }
        foreach (string token in new[] { "--args", release.GetClientHandleAsString(), "--remount-ro", "/",
            "--chdir", PayloadMount, "--", "/runtime/dotnet" })
        {
            start.ArgumentList.Add(token);
        }
        foreach (string token in suite?.Arguments() ?? discovery?.Arguments() ?? build?.Arguments() ?? ["/audit/checker.dll", "audit-v1"])
        {
            start.ArgumentList.Add(token);
        }
        var environment = start.Environment;
        environment["HOME"] = "/tmp";
        environment["TMPDIR"] = "/tmp";
        environment["LANG"] = "C.UTF-8";
        environment["DOTNET_ROOT"] = "/runtime";
        environment["DOTNET_CLI_HOME"] = "/tmp";
        environment["DOTNET_NOLOGO"] = "1";
        environment["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false";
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

    private string PayloadMount => discovery is not null ? "/module" : build is null ? "/audit" : SdkBuild.Source;

    internal void Release(AnonymousPipeServerStream release, RunStore store)
    {
        // --block-fd alone also unblocks on EOF. Without this mount even chdir must fail.
        string payload = discovery?.Directory ?? (build is null ? store.Payload : Path.Combine(store.Payload, "source"));
        string settings = discovery is null ? "" : $"--ro-bind\0{store.Payload}/isolated.json\0/settings/isolated.json\0";
        byte[] mount = Encoding.UTF8.GetBytes($"{settings}--ro-bind\0{payload}\0{PayloadMount}\0");
        if (mount.Length > 4096)
        {
            throw new IOException("Unbounded payload mount.");
        }
        release.Write(mount);
        release.Close();
    }
}
