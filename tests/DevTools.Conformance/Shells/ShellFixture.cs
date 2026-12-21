using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Discovery;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Shells;

[SupportedOSPlatform("linux")]
internal sealed class ShellFixture
{
    private readonly DirectoryInfo _home = Directory.CreateTempSubdirectory("shells-");
    private readonly PreparedEntry _entry;
    private readonly string _checkout;
    private readonly string _adapters;
    private readonly string _competing;
    internal string Checkout => _checkout;
    internal string Nested { get; }

    internal ShellFixture(RepositoryLayout layout, PreparedEntry entry)
    {
        _entry = entry;
        _adapters = Path.GetFullPath("src/DevTools.Cli/Adapters");
        _checkout = _home.CreateSubdirectory("é sample").FullName;
        Nested = Directory.CreateDirectory(Path.Combine(_checkout, "nested")).FullName;
        File.WriteAllText(Path.Combine(Nested, "dotnet-tools.json"), "{}");
        string source = Path.Combine(layout.Fixtures.FullName, "Inspection");
        JsonObject repository = Load("repository.json");
        JsonObject requirements = Load("requirements.json");
        ShellCorpus.Populate(repository, requirements);
        string directory = Directory.CreateDirectory(Path.Combine(_checkout, ".islamu", "devtools")).FullName;
        Save("repository.json", repository);
        Save("requirements.json", requirements);
        DirectoryInfo policy = _home.CreateSubdirectory(".config/islamu/devtools");
        policy.UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        JsonObject host = Load("host.json");
        host["root"] = _checkout;
        string input = Path.Combine(policy.FullName, "host.json");
        File.WriteAllText(input, host.ToJsonString());
        File.SetUnixFileMode(input, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        string stale = _home.CreateSubdirectory(".dotnet/toolResolverCache").FullName;
        File.WriteAllText(Path.Combine(stale, "islamu"), "private-cache-canary");
        File.WriteAllText(Path.Combine(_checkout, "inte-decoy"), "file fallback");
        File.WriteAllText(Path.Combine(Nested, "inte-decoy"), "file fallback");
        _competing = _home.CreateSubdirectory("competing").FullName;
        string decoy = Path.Combine(_competing, "islamu");
        File.WriteAllText(decoy, "#!/usr/bin/bash\nprintf 'called' > \"$HOME/decoy-started\"\nexit 64\n");
        File.SetUnixFileMode(decoy, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        JsonObject Load(string name) =>
            JsonNode.Parse(File.ReadAllBytes(Path.Combine(source, name)))?.AsObject() ?? throw new InvalidDataException();

        void Save(string name, JsonObject document)
        {
            string path = Path.Combine(directory, name);
            File.WriteAllText(path, document.ToJsonString());
            if (new FileInfo(path).Length > 1_048_576)
            {
                throw new InvalidDataException("Scale fixture exceeds declaration budget.");
            }
        }
    }

    internal async Task<string> ExportAsync(ShellEngine engine)
    {
        var export = SdkProbe.IsolatedHost(_checkout);
        string name = engine.ToString().ToLowerInvariant();
        foreach (string token in new[] { _entry.Entry, "completion", "script", name })
        {
            export.ArgumentList.Add(token);
        }
        SdkObservation result = await SdkProbe.ObserveProcessAsync(export);
        result.RequireSuccess();
        string file = "islamu." + (engine == ShellEngine.Pwsh ? "ps1" : name);
        if (result.StandardError.Length != 0 || File.ReadAllText(Path.Combine(_adapters, file)) != result.StandardOutput)
        {
            throw new InvalidDataException("The adapter differs from its reviewed template.");
        }
        string target = Path.Combine(_home.FullName, file);
        File.WriteAllText(target, result.StandardOutput);
        return target;
    }

    internal async Task CheckQueryAsync(ShellEngine engine)
    {
        ProcessStartInfo query = SdkProbe.IsolatedHost(_checkout);
        query.RedirectStandardInput = true;
        query.Environment["HOME"] = _home.FullName;
        query.Environment["DOTNET_CLI_HOME"] = _home.FullName;
        query.Environment["DOTNET_EnableDiagnostics"] = "0";
        query.ArgumentList.Add(_entry.Entry);
        query.ArgumentList.Add("completion");
        query.ArgumentList.Add("query");
        query.ArgumentList.Add(engine.ToString().ToLowerInvariant());
        const string Frame = "v1 3 2\nverify\nc42\n--provider\npo\n--profile\nintegration\n--project\nm42\n";
        SdkObservation result = await StaticWitness.ObserveAsync(start: query, standardInput: Frame);
        if (result.ExitCode != 0 || result.StandardOutput != "postgresql\n" || result.StandardError.Length != 0)
        {
            throw new InvalidDataException("A traced completion query diverged from the reviewed bounded reply.");
        }
    }

    internal ProcessStartInfo Start(string script, string command)
    {
        var start = SdkProbe.IsolatedHost(_checkout);
        start.FileName = "/usr/bin/script";
        start.RedirectStandardInput = true;
        start.Environment["SHELL"] = "/usr/bin/bash";
        start.Environment["PATH"] = _competing + ":/usr/bin";
        start.Environment["LANG"] = "C.UTF-8";
        start.Environment["TERM"] = "xterm";
        start.Environment["HOME"] = _home.FullName;
        start.Environment["DOTNET_CLI_HOME"] = _home.FullName;
        start.Environment["HISTFILE"] = "/dev/null";
        start.Environment["fish_history"] = "";
        start.Environment["POWERSHELL_TELEMETRY_OPTOUT"] = "1";
        start.Environment["POWERSHELL_UPDATECHECK"] = "Off";
        start.Environment["ISLAMU_DOTNET"] = _entry.Host;
        start.Environment["ISLAMU_DOTNET_SHA256"] = _entry.HostDigest;
        start.Environment["ISLAMU_ENTRY"] = _entry.Entry;
        start.Environment["ISLAMU_ENTRY_SHA256"] = _entry.EntryDigest;
        start.Environment["ADAPTER"] = script;
        // A redirected worker has no terminal dimensions to inherit. PSReadLine cannot
        // render on a zero-column pseudo-terminal.
        foreach (string token in new[] { "-qefc", "/usr/bin/stty rows 40 cols 160 && exec " + command, "/dev/null" })
        {
            start.ArgumentList.Add(token);
        }
        return start;
    }

    internal void RequireIsolation()
    {
        if (File.Exists(Path.Combine(_home.FullName, "decoy-started")) ||
            _home.EnumerateFiles("*history*", SearchOption.AllDirectories).Any(file => file.Length > 0))
        {
            throw new InvalidDataException("A competing tool ran or the terminal retained history.");
        }
    }
}
