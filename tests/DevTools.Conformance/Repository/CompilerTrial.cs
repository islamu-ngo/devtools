using System.Text.Json.Nodes;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Repository;

internal static class CompilerTrial
{
    internal static async Task VerifyAsync(string targetFramework)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("devtools-compiler-");
        DirectoryInfo directory = root.CreateSubdirectory(Path.Combine("src", "DevTools.Probe"));
        foreach (string file in new[] { ".editorconfig", RepositoryLayout.BuildDefaults, "Directory.Packages.props", RepositoryLayout.SdkPin })
        {
            File.Copy(sourceFileName: file, destFileName: Path.Combine(root.FullName, file));
        }

        var project = new FileInfo(Path.Combine(directory.FullName, "DevTools.Probe.csproj"));
        File.WriteAllText(path: project.FullName, contents: """<Project Sdk="Microsoft.NET.Sdk" />""");
        File.WriteAllText(path: Path.Combine(root.FullName, "NuGet.Config"),
            contents: "<configuration><packageSources><clear /></packageSources></configuration>");

        SdkObservation restore = await Sdk.SdkProbe.ObserveAsync(command: SdkCommand.CreateFixtureLock(project));
        restore.RequireSuccess();
        await VerifyDiagnosticsAsync(project: project, source: Path.Combine(directory.FullName, "Example.cs"));
        await VerifyLockAsync(project: project, directory: directory, targetFramework: targetFramework);
        await VerifyShadowImportAsync(project: project, directory: directory, root: root);
        VerifySourceBoundary(root: root, directory: directory);
    }

    private static void VerifySourceBoundary(DirectoryInfo root, DirectoryInfo directory)
    {
        string outside = Path.Combine(root.FullName, "External.cs");
        File.WriteAllText(path: outside, contents: "namespace DevTools.External;");
        string link = Path.Combine(directory.FullName, "Alias.cs");
        File.CreateSymbolicLink(path: link, pathToTarget: outside);
        if (BuildEvaluation.IsLocalSource(directory: directory, path: outside) ||
            BuildEvaluation.IsLocalSource(directory: directory, path: link))
        {
            throw new InvalidDataException("Linked or external source entered the independent laboratory.");
        }

        Console.WriteLine("Rejected external and linked source.");
    }

    private static async Task VerifyDiagnosticsAsync(FileInfo project, string source)
    {
        SdkCommand build = SdkCommand.BuildRelease(project);
        File.WriteAllText(path: source, contents: "namespace DevTools.Probe; public static class Example { public static int Read() => 42; }");
        SdkObservation synchronous = await Sdk.SdkProbe.ObserveAsync(command: build);
        synchronous.RequireSuccess();
        const string Correct = """
            using System.Threading.Tasks;
            namespace DevTools.Probe;
            public static class Example
            {
                public static async Task ReadAsync() => await Task.Yield();
            }
            """;
        File.WriteAllText(path: source, contents: Correct);
        SdkObservation asynchronous = await Sdk.SdkProbe.ObserveAsync(command: build);
        asynchronous.RequireSuccess();
        Console.WriteLine("Synchronous and correctly named async controls compiled.");
        File.WriteAllText(path: source, contents: Correct.Replace(oldValue: "ReadAsync", newValue: "Read", comparisonType: StringComparison.Ordinal));
        SdkObservation misnamed = await Sdk.SdkProbe.ObserveAsync(command: build);
        misnamed.RequireRejection(diagnostic: SdkDiagnostic.IDE1006);
        File.WriteAllText(path: source, contents: "namespace DevTools.Probe; internal class Example { }");
        SdkObservation unsealed = await Sdk.SdkProbe.ObserveAsync(command: build);
        unsealed.RequireRejection(diagnostic: SdkDiagnostic.CA1852);
    }

    private static async Task VerifyLockAsync(FileInfo project, DirectoryInfo directory, string targetFramework)
    {
        string path = Path.Combine(directory.FullName, RepositoryLayout.LockFile);
        JsonNode? graph = JsonNode.Parse(File.ReadAllBytes(path));
        if (graph?["dependencies"] is not JsonObject dependencies || !dependencies.Remove(targetFramework, out JsonNode? entry))
        {
            throw new InvalidDataException("No lock for the selected framework to mutate.");
        }

        dependencies.Add("net10.0", entry);
        File.WriteAllText(path: path, contents: graph.ToJsonString());
        SdkObservation restore = await Sdk.SdkProbe.ObserveAsync(command: SdkCommand.CheckCiRestore(project));
        restore.RequireRejection(diagnostic: SdkDiagnostic.NU1004);
    }

    private static async Task VerifyShadowImportAsync(FileInfo project, DirectoryInfo directory, DirectoryInfo root)
    {
        string shadow = Path.Combine(directory.FullName, RepositoryLayout.BuildDefaults);
        File.WriteAllText(path: shadow, contents: "<Project />");
        SdkObservation observation = await Sdk.SdkProbe.ObserveAsync(command: SdkCommand.InspectImport(project));
        string evaluated = observation.RequireSuccess();
        if (evaluated != shadow || RepositoryLayout.IsRootImport(root: root, evaluatedPath: evaluated))
        {
            throw new InvalidDataException("Shadow import was not observed and rejected.");
        }

        Console.WriteLine("Rejected the evaluated shadow import.");
    }
}
