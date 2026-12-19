using System.Text.Json;
using System.Xml.Linq;

namespace DevTools.Conformance;

internal static class RepositoryTrial
{
    private const string _project = "tests/DevTools.Conformance/DevTools.Conformance.csproj";
    private const string _endpoint = "OTEL_EXPORTER_OTLP_ENDPOINT";
    private static readonly JsonDocumentOptions _strict = new() { AllowDuplicateProperties = false, MaxDepth = 32 };

    internal static async Task VerifyAsync()
    {
        VerifySdkPolicy();
        VerifyDependencies();
        await VerifyGraphAsync();
        await CompilerTrial.VerifyAsync();
    }

    private static void VerifySdkPolicy()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes("global.json"), _strict);
        JsonElement sdk = document.RootElement.GetProperty("sdk");
        if (sdk.GetProperty("version").GetString() != "11.0.101" ||
            sdk.GetProperty("rollForward").GetString() != "disable" ||
            sdk.GetProperty("allowPrerelease").GetBoolean() ||
            Environment.Version != new Version(11, 0, 1))
        {
            throw new InvalidDataException("Unexpected SDK or runtime selection.");
        }

        var solution = XElement.Load("DevTools.slnx");
        if ((string?)solution.Descendants("Project").Single().Attribute("Path") != _project)
        {
            throw new InvalidDataException("Unexpected solution graph.");
        }
    }

    private static void VerifyDependencies()
    {
        using JsonDocument graph = JsonDocument.Parse(File.ReadAllBytes("tests/DevTools.Conformance/packages.lock.json"), _strict);
        if (!AcceptsLock(graph.RootElement) || Packages(graph.RootElement).EnumerateObject().Any())
        {
            throw new InvalidDataException("The standalone bootstrap requires an empty net11.0 lock.");
        }

        using JsonDocument assets = JsonDocument.Parse(File.ReadAllBytes("tests/DevTools.Conformance/obj/project.assets.json"), _strict);
        if (assets.RootElement.GetProperty("targets").GetProperty("net11.0").EnumerateObject().Any() ||
            assets.RootElement.GetProperty("libraries").EnumerateObject().Any())
        {
            throw new InvalidDataException("Unexpected resolved bootstrap dependency.");
        }

        foreach (string package in new[]
        {
            "Microsoft.Testing.Extensions.CodeCoverage", "Microsoft.Testing.Extensions.Retry",
            "Microsoft.Testing.Extensions.Telemetry", "Microsoft.ApplicationInsights", "JsonSchema.Net",
        })
        {
            string fixture = $$$"""
                { "version": 2, "dependencies": { "net11.0": {
                  "{{{package}}}": { "type": "Transitive", "resolved": "1.0.0" }
                } } }
                """;
            using JsonDocument synthetic = JsonDocument.Parse(fixture, _strict);
            if (AcceptsLock(synthetic.RootElement))
            {
                throw new InvalidDataException($"Blocked dependency accepted: {package}");
            }
        }

        Console.WriteLine("Verified empty package closure and five blocked transitive controls.");
    }

    private static JsonElement Packages(JsonElement root) =>
        root.GetProperty("dependencies").GetProperty("net11.0");

    private static bool AcceptsLock(JsonElement root)
    {
        if (root.GetProperty("version").GetInt32() != 2 ||
            root.GetProperty("dependencies").EnumerateObject().Count() != 1)
        {
            return false;
        }

        foreach (JsonProperty package in Packages(root).EnumerateObject())
        {
            if (package.Name.ToUpperInvariant() is "MICROSOFT.TESTING.EXTENSIONS.CODECOVERAGE" or
                "MICROSOFT.TESTING.EXTENSIONS.RETRY" or "MICROSOFT.TESTING.EXTENSIONS.TELEMETRY" or
                "MICROSOFT.APPLICATIONINSIGHTS" or "JSONSCHEMA.NET" or "TUNIT")
            {
                return false;
            }
        }

        return true;
    }

    internal static bool AcceptsImport(string root, string path) =>
        path == Path.Combine(root, "Directory.Build.props");

    private static async Task VerifyGraphAsync()
    {
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["NETCoreSdkVersion"] = "11.0.101", ["TargetFramework"] = "net11.0", ["LangVersion"] = "15",
            ["AssemblyName"] = "DevTools.Conformance", ["IsPackable"] = "false",
            ["Nullable"] = "enable", ["Deterministic"] = "true", ["TreatWarningsAsErrors"] = "true",
            ["EnforceCodeStyleInBuild"] = "true", ["AnalysisLevel"] = "latest-recommended",
            ["EnableNETAnalyzers"] = "true", ["ContinuousIntegrationBuild"] = "true",
            ["ManagePackageVersionsCentrally"] = "true", ["CentralPackageTransitivePinningEnabled"] = "true",
            ["CentralPackageVersionOverrideEnabled"] = "false", ["RestorePackagesWithLockFile"] = "true",
            ["RestoreLockedMode"] = "true", ["NuGetAudit"] = "true", ["NuGetAuditLevel"] = "low",
            ["NuGetAuditMode"] = "all", ["BuildInParallel"] = "false", ["UseSharedCompilation"] = "false",
            ["DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER"] = "1", ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0",
            ["MSBUILDDISABLENODEREUSE"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", [_endpoint] = "",
        };
        string? previous = Environment.GetEnvironmentVariable(_endpoint);
        string evaluation;
        try
        {
            Environment.SetEnvironmentVariable(_endpoint, "https://canary.invalid");
            evaluation = await SdkProbe.RunAsync(".",
                ["msbuild", _project, "-nologo", "-m:1", "-nr:false", "-p:Configuration=Release",
                 $"-getProperty:DirectoryBuildPropsPath,{string.Join(',', expected.Keys)}",
                 "-getItem:ProjectReference,PackageReference,Compile,Reference"]);
        }
        finally
        {
            Environment.SetEnvironmentVariable(_endpoint, previous);
        }

        using JsonDocument document = JsonDocument.Parse(evaluation, _strict);
        JsonElement properties = document.RootElement.GetProperty("Properties");
        foreach (var (name, value) in expected)
        {
            if (!string.Equals(properties.GetProperty(name).GetString(), value, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Unexpected evaluated property: {name}.");
            }
        }

        string root = Directory.GetCurrentDirectory();
        JsonElement items = document.RootElement.GetProperty("Items");
        if (!AcceptsImport(root, properties.GetProperty("DirectoryBuildPropsPath").GetString() ?? "") ||
            items.GetProperty("ProjectReference").GetArrayLength() != 0 ||
            items.GetProperty("PackageReference").GetArrayLength() != 0 ||
            items.GetProperty("Reference").GetArrayLength() != 0)
        {
            throw new InvalidDataException("Unexpected import or dependency in the independent harness.");
        }

        string directory = Path.GetFullPath("tests/DevTools.Conformance");
        foreach (JsonElement source in items.GetProperty("Compile").EnumerateArray())
        {
            string path = source.GetProperty("FullPath").GetString() ?? "";
            if (Path.GetDirectoryName(path) != directory || new FileInfo(path).LinkTarget is not null)
            {
                throw new InvalidDataException("The independent harness must not import linked source.");
            }
        }

        Console.WriteLine("Verified evaluated Release graph, SDK policy and telemetry isolation.");
    }
}
