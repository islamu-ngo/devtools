using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Sdk;
using DevTools.Conformance.Suites;
using DevTools.Conformance.Verification;

namespace DevTools.Conformance.Builds;

[SupportedOSPlatform("linux")]
internal sealed class NativeTrial(BuildFixture fixture, string entry)
{
    internal static async Task VerifyAsync(RepositoryLayout layout, QualificationBaseline baseline, string? slice)
    {
        ProjectContract cli = layout.Projects(baseline).Single(project => project.Role == ProjectRole.Cli);
        BuildProperties built = await BuildEvaluation.ReadAsync(project: cli, baseline: baseline);
        RuntimeTrial.Verify(project: cli, build: built, baseline: baseline);
        if (slice is "interruptions" or "publications")
        {
            bool publications = slice == "publications";
            if (publications)
            {
                await PublicationTrial.VerifyAsync(layout, baseline, built.TargetPath);
            }
            await VerificationTrial.InterruptionsAsync(layout, baseline, built.TargetPath, publications);
            return;
        }
        var comparison = new ComparisonFixture(layout, baseline);
        VerificationFixture.Configure(comparison);
        await comparison.BindAsync();
        var verification = new VerificationTrial(comparison, built.TargetPath);
        if (slice == "verification")
        {
            await verification.ProvisionAsync();
            await verification.VerifySelectionsAsync();
            return;
        }
        await verification.VerifyAdmissionAsync();
        await VerificationLimits.RequireResultLimitAsync(layout, baseline, built.TargetPath);
        await VerificationFixture.RequireEffectBoundaryAsync(new ComparisonFixture(layout, baseline), built.TargetPath);
        await SuiteTrial.VerifyAsync(layout: layout, baseline: baseline, entry: built.TargetPath);
        await ComparisonTrial.VerifyAsync(layout: layout, baseline: baseline, entry: built.TargetPath);
        await VerificationLimits.RequireIntentLimitAsync(layout, baseline, built.TargetPath);
        var fixture = new BuildFixture(layout);
        await fixture.PrepareAsync(baseline.SdkVersion);
        var trial = new NativeTrial(fixture, built.TargetPath);
        BuildEvidence alternate = await trial.RequireBuiltAsync(framework: "alternate", version: "11.0", sdk: baseline.SdkVersion);
        BuildEvidence ten = await trial.RequireBuiltAsync(framework: "net10.0", version: "10.0", sdk: baseline.SdkVersion);
        alternate.RequireRejections(otherFramework: ten);
        ten.RequireRejections(otherFramework: alternate);
        Console.WriteLine("Reconciled both build digests; missing, substituted and crossed claims rejected.");
        await trial.RequireStandaloneSelectionAsync();
        foreach (var (name, value) in new[]
        {
            ("global.json", """{"sdk":{"version":"11.0.100","rollForward":"disable"}}"""),
            ("Directory.Build.props", "<Project />"),
            ("Directory.Packages.props", "<Project />"),
        })
        {
            string path = "Selected/" + name;
            fixture.Write(path, value);
            await trial.InvokeAsync("alternate", exit: 3, starts: 0);
            File.Delete(Path.Combine(fixture.Checkout, path));
        }
        foreach (string name in new[] { "linked.txt", "Support/Support.cs", "Directory.Build.props",
            "Directory.Packages.props", "global.json", "Selected/packages.lock.json" })
        {
            string path = Path.Combine(fixture.Checkout, name);
            byte[] original = File.ReadAllBytes(path);
            File.AppendAllText(path, " ");
            File.SetLastWriteTimeUtc(path, DateTime.UnixEpoch);
            await trial.InvokeAsync("alternate", exit: 3, starts: 0);
            File.WriteAllBytes(path, original);
        }
        fixture.Register(sdk: baseline.SdkVersion, alternateVersion: "10.0");
        await trial.RequireFailureAsync(exit: 8, reason: "invalid-output");
        fixture.SetProject("<PropertyGroup><OutputPath>/tmp/escape/</OutputPath></PropertyGroup>");
        fixture.Register(baseline.SdkVersion);
        await trial.RequireFailureAsync(exit: 8, reason: "invalid-output");
        fixture.SetProject("""
            <ItemGroup><Content Include="../copy.txt" Link="app.testconfig.json" CopyToOutputDirectory="Always" /></ItemGroup>
            """);
        fixture.Register(baseline.SdkVersion);
        await trial.RequireFailureAsync(exit: 8, reason: "invalid-output");
        fixture.SetProject();
        fixture.Write("Selected/Account.cs", "#error private-compiler-marker");
        fixture.Register(baseline.SdkVersion);
        await trial.RequireFailureAsync(exit: 6, reason: "build-failed");
        File.Delete(Path.Combine(fixture.Checkout, "Support", "Support.cs"));
        await trial.InvokeAsync("alternate", exit: 3, starts: 0);
        Console.WriteLine("Configured roots, inner targets, helper bytes, copied content, drift and output refusals verified.");
    }

