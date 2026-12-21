using System.Diagnostics;
using System.Globalization;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Discovery;

/// <summary>Observe descendants independently of the CLI result. Raw traces stay inside the private worker.</summary>
internal static class StaticWitness
{
    internal const string ResponseFile = "request.rsp";
    private const string _calls = "execve,execveat,open,openat,openat2,connect,creat,rename,renameat,renameat2,unlink,unlinkat,mkdir,mkdirat,read,pread64";

    internal static async Task VerifySensorAsync()
    {
        string directory = Directory.CreateTempSubdirectory("effect-control-").FullName;
        File.WriteAllText(Path.Combine(directory, ResponseFile), "list");
        var control = SdkProbe.IsolatedHost(directory);
        control.FileName = "/usr/bin/bash";
        control.ArgumentList.Add("--noprofile");
        control.ArgumentList.Add("--norc");
        control.ArgumentList.Add("-c");
        // Fixed synthetic input only. Inside the network namespace even loopback is unavailable.
        control.ArgumentList.Add("printf x > control.csproj; read -r -n 1 < control.csproj; " +
            "read -r -n 4 < " + ResponseFile + " || exit 91; " +
            "if : <> /dev/tcp/127.0.0.1/9; then exit 90; fi; exec /usr/bin/true");
        SdkObservation observation = await ObserveAsync(control,
            StaticEffects.AdditionalExecutable | StaticEffects.ProjectRead | StaticEffects.Connection |
            StaticEffects.FileMutation | StaticEffects.StandardInput |
            StaticEffects.ResponseFileOpen | StaticEffects.ResponseFileRead);
        observation.RequireSuccess();
    }

    internal static async Task<SdkObservation> ObserveAsync(ProcessStartInfo start, StaticEffects expected = StaticEffects.None,
        string? standardInput = null)
    {
        string trace = Path.Combine(Directory.CreateTempSubdirectory("static-trace-").FullName, "calls");
        string[] command = [start.FileName, .. start.ArgumentList];
        start.FileName = "/usr/bin/strace";
        start.ArgumentList.Clear();
        // -y associates read/pread64 with the actual descriptor path, independently of argv.
        foreach (string token in new string[] { "-f", "-q", "-y", "-e", "trace=" + _calls, "-o", trace, "--" }.Concat(command))
        {
            start.ArgumentList.Add(token);
        }
        SdkObservation receipt = await SdkProbe.ObserveProcessAsync(start, standardInput);
        var file = new FileInfo(trace);
        if (file.LinkTarget is not null || file.Length is <= 0 or > 4 * 1024 * 1024)
        {
            throw new InvalidDataException("Missing or oversized static operation witness.");
        }
        StaticEffects observed = Read(trace, receipt.ExitCode);
        // A successful literal frame result independently proves the child consumed that
        // input. The runtime can duplicate its stdin handle before reading the frame.
        if (standardInput is not null)
        {
            observed &= ~StaticEffects.StandardInput;
        }
        if (observed != expected)
        {
            throw new InvalidDataException($"Static effects: expected {expected}, observed {observed}.");
        }
        return receipt;
    }

    private static StaticEffects Read(string path, int exit)
    {
        string? leader = null;
        bool settled = false;
        StaticEffects effects = StaticEffects.None;
        foreach (string line in File.ReadLines(path))
        {
            int space = line.IndexOf(' ');
            if (space <= 0 || !int.TryParse(line.AsSpan(0, space), NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                throw new InvalidDataException("Unknown trace record.");
            }
            string process = line[..space];
            string call = line[space..].TrimStart();
            if (call.StartsWith("execve(", StringComparison.Ordinal) || call.StartsWith("execveat(", StringComparison.Ordinal))
            {
                if (leader is not null)
                {
                    effects |= StaticEffects.AdditionalExecutable;
                }
                leader ??= process;
            }
            else if (call.StartsWith("connect(", StringComparison.Ordinal))
            {
                effects |= StaticEffects.Connection;
            }
            else if (call.StartsWith("read(", StringComparison.Ordinal) || call.StartsWith("pread64(", StringComparison.Ordinal))
            {
                if (call.StartsWith("read(0,", StringComparison.Ordinal) || call.StartsWith("read(0<", StringComparison.Ordinal))
                {
                    effects |= StaticEffects.StandardInput;
                }
                int separator = call.IndexOf(',');
                if (separator > 0 && call.AsSpan(0, separator).EndsWith("/" + ResponseFile + ">", StringComparison.Ordinal))
                {
                    effects |= StaticEffects.ResponseFileRead;
                }
            }
            else if (call.StartsWith("open", StringComparison.Ordinal))
            {
                if (call.Contains("\"" + ResponseFile + "\"", StringComparison.Ordinal) ||
                    call.Contains("/" + ResponseFile + "\"", StringComparison.Ordinal))
                {
                    effects |= StaticEffects.ResponseFileOpen;
                }
                if (call.Contains(".csproj\"", StringComparison.Ordinal) || call.Contains(".slnx\"", StringComparison.Ordinal))
                {
                    effects |= StaticEffects.ProjectRead;
                }
                if ((call.Contains("O_WRONLY", StringComparison.Ordinal) || call.Contains("O_RDWR", StringComparison.Ordinal) ||
                    call.Contains("O_CREAT", StringComparison.Ordinal) || call.Contains("O_TRUNC", StringComparison.Ordinal)) &&
                    !call.Contains("\"/proc/self/task/", StringComparison.Ordinal))
                {
                    effects |= StaticEffects.FileMutation;
                }
            }
            else if (call.StartsWith("creat(", StringComparison.Ordinal) || call.StartsWith("rename", StringComparison.Ordinal) ||
                call.StartsWith("unlink", StringComparison.Ordinal) || call.StartsWith("mkdir", StringComparison.Ordinal))
            {
                effects |= StaticEffects.FileMutation;
            }
            else if (process == leader && call == FormattableString.Invariant($"+++ exited with {exit} +++"))
            {
                settled = true;
            }
        }
        return settled ? effects : throw new InvalidDataException("Unconfirmed static process exit.");
    }
}
