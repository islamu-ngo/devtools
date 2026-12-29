using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Membership;

[SupportedOSPlatform("linux")]
internal sealed class ComparisonFixture
{
    private static readonly string[] _shared = ["global.json", "Directory.Build.props", "Directory.Packages.props", "NuGet.Config"];
    private const string _project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup><OutputType>Exe</OutputType></PropertyGroup>
          <ItemGroup>
            <PackageReference Include="TUnit.Engine"/>
            <PackageReference Include="TUnit.Assertions"/>
          </ItemGroup>
        </Project>
        """;
    private readonly DirectoryInfo _home = Directory.CreateTempSubdirectory("membership-");
    private readonly JsonObject _host;
    private readonly JsonObject _approval;
    private readonly JsonObject _repository;
    private readonly JsonObject _requirements;
    private readonly JsonObject _comparison;
    private readonly string _metadata;
    private readonly string _lock;

    internal ComparisonFixture(RepositoryLayout layout, QualificationBaseline baseline, bool includeBeta = true)
    {
        Checkout = _home.CreateSubdirectory("checkout").FullName;
        Store = _home.CreateSubdirectory("runs").FullName;
        Policy = _home.CreateSubdirectory(".config/islamu/devtools").FullName;
        File.SetUnixFileMode(Policy, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        _metadata = Directory.CreateDirectory(Path.Combine(Checkout, ".islamu", "devtools")).FullName;
        string templates = Path.Combine(layout.Fixtures.FullName, "Inspection");
        _host = Read(Path.Combine(templates, "host.json"));
        _approval = Read(Path.Combine(layout.Tests.FullName, "DevTools.Tests", "PolicyCorpus.json"))["approval"]!.AsObject();
        _repository = Read(Path.Combine(templates, "repository.json"));
        _requirements = Read(Path.Combine(templates, "requirements.json"));
        _lock = Path.Combine(layout.Fixtures.FullName, "DevTools.Beta", "packages.lock.json");
        _comparison = new JsonObject { ["domain"] = "modules", ["initial"] = true, ["packages"] = Packages(baseline) };
        _host["root"] = Checkout;
        _host["executionHost"] = new JsonObject
        {
            ["store"] = Store, ["bubblewrapSha256"] = Digest("/usr/bin/bwrap"),
            ["delegatedCgroup"] = false, ["checks"] = new JsonArray(), ["builds"] = new JsonArray(),
            ["comparison"] = _comparison,
        };
        _host["permissions"] = new JsonArray();
        _approval["configurations"] = new JsonArray();
        foreach (string name in _shared[..^1])
        {
            File.Copy(Path.Combine(layout.Root.FullName, name), Path.Combine(Checkout, name));
        }
        Write("NuGet.Config", "<configuration><packageSources><clear/></packageSources></configuration>");
        _repository["inputs"] = new JsonArray([.. _shared.Select(name => JsonValue.Create(name))]);
        _repository["resources"] = new JsonArray();
        _repository["configurations"] = new JsonArray();
        _requirements["scenarios"] = new JsonArray();
        _requirements["claims"] = new JsonArray();
        AddResource("profile", "unit");
        AddResource("framework", baseline.TargetFramework);
        string helper = "modules/support/Tool.csproj";
        Write(helper, """<Project Sdk="Microsoft.NET.Sdk"><Target Name="No" BeforeTargets="Build"><Error Text="Helper selected"/></Target></Project>""");
        AddResource("project", "support", helper, "helper");
        _repository["inputs"]!.AsArray().Add(helper);
        AddOwner("alpha", baseline);
        if (includeBeta)
        {
            AddOwner("beta", baseline);
        }
    }

    internal string Home => _home.FullName;
    internal string Checkout { get; }
    internal string Store { get; }
    internal string Policy { get; }
    internal string Candidate => Path.Combine(_metadata, "membership.json");
    internal string Reference => Path.Combine(Policy, "membership.json");
    internal JsonObject Repository => _repository;
    internal JsonObject Requirements => _requirements;
    internal JsonObject Host => _host;
    internal JsonObject Approval => _approval;

    internal async Task BindAsync()
    {
        var stat = SdkProbe.IsolatedHost(Checkout);
        stat.FileName = "/usr/bin/stat";
        foreach (string token in new[] { "-c", "%Hd:%Ld|%i", "." })
        {
            stat.ArgumentList.Add(token);
        }
        string identity = (await SdkProbe.ObserveProcessAsync(stat)).RequireSuccess();
        _approval["rootIdentity"] = Hash(Encoding.UTF8.GetBytes($"linux-root-v1|{identity}|{Checkout}"));
        Provision();
    }

    internal void Provision()
    {
        string repository = Path.Combine(_metadata, "repository.json");
        string requirements = Path.Combine(_metadata, "requirements.json");
        File.WriteAllText(repository, _repository.ToJsonString());
        File.WriteAllText(requirements, _requirements.ToJsonString());
        _approval["repositoryDigest"] = Digest(repository);
        _approval["requirementsDigest"] = Digest(requirements);
        DateTime now = DateTime.UtcNow;
        _approval["validFrom"] = now.AddMinutes(-1);
        _approval["revocationChecked"] = now;
        _approval["validUntil"] = now.AddMinutes(10);
        if (File.Exists(Reference))
        {
            _comparison["initial"] = false;
            _approval["membershipDigest"] = Digest(Reference);
        }
        Private("host.json", _host.ToJsonString());
        Private("approval.json", _approval.ToJsonString());
    }

    internal void Private(string name, string content)
    {
        string path = Path.Combine(Policy, name);
        File.WriteAllText(path, content);
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    internal void Write(string name, string content)
    {
        string path = Path.Combine(Checkout, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    internal static string Digest(string path) => Hash(File.ReadAllBytes(path));
    internal static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    internal static JsonObject Read(string path) => JsonNode.Parse(File.ReadAllBytes(path))!.AsObject();

    // Independent wire vector for the fixture's single-project build, without a solution or runtime.
    internal static string BuildReference(JsonObject intent, string configuration, string project, string profile, string framework)
    {
        string vector = $"selection-v1\nrepository|sample\ndeclarations|{intent["declarations"]}\npolicy|{intent["policy"]}\n" +
            $"intent|build|verified|{profile}|{configuration}\n" +
            $"row|{configuration}|build|{profile}||{project}|{profile}|{framework}|||0\neffect|build\n";
        return "v1:" + Hash(Encoding.UTF8.GetBytes(vector));
    }

    private JsonObject Packages(QualificationBaseline baseline)
    {
        string cache = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        var pins = new JsonObject();
        var directory = Directory.CreateDirectory(Path.Combine(Policy, "packages"));
        directory.UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        foreach (var (id, version) in baseline.FixturePackages)
        {
            string package = id.ToLowerInvariant();
            string name = $"{package}.{version}.nupkg";
            string path = Path.Combine(directory.FullName, name);
            File.Copy(Path.Combine(cache, package, version.ToString(), name), path);
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            pins[name] = Digest(path);
        }
        return pins;
    }

    private void AddResource(string kind, string id, string? locator = null, string? role = null)
    {
        var resource = new JsonObject
        {
            ["id"] = id, ["kind"] = kind, ["owner"] = "team", ["display"] = id, ["description"] = id,
        };
        if (locator is not null)
        {
            resource["locator"] = locator;
            resource["role"] = role;
        }
        _repository["resources"]!.AsArray().Add(resource);
    }

    private void AddOwner(string name, QualificationBaseline baseline)
    {
        string project = $"modules/{name}/{name}.csproj";
        string source = $"modules/{name}/Access.cs";
        string lockFile = $"modules/{name}/packages.lock.json";
        string claim = name + ".login";
        string scenario = name + ".accept";
        Write(project, _project);
        File.Copy(_lock, Path.Combine(Checkout, lockFile));
        Write(source, $$"""
            using TUnit.Core;
            namespace Synthetic;
            public sealed class Access
            {
                [Test, Property("case.claim", "{{claim}}"), Property("case.scenario", "{{scenario}}"), Property("case.occurrence", "valid")]
                public void Allowed() => File.WriteAllText("/tmp/body", "entered");
            }
            """);
        AddResource("project", name, project, "test-module");
        string[] paths = [project, source, lockFile];
        foreach (string path in paths)
        {
            _repository["inputs"]!.AsArray().Add(path);
        }
        var inputs = new JsonObject();
        foreach (string path in _shared.Concat(paths))
        {
            inputs[path] = Digest(Path.Combine(Checkout, path));
        }
        string build = name + "-build";
        _host["executionHost"]!["builds"]!.AsArray().Add(new JsonObject
        {
            ["configuration"] = build, ["sdkVersion"] = baseline.SdkVersion.ToString(), ["inputs"] = inputs,
            ["frameworkMoniker"] = ".NETCoreApp,Version=v11.0", ["outputType"] = "Exe",
        });
        foreach (string operation in new[] { "build", "verify" })
        {
            string configuration = name + "-" + operation;
            var effects = new JsonArray("build", "discover");
            if (operation == "verify")
            {
                effects.Add("assert");
            }
            _repository["configurations"]!.AsArray().Add(new JsonObject
            {
                ["id"] = configuration, ["operation"] = operation, ["project"] = name,
                ["profile"] = "unit", ["framework"] = baseline.TargetFramework, ["effects"] = effects,
            });
            _host["permissions"]!.AsArray().Add(new JsonObject
            {
                ["configuration"] = configuration, ["effects"] = effects.DeepClone(),
            });
            _approval["configurations"]!.AsArray().Add(configuration);
        }
        _requirements["scenarios"]!.AsArray().Add(JsonNode.Parse($$"""
            {"id":"{{scenario}}","display":"Success","description":"Permit","owner":"team","outcome":"positive"}
            """));
        _requirements["claims"]!.AsArray().Add(JsonNode.Parse($$"""
            {"kind":"capability","id":"{{claim}}","display":"Login","description":"Login","owner":"team","omissions":[],
             "alternatives":[{"configuration":"{{name}}-verify","prerequisites":[],"members":[],
             "obligations":[{"scenario":"{{scenario}}","module":"{{name}}","occurrence":"valid"}]}]}
            """));
    }
}