    private async Task RequireStandaloneSelectionAsync()
    {
        var builds = Directory.EnumerateDirectories(fixture.Store)
            .Select(path => (Path: path, Intent: ComparisonFixture.Read(Path.Combine(path, "intent.json"))))
            .ToDictionary(item => item.Intent["build"]!["framework"]!.ToString(), StringComparer.Ordinal);
        var alternate = builds["alternate"];
        var ten = builds["net10.0"].Intent;
        if (alternate.Intent["selection"]!.ToString() == ten["selection"]!.ToString() ||
            alternate.Intent["configuration"]!.ToString() == ten["configuration"]!.ToString())
        {
            throw new InvalidDataException("Expected independent framework selections.");
        }
        await DiscoveryRecovery.RequireRejectionAsync(alternate.Path, "intent", "standalone selection",
            intent => intent["selection"] = ten["selection"]!.DeepClone(), async () =>
            {
                var refusal = await InvokeAsync("alternate", exit: 8, starts: 0);
                if (refusal.GetProperty("reasons")[0].GetString() != "unresolved")
                {
                    throw new InvalidDataException("Crossed selection did not block store admission.");
                }
            });
    }

    private async Task RequireFailureAsync(int exit, string reason)
    {
        JsonElement answer = await InvokeAsync("alternate", exit: exit, starts: 1);
        if (answer.Text("outcome") != "failed" || answer.GetProperty("reasons")[0].GetString() != reason ||
            answer.TryGetProperty("outputDigest", out _) || answer.GetRawText().Contains("private-compiler-marker", StringComparison.Ordinal))
        {
            throw new InvalidDataException("A failed build disclosed or promoted a native result.");
        }
        string record = Path.Combine(RunDirectory(answer), "receipt.json");
        using JsonDocument receipt = NativeJson.Read(new FileInfo(record));
        if ((receipt.RootElement.GetProperty("exitCode").GetInt32() == 0) != (exit == 8))
        {
            throw new InvalidDataException("Output refusal and SDK failure were conflated.");
        }
    }

    private string RunDirectory(JsonElement answer)
    {
        string key = answer.Text("run");
        if (key.Length != 32 || !key.All(char.IsAsciiHexDigitLower) || key.All(value => value == '0'))
        {
            throw new InvalidDataException("Invalid build run identifier.");
        }
        string path = Path.Combine(fixture.Store, key);
        return new DirectoryInfo(path).LinkTarget is null
            ? path : throw new InvalidDataException("Redirected build run.");
    }

