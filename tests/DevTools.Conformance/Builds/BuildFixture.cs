using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Builds;

/// <summary>Independent synthetic checkout and external authority. No reference to the product.</summary>
[SupportedOSPlatform("linux")]
internal sealed class BuildFixture
{
    private const string _project = "Selected/Shared.csproj";
    private static readonly string[] _inputs =
    [
        "global.json", "Directory.Build.props", "Directory.Packages.props", "NuGet.Config", "Sample.slnx",
        _project, "Selected/Account.cs", "Selected/packages.lock.json", "linked.txt", "copy.txt",
        "Support/Support.csproj", "Support/Support.cs", "Support/packages.lock.json",
    ];
    private readonly DirectoryInfo _home = Directory.CreateTempSubdirectory("build-trial-");
    private readonly DirectoryInfo _policy;
    private readonly string _templates;
    private readonly string _approval;

    internal BuildFixture(RepositoryLayout layout)
    {
        Checkout = _home.CreateSubdirectory("sample root").FullName;
        Store = _home.CreateSubdirectory("runs").FullName;
        _policy = _home.CreateSubdirectory(".config/islamu/devtools");
        _policy.UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        _templates = Path.Combine(layout.Fixtures.FullName, "Inspection");
        _approval = Path.Combine(layout.Tests.FullName, "DevTools.Tests", "PolicyCorpus.json");
        File.Copy(Path.Combine(layout.Root.FullName, "global.json"), Path.Combine(Checkout, "global.json"));
        Write("NuGet.Config", "<configuration><packageSources><clear /></packageSources></configuration>");
        Write("Directory.Packages.props", "<Project><PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally></PropertyGroup></Project>");
        Write("Directory.Build.props", """
            <Project>
              <PropertyGroup>
                <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
                <UseSharedCompilation>false</UseSharedCompilation>
                <BuildInParallel>false</BuildInParallel>
                <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
              </PropertyGroup>
              <PropertyGroup Condition="'$(TargetFramework)' == 'alternate'">
                <TargetFrameworkIdentifier>.NETCoreApp</TargetFrameworkIdentifier>
                <TargetFrameworkVersion>v11.0</TargetFrameworkVersion>
              </PropertyGroup>
            </Project>
            """);
        Write("Sample.slnx", """<Solution><Project Path="Selected/Shared.csproj"/><Project Path="Other/Shared.csproj"/></Solution>""");
        Write("Other/Shared.csproj", """
            <Project Sdk="Microsoft.NET.Sdk"><Target Name="Unexpected" BeforeTargets="Build">
            <Error Text="Unselected sibling built." /></Target></Project>
            """);
        Write("Selected/bin/Release/net11.0/Shared.dll", "stale");
        Write("Selected/Account.cs", """public static class Account { public static string Label => Support.Name; }""");
        Write("Support/Support.cs", """public static class Support { public const string Name = "left"; }""");
        Write("Support/Support.csproj", """
            <Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFrameworks>net10.0;net11.0</TargetFrameworks></PropertyGroup></Project>
            """);
        Write("linked.txt", "resource-alpha");
        Write("copy.txt", "independent-copy");
        SetProject();
    }

    internal string Checkout { get; }
    internal string Store { get; }
    internal string Home => _home.FullName;

    internal void Write(string path, string content)
    {
        string target = Path.Combine(Checkout, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, content);
    }

