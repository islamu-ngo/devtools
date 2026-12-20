using System.Reflection;
using System.Text.Json;
using DevTools.Conformance.Contracts;

namespace DevTools.Conformance.Repository;

internal static class RuntimeTrial
{
    internal static void Verify(ProjectContract project, BuildProperties build, QualificationBaseline baseline)
    {
        var assembly = new FileInfo(build.TargetPath);
        if (build.AssemblyName != project.Name || build.OutputType != (project.Role == ProjectRole.Core ? "Library" : "Exe") ||
            assembly.Name != $"{project.Name}.dll" ||
            !BuildEvaluation.IsLocalSource(directory: project.Directory, path: build.TargetPath) ||
            AssemblyName.GetAssemblyName(build.TargetPath).Name != project.Name)
        {
            throw new InvalidDataException($"Unexpected Release output for {project.Name}.");
        }

        if (project.Role == ProjectRole.Core)
        {
            if (!HasAnalyzers(build) || HasAnalyzers(build with { EnableAotAnalyzer = false }) ||
                HasAnalyzers(build with { EnableTrimAnalyzer = false }) ||
                HasAnalyzers(build with { EnableSingleFileAnalyzer = false }))
            {
                throw new InvalidDataException("Core trim and AOT analysis is incomplete.");
            }

        }

        using JsonDocument manifest = PackageTrial.ReadDocument(Path.ChangeExtension(build.TargetPath, "deps.json"));
        JsonElement libraries = manifest.RootElement.GetProperty("libraries");
        JsonElement target = manifest.RootElement.GetProperty("targets").EnumerateObject().Single().Value;
        var expected = new HashSet<string>(StringComparer.Ordinal) { $"{project.Name}/{build.Version}" };
        if (project.Reference is FileInfo reference)
        {
            expected.Add($"{Path.GetFileNameWithoutExtension(reference.Name)}/{build.Version}");
        }
        if (project.IsTestApplication)
        {
            expected.UnionWith(baseline.FixturePackages.Select(item => $"{item.Key}/{item.Value}"));
        }

        bool Matches(IEnumerable<string> names) => expected.SetEquals(names);
        IEnumerable<string> actual = libraries.EnumerateObject().Select(item => item.Name);
        if (!Matches(actual) || !Matches(target.EnumerateObject().Select(item => item.Name)))
        {
            throw new InvalidDataException($"Unexpected runtime dependency in {project.Name}.");
        }

        if (project.Role == ProjectRole.Core && Matches(actual.Append($"{baseline.TestProject}/{build.Version}")))
        {
            throw new InvalidDataException("Core accepted a test assembly at runtime.");
        }

        var payload = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonProperty library in libraries.EnumerateObject())
        {
            string name = library.Name[..library.Name.IndexOf('/')];
            bool package = project.IsTestApplication && baseline.FixturePackages.ContainsKey(name);
            JsonElement runtime = target.GetProperty(library.Name).GetProperty("runtime");
            string file = Path.GetFileName(runtime.EnumerateObject().Single().Name);
            if (library.Value.GetProperty("type").GetString() != (package ? "package" : "project") ||
                (!package && file != $"{name}.dll") || !payload.Add(file))
            {
                throw new InvalidDataException("Runtime asset does not match its reviewed owner.");
            }
        }

        DirectoryInfo directory = assembly.Directory ?? throw new InvalidDataException("Missing runtime directory.");
        FileInfo[] files = directory.GetFiles("*.dll");
        if (files.Any(file => file.LinkTarget is not null) || !payload.SetEquals(files.Select(file => file.Name)))
        {
            throw new InvalidDataException($"Unexpected assembly in {project.Name} output.");
        }
    }

    private static bool HasAnalyzers(BuildProperties build) =>
        build is { IsAotCompatible: true, IsTrimmable: true, EnableTrimAnalyzer: true,
            EnableAotAnalyzer: true, EnableSingleFileAnalyzer: true };
}