    private async Task<BuildEvidence> RequireBuiltAsync(string framework, string version, Version sdk)
    {
        JsonElement answer = await InvokeAsync(framework, exit: 0, starts: 1);
        answer.RequireKnownSchema();
        if (!answer.GetProperty("complete").GetBoolean() ||
            answer.Text("outcome") != "built" || answer.Text("strength") != "build-only" ||
            answer.Text("project") != "alpha" || answer.Text("solution") != "sample.slnx" ||
            answer.Text("framework") != framework || answer.Text("sdk") != sdk.ToString() ||
            answer.Text("authority") != "local" || answer.Text("settlement") != "settled")
        {
            throw new InvalidDataException("Wrong public build identity.");
        }
        string run = RunDirectory(answer);
        string scratch = Path.Combine(run, "scratch");
        if (new DirectoryInfo(scratch).LinkTarget is not null)
        {
            throw new InvalidDataException("Redirected build scratch directory.");
        }
        using JsonDocument result = NativeJson.Read(new FileInfo(Path.Combine(scratch, "evaluation.json")));
        JsonElement actual = result.RootElement.GetProperty("Properties");
        string target = actual.Text("TargetPath");
        if (actual.Text("TargetFramework") != framework ||
            actual.Text("TargetFrameworkMoniker") != ".NETCoreApp,Version=v" + version ||
            actual.Text("MSBuildProjectFullPath") != "/source/Selected/Shared.csproj" ||
            !target.StartsWith("/tmp/artifacts/bin/", StringComparison.Ordinal) ||
            !actual.Text("IntermediateOutputPath").StartsWith("/tmp/artifacts/obj/", StringComparison.Ordinal))
        {
            throw new InvalidDataException("Incorrect SDK resolution.");
        }
        DirectoryInfo directory = RuntimeDirectory(scratch: scratch, target: target);
        var runtime = new RuntimeDigest(directory);
        string assembly = Path.Combine(directory.FullName, Path.GetFileName(target));
        if (File.ReadAllBytes(assembly).AsSpan().IndexOf("resource-alpha"u8) < 0 ||
            File.ReadAllBytes(Path.Combine(directory.FullName, "Support.dll")).AsSpan().IndexOf("l\0e\0f\0t\0"u8) < 0 ||
            File.ReadAllText(Path.Combine(directory.FullName, "copy.txt")) != "independent-copy" ||
            File.Exists(Path.Combine(run, "payload", "source", "Other", "Shared.csproj")) ||
            File.ReadAllText(Path.Combine(fixture.Checkout, "Selected/bin/Release/net11.0/Shared.dll")) != "stale")
        {
            throw new InvalidDataException("Wrong linked, helper, copied or conventional bytes.");
        }
        BuildEvidence evidence = BuildEvidence.Reconcile(run: run, answer: answer, runtime: runtime);
        Console.WriteLine($"Observed {framework} as {version}, private output, helper and matching build digest.");
        return evidence;
    }

    internal static DirectoryInfo RuntimeDirectory(string scratch, string target)
    {
        if (!target.StartsWith("/tmp/artifacts/bin/", StringComparison.Ordinal))
        {
            throw new InvalidDataException("Unexpected private runtime root.");
        }
        var directory = new DirectoryInfo(scratch);
        foreach (string segment in Path.GetDirectoryName(target["/tmp/".Length..])!.Split('/'))
        {
            if (segment is "" or "." or "..")
            {
                throw new InvalidDataException("Invalid runtime directory.");
            }
            directory = new DirectoryInfo(Path.Combine(directory.FullName, segment));
            if (directory.LinkTarget is not null)
            {
                throw new InvalidDataException("Redirected runtime directory.");
            }
        }
        return directory;
    }

    private async Task<JsonElement> InvokeAsync(string framework, int exit, int starts)
    {
        int before = Directory.EnumerateDirectories(fixture.Store).Count();
        var start = SdkProbe.IsolatedHost(fixture.Checkout);
        start.Environment["HOME"] = fixture.Home;
        start.Environment["DOTNET_CLI_HOME"] = fixture.Home;
        string trace = Path.Combine(fixture.Home, Guid.NewGuid().ToString("N") + ".trace");
        foreach (string arg in new[] { entry, "build", "unit", "--solution", "sample.slnx", "--project", "alpha",
            "--framework", framework, "--format", "json" })
        {
            start.ArgumentList.Add(arg);
        }
        var (result, lines) = await SdkProbe.TraceLaunchesAsync(start, trace);
        using var document = NativeJson.Parse(result.StandardOutput);
        JsonElement reply = document.RootElement;
        int launched = lines.Count(line => line.Contains("execve(\"/runtime/dotnet\", [\"/runtime/dotnet\", \"msbuild\", \"/source/Selected/Shared.csproj\"", StringComparison.Ordinal));
        if (result.ExitCode != exit || result.StandardError.Length != 0 || reply.Text("purpose") != "build" ||
            reply.GetProperty("operationsStarted").GetInt32() != starts || launched != starts ||
            Directory.EnumerateDirectories(fixture.Store).Count() != before + starts ||
            result.StandardOutput.Contains(fixture.Home, StringComparison.Ordinal) ||
            lines.Any(line => line.Contains("/nodemode:8", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidDataException($"Build expected exit {exit}, saw {result.ExitCode}; expected {starts} launches, saw {launched}.");
        }
        return reply.Clone();
    }
}
