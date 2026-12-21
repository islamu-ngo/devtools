using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Execution.Policy;

namespace DevTools.Tests.Requests;

[SupportedOSPlatform("linux")]
internal sealed class InspectionExample
{
    private static readonly string _root = Path.GetFullPath("../../../../..", AppContext.BaseDirectory);
    private readonly string _home = Directory.CreateTempSubdirectory("inspection-").FullName;
    private readonly string _policy;

    internal InspectionExample()
    {
        string fixtures = Path.Combine(_root, "tests", "fixtures", "Inspection");
        Checkout = Directory.CreateDirectory(Path.Combine(_home, "sample checkout")).FullName;
        string declarations = Directory.CreateDirectory(Path.Combine(Checkout, ".islamu", "devtools")).FullName;
        Repository = Path.Combine(declarations, "repository.json");
        Requirements = Path.Combine(declarations, "requirements.json");
        File.Copy(Path.Combine(fixtures, "repository.json"), Repository);
        File.Copy(Path.Combine(fixtures, "requirements.json"), Requirements);
        _policy = Directory.CreateDirectory(Path.Combine(_home, ".config", "islamu", "devtools")).FullName;
        File.SetUnixFileMode(_policy, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        JsonObject host = ReadObject(Path.Combine(fixtures, "host.json"));
        host["root"] = Checkout;
        Provision("host.json", host);
    }

    internal string Checkout { get; }
    internal string Repository { get; }
    internal string Requirements { get; }
    internal string Home => _home;
    internal string PolicyDirectory => _policy;

    internal void Approve(params string[] rows)
    {
        var root = RepositoryRoot.Bind(provisionedRoots: [Checkout], invocationDirectory: Checkout);
        JsonObject approval = ReadObject(Path.Combine(AppContext.BaseDirectory, "PolicyCorpus.json"))["approval"]!.AsObject();
        DateTimeOffset now = DateTimeOffset.UtcNow;
        approval["rootIdentity"] = root.Identity.Hex;
        approval["repositoryDigest"] = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Repository)));
        approval["requirementsDigest"] = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Requirements)));
        approval["validFrom"] = now.AddMinutes(-1).UtcDateTime;
        approval["validUntil"] = now.AddMinutes(10).UtcDateTime;
        approval["revocationChecked"] = now.UtcDateTime;
        approval["configurations"] = new JsonArray([.. rows.Select(row => JsonValue.Create(row))]);
        Provision("approval.json", approval);
    }

    internal async Task<JsonElement> JsonAsync(int exit, params string[] arguments)
    {
        string output = await RunAsync(exit, [.. arguments, "--format", "json"]);
        using JsonDocument document = JsonDocument.Parse(output, new JsonDocumentOptions { AllowDuplicateProperties = false });
        JsonElement answer = document.RootElement;
        if (!ResultContract.Accepts(output) || answer.GetProperty("schemaVersion").GetInt32() != 1 ||
            answer.GetProperty("operationsStarted").GetInt32() != 0 ||
            answer.GetProperty("outcome").GetString() != (exit == 0 ? "success" : "refused"))
        {
            throw new InvalidDataException("Unexpected static result or side effect.");
        }
        return answer.Clone();
    }

    internal Task<string> RunAsync(int exit, params string[] arguments) =>
        RunProcessAsync(exit: exit, arguments: arguments, input: null);

    internal Task<string> CompleteAsync(int exit, byte[] input, string shell = "bash", bool machine = false) =>
        RunProcessAsync(exit: exit, input: input, arguments: machine
            ? ["completion", "query", shell, "--format", "json"] : ["completion", "query", shell]);

    private async Task<string> RunProcessAsync(int exit, string[] arguments, byte[]? input)
    {
        string host = Environment.GetEnvironmentVariable("DOTNET_ROOT") ?? throw new InvalidOperationException();
        var start = new ProcessStartInfo(Path.Combine(host, "dotnet"))
        {
            WorkingDirectory = Checkout,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment.Clear();
        start.Environment["HOME"] = _home;
        start.Environment["DOTNET_ROOT"] = host;
        start.Environment["TMPDIR"] = Path.GetTempPath();
        start.Environment["DOTNET_EnableDiagnostics"] = "0";
        start.ArgumentList.Add(Path.Combine(_root, "src", "DevTools.Cli", "bin", "Release",
            new DirectoryInfo(AppContext.BaseDirectory).Name, "DevTools.Cli.dll"));
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start) ?? throw new InvalidOperationException();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            Task<string> output = process.StandardOutput.ReadToEndAsync(limit.Token);
            Task<string> errors = process.StandardError.ReadToEndAsync(limit.Token);
            // Only a completion query receives framed input. Other operations must never prompt.
            if (input is not null)
            {
                await process.StandardInput.BaseStream.WriteAsync(input, limit.Token);
                process.StandardInput.Close();
            }
            await process.WaitForExitAsync(limit.Token);
            string text = await output;
            if (process.ExitCode != exit || (await errors).Length != 0 || text.Contains(_home, StringComparison.Ordinal) ||
                text.Contains('\u001b') || (input is null && text.Length == 0) || Encoding.UTF8.GetByteCount(text) > 262144)
            {
                throw new InvalidDataException($"Invalid static delivery: expected {exit}, received {process.ExitCode}.");
            }
            return text;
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

    internal static JsonObject ReadObject(string path) =>
        JsonNode.Parse(File.ReadAllBytes(path))?.AsObject() ?? throw new InvalidDataException();

    internal void Provision(string name, JsonObject document)
    {
        string path = Path.Combine(_policy, name);
        File.WriteAllText(path, document.ToJsonString());
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}
