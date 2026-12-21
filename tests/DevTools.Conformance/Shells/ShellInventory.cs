using System.Collections.Immutable;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Shells;

internal static class ShellInventory
{
    internal static void Validate(ImmutableDictionary<ShellEngine, Version> versions)
    {
        if (!Complete(versions) || versions.Keys.Any(engine => Complete(versions.Remove(engine))))
        {
            throw new InvalidDataException("A mandatory shell identity is absent or not enforced.");
        }
    }

    private static bool Complete(ImmutableDictionary<ShellEngine, Version> versions) =>
        versions.Count == Enum.GetValues<ShellEngine>().Length &&
        Enum.GetValues<ShellEngine>().All(engine => versions.TryGetValue(engine, out var pin) && pin is { Major: > 0, Build: >= 0 });

    internal static async Task VerifyAsync(ShellEngine engine, Version expected)
    {
        var start = SdkProbe.IsolatedHost(Path.GetTempPath());
        start.FileName = "/usr/bin/" + engine.ToString().ToLowerInvariant();
        start.Environment["LANG"] = "C.UTF-8";
        start.Environment["POWERSHELL_TELEMETRY_OPTOUT"] = "1";
        start.Environment["POWERSHELL_UPDATECHECK"] = "Off";
        start.ArgumentList.Add("--version");
        SdkObservation result = await SdkProbe.ObserveProcessAsync(start);
        string line = result.RequireSuccess().Split('\n')[0];
        string prefix = engine switch
        {
            ShellEngine.Bash => "GNU bash, version ",
            ShellEngine.Zsh => "zsh ",
            ShellEngine.Fish => "fish, version ",
            ShellEngine.Pwsh => "PowerShell ",
            _ => throw new InvalidDataException("Unknown shell."),
        };
        if (result.StandardError.Length != 0 || !line.StartsWith(prefix, StringComparison.Ordinal) ||
            !Version.TryParse(line[prefix.Length..].Split(' ', '(')[0], out var actual) || actual != expected)
        {
            throw new InvalidDataException($"Unexpected {engine} version. Required: {expected}.");
        }
        Console.WriteLine($"Verified {engine} {actual}.");
    }
}
