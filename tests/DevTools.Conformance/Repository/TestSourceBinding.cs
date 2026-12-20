using System.Text.Json;
using DevTools.Conformance.Contracts;

namespace DevTools.Conformance.Repository;

/// <summary>Resolve the reviewed test-only compile input from the selected NuGet build assets.</summary>
internal sealed record TestSourceBinding(string SourcePath, string ImportPath)
{
    internal static TestSourceBinding Read(ProjectContract project, QualificationBaseline baseline)
    {
        TestSource expected = baseline.TestSource;
        string identity = $"{expected.Package}/{baseline.FixturePackages[expected.Package]}";
        using JsonDocument assets = PackageTrial.ReadDocument(Path.Combine(project.Directory.FullName, "obj", "project.assets.json"));
        JsonElement graph = assets.RootElement;
        JsonElement library = graph.GetProperty("libraries").GetProperty(identity);
        JsonElement build = graph.GetProperty("targets").GetProperty(baseline.TargetFramework).GetProperty(identity).GetProperty("build");
        string import = build.EnumerateObject().Single(item => Path.GetFileName(item.Name) == expected.Import).Name;
        string directory = Path.GetDirectoryName(import)
            ?? throw new InvalidDataException("Missing test package import directory.");
        string source = Path.Combine(directory, expected.FileName);
        string root = graph.GetProperty("packageFolders").EnumerateObject().Single().Name;
        string relative = identity.ToLowerInvariant();
        if (library.GetProperty("path").GetString() != relative ||
            Path.GetFileName(source) != expected.FileName ||
            !library.GetProperty("files").EnumerateArray().Any(item => item.GetString() == source))
        {
            throw new InvalidDataException("Test package does not own the reviewed compile input.");
        }

        var package = new DirectoryInfo(Path.Combine(root, relative));
        string path = Path.GetFullPath(source, package.FullName);
        string origin = Path.GetFullPath(import, package.FullName);
        if (!BuildEvaluation.IsLocalSource(directory: package, path: path) ||
            !BuildEvaluation.IsLocalSource(directory: package, path: origin))
        {
            throw new InvalidDataException("Redirected or missing test package input.");
        }

        return new TestSourceBinding(SourcePath: path, ImportPath: origin);
    }
}
