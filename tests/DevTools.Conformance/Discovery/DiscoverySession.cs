using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Discovery;

/// <summary>Local provisioning belongs to the lab, not to the client or the candidate checkout.</summary>
[SupportedOSPlatform("linux")]
internal sealed class DiscoverySession
{
    private readonly DirectoryInfo _home = Directory.CreateTempSubdirectory("discovery-");
    private readonly string _entry;
    private readonly string _checkout;
    private readonly string _intent;
    private readonly string[] _before;

    internal DiscoverySession(DirectoryInfo fixture, string entry)
    {
        _entry = entry;
        _intent = Path.Combine(fixture.FullName, "intent.json");
        _checkout = _home.CreateSubdirectory("sample root").FullName;
        File.WriteAllText(Path.Combine(_checkout, StaticWitness.ResponseFile), "list");
        string metadata = Directory.CreateDirectory(Path.Combine(_checkout, ".islamu", "devtools")).FullName;
        foreach (string document in new[] { "repository.json", "requirements.json" })
        {
            File.Copy(Path.Combine(fixture.FullName, document), Path.Combine(metadata, document));
        }

        DirectoryInfo policy = _home.CreateSubdirectory(".config/islamu/devtools");
        policy.UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        using JsonDocument template = PackageTrial.ReadDocument(Path.Combine(fixture.FullName, "host.json"));
        var host = JsonNode.Parse(template.RootElement.GetRawText())?.AsObject() ?? throw new InvalidDataException();
        host["root"] = _checkout;
        string file = Path.Combine(policy.FullName, "host.json");
        File.WriteAllText(file, host.ToJsonString());
        File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        _before = Inventory();
    }

    internal (string Project, string Profile) AskCaller()
    {
        using JsonDocument intent = PackageTrial.ReadDocument(_intent);
        return (intent.RootElement.Text("project"), intent.RootElement.Text("profile"));
    }

    internal async Task<SdkObservation> QueryAsync(params string[] args)
    {
        var start = SdkProbe.IsolatedHost(_checkout);
        start.Environment["HOME"] = _home.FullName;
        start.Environment["DOTNET_CLI_HOME"] = _home.FullName;
        start.Environment["DOTNET_EnableDiagnostics"] = "0";
        start.RedirectStandardInput = true;
        start.ArgumentList.Add(_entry);
        foreach (string argument in args)
        {
            start.ArgumentList.Add(argument);
        }
        start.ArgumentList.Add("--format");
        start.ArgumentList.Add("json");
        SdkObservation observation = await StaticWitness.ObserveAsync(start);
        if (!_before.SequenceEqual(Inventory()) || observation.StandardOutput.Contains(_home.FullName, StringComparison.Ordinal))
        {
            throw new InvalidDataException("A static request changed its inputs or disclosed its private root.");
        }
        return observation;
    }

    private string[] Inventory() =>
        [.. _home.EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            .OrderBy(item => item.FullName, StringComparer.Ordinal).Select(item =>
                item is FileInfo file ? file.FullName + ":" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file.FullName)))
                    : item.FullName)];
}