    internal void SetProject(string additional = "") => Write(_project, $$"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup><TargetFrameworks>net10.0;alternate</TargetFrameworks></PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="../Support/Support.csproj" />
            <EmbeddedResource Include="../linked.txt" Link="linked.txt" />
            <None Include="../copy.txt" Link="copy.txt" CopyToOutputDirectory="PreserveNewest" />
          </ItemGroup>
          {{additional}}
        </Project>
        """);

    internal async Task PrepareAsync(Version sdk)
    {
        var start = SdkProbe.IsolatedHost(Checkout);
        foreach (string token in new[] { "msbuild", _project, "-nologo", "-m:1", "-nr:false", "-target:Restore",
            "-p:RestoreConfigFile=" + Path.Combine(Checkout, "NuGet.Config"), "-p:UseArtifactsOutput=true",
            "-p:ArtifactsPath=" + Path.Combine(Home, "prepare") })
        {
            start.ArgumentList.Add(token);
        }
        (await SdkProbe.ObserveProcessAsync(start)).RequireSuccess();
        JsonObject repository = Read(Path.Combine(_templates, "repository.json"));
        JsonArray resources = repository["resources"]!.AsArray();
        resources.Single(item => item!["id"]!.ToString() == "alpha")!["locator"] = _project;
        resources.Single(item => item!["id"]!.ToString() == "beta")!["locator"] = "Other/Shared.csproj";
        resources.Add(JsonNode.Parse("""
            {"kind":"project","id":"support","role":"helper","locator":"Support/Support.csproj",
             "display":"Support","description":"Private helper","owner":"engineering"}
            """));
        resources.Add(JsonNode.Parse("""
            {"kind":"framework","id":"alternate","display":"Alias","description":"Inner build","owner":"engineering"}
            """));
        repository["inputs"] = new JsonArray([.. _inputs.Append("Other/Shared.csproj").Select(item => JsonValue.Create(item))]);
        var rows = repository["configurations"]!.AsArray();
        var build = rows.Single(item => item!["id"]!.ToString() == "build-unit")!;
        build["solution"] = "sample.slnx";
        build["framework"] = "alternate";
        JsonNode ten = build.DeepClone();
        ten["id"] = "build-ten";
        ten["framework"] = "net10.0";
        rows.Add(ten);
        const string Metadata = ".islamu/devtools/";
        Write(Metadata + "repository.json", repository.ToJsonString());
        Write(Metadata + "requirements.json", File.ReadAllText(Path.Combine(_templates, "requirements.json")));
        var stat = SdkProbe.IsolatedHost(Checkout);
        stat.FileName = "/usr/bin/stat";
        stat.ArgumentList.Add("-c");
        stat.ArgumentList.Add("%Hd:%Ld|%i");
        stat.ArgumentList.Add(".");
        string identity = (await SdkProbe.ObserveProcessAsync(stat)).RequireSuccess();
        JsonObject approval = Read(_approval)["approval"]!.AsObject();
        approval["rootIdentity"] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"linux-root-v1|{identity}|{Checkout}")));
        approval["repositoryDigest"] = Digest(Path.Combine(Checkout, Metadata + "repository.json"));
        approval["requirementsDigest"] = Digest(Path.Combine(Checkout, Metadata + "requirements.json"));
        approval["configurations"] = new JsonArray("build-unit", "build-ten");
        DateTime now = DateTime.UtcNow;
        approval["validFrom"] = now.AddMinutes(-1);
        approval["revocationChecked"] = now;
        approval["validUntil"] = now.AddMinutes(10);
        Provision("approval.json", approval);
        Register(sdk);
    }

    internal void Register(Version sdk, string alternateVersion = "11.0")
    {
        JsonObject host = Read(Path.Combine(_templates, "host.json"));
        host["root"] = Checkout;
        var builds = new JsonArray();
        foreach (var (key, version) in new[] { ("build-unit", alternateVersion), ("build-ten", "10.0") })
        {
            host["permissions"]!.AsArray().Add(new JsonObject
            {
                ["configuration"] = key, ["effects"] = new JsonArray("build"),
            });
            var inputs = new JsonObject();
            foreach (string name in _inputs)
            {
                inputs[name] = Digest(Path.Combine(Checkout, name));
            }
            builds.Add(new JsonObject
            {
                ["configuration"] = key, ["sdkVersion"] = sdk.ToString(), ["inputs"] = inputs,
                ["frameworkMoniker"] = ".NETCoreApp,Version=v" + version, ["outputType"] = "Library",
            });
        }
        host["executionHost"] = new JsonObject
        {
            ["store"] = Store, ["bubblewrapSha256"] = Digest("/usr/bin/bwrap"),
            ["delegatedCgroup"] = false, ["checks"] = new JsonArray(), ["builds"] = builds,
        };
        Provision("host.json", host);
    }

    private void Provision(string name, JsonObject record)
    {
        string file = Path.Combine(_policy.FullName, name);
        File.WriteAllText(file, record.ToJsonString());
        File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    private static JsonObject Read(string path) =>
        JsonNode.Parse(File.ReadAllBytes(path))?.AsObject() ?? throw new InvalidDataException();

    private static string Digest(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}
