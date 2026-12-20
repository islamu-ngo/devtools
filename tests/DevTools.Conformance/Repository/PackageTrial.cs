using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Conformance.Contracts;

namespace DevTools.Conformance.Repository;

internal static class PackageTrial
{
    internal static void Verify(RepositoryLayout layout, QualificationBaseline baseline)
    {
        FrozenSet<string> blocked = baseline.BlockedPackages.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
        using JsonDocument adverse = ReadDocument(layout.AdverseLockPath);
        JsonElement counterexamples = ReadPackages(graph: adverse.RootElement, baseline: baseline);
        HashSet<string> refused = FindExclusions(packages: counterexamples, blocked: blocked);
        if (!refused.SetEquals(blocked) || refused.Count != counterexamples.EnumerateObject().Count())
        {
            throw new InvalidDataException("Missing, repeated or unclassified exclusion control.");
        }

        foreach (ProjectContract project in layout.Projects(baseline))
        {
            VerifyClosure(project: project, baseline: baseline, blocked: blocked);
        }

        Console.WriteLine($"Verified locked project closures and {blocked.Count} exclusion controls.");
    }

    private static void VerifyClosure(ProjectContract project, QualificationBaseline baseline, FrozenSet<string> blocked)
    {
        const string Linker = "Microsoft.NET.ILLink.Tasks";
        var expected = project.Role switch
        {
            ProjectRole.Laboratory => ImmutableDictionary<string, Version>.Empty,
            ProjectRole.Core => ImmutableDictionary<string, Version>.Empty.Add(Linker, baseline.LinkerVersion),
            ProjectRole.Tests or ProjectRole.Fixture => baseline.FixturePackages,
            _ => throw new InvalidDataException("Unreviewed project role."),
        };
        string directory = project.Directory.FullName;
        using JsonDocument graph = ReadDocument(Path.Combine(directory, RepositoryLayout.LockFile));
        JsonElement packages = ReadPackages(graph: graph.RootElement, baseline: baseline);
        using JsonDocument assets = ReadDocument(Path.Combine(directory, "obj", "project.assets.json"));
        JsonElement libraries = assets.RootElement.GetProperty("libraries");
        JsonElement targets = assets.RootElement.GetProperty("targets");
        JsonElement target = targets.GetProperty(baseline.TargetFramework);
        int count = expected.Count + (project.Reference is null ? 0 : 1);
        if (FindExclusions(packages: packages, blocked: blocked).Count != 0 ||
            packages.EnumerateObject().Count() != count || libraries.EnumerateObject().Count() != count ||
            targets.EnumerateObject().Count() != 1 || target.EnumerateObject().Count() != count)
        {
            throw new InvalidDataException($"Unreviewed dependency inventory for {project.Name}.");
        }

        VerifyProjectEdges(project: project, packages: packages, assets: assets.RootElement);
        foreach (var (name, version) in expected)
        {
            JsonElement dependency = packages.GetProperty(name);
            string identity = $"{name}/{version}";
            JsonElement resolved = libraries.GetProperty(identity);
            JsonElement selected = target.GetProperty(identity);
            if (resolved.GetProperty("type").GetString() != "package" || selected.GetProperty("type").GetString() != "package" ||
                dependency.GetProperty("resolved").GetString() != version.ToString() ||
                dependency.GetProperty("contentHash").GetString() is not { Length: > 0 } hash ||
                hash != resolved.GetProperty("sha512").GetString())
            {
                throw new InvalidDataException($"Resolved package differs from the reviewed lock for {project.Name}.");
            }
        }
        if (project.Role == ProjectRole.Core)
        {
            JsonElement linker = target.GetProperty($"{Linker}/{baseline.LinkerVersion}");
            JsonElement policy = assets.RootElement.GetProperty("project").GetProperty("frameworks")
                .GetProperty(baseline.TargetFramework).GetProperty("dependencies").GetProperty(Linker);
            if (!policy.GetProperty("autoReferenced").GetBoolean() || policy.GetProperty("suppressParent").GetString() != "All" ||
                !linker.TryGetProperty("build", out _) || linker.EnumerateObject().Any(item => item.Name is not ("type" or "build")))
            {
                throw new InvalidDataException("Core requires a private SDK linker with build assets only.");
            }
        }
    }

    private static void VerifyProjectEdges(ProjectContract project, JsonElement packages, JsonElement assets)
    {
        JsonElement restore = assets.GetProperty("project").GetProperty("restore");
        JsonElement references = restore.GetProperty("frameworks").EnumerateObject().Single().Value.GetProperty("projectReferences");
        if (restore.GetProperty("projectPath").GetString() != project.File.FullName ||
            !project.MatchesReferences(references.EnumerateObject().Select(item => item.Name)) ||
            !project.MatchesReferences(references.EnumerateObject().Select(item => item.Value.GetProperty("projectPath").GetString()
                ?? throw new InvalidDataException("Missing restore reference."))))
        {
            throw new InvalidDataException($"Unexpected restored project edge in {project.Name}.");
        }

        if (project.Reference is not FileInfo reference)
        {
            return;
        }

        string name = Path.GetFileNameWithoutExtension(reference.Name);
        JsonProperty library = assets.GetProperty("libraries").EnumerateObject()
            .Single(item => item.Value.GetProperty("type").GetString() == "project");
        JsonElement target = assets.GetProperty("targets").EnumerateObject().Single().Value.GetProperty(library.Name);
        if (packages.GetProperty(name.ToLowerInvariant()).GetProperty("type").GetString() != "Project" ||
            !library.Name.StartsWith(name + "/", StringComparison.Ordinal) || target.GetProperty("type").GetString() != "project" ||
            library.Value.GetProperty("msbuildProject").GetString() is not string path ||
            Path.GetFullPath(path, project.Directory.FullName) != reference.FullName)
        {
            throw new InvalidDataException("Test project resolved an unexpected owner.");
        }
    }

    internal static JsonDocument ReadDocument(string path) =>
        JsonDocument.Parse(utf8Json: File.ReadAllBytes(path),
            options: new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 });

    private static JsonElement ReadPackages(JsonElement graph, QualificationBaseline baseline)
    {
        JsonElement dependencies = graph.GetProperty("dependencies");
        if (graph.GetProperty("version").GetInt32() != baseline.LockVersion ||
            dependencies.EnumerateObject().Count() != 1)
        {
            throw new InvalidDataException("Unreviewed lock schema or target inventory.");
        }

        return dependencies.GetProperty(baseline.TargetFramework);
    }

    private static HashSet<string> FindExclusions(JsonElement packages, FrozenSet<string> blocked)
    {
        var observed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty package in packages.EnumerateObject())
        {
            if (blocked.Contains(package.Name))
            {
                observed.Add(package.Name);
            }
        }

        return observed;
    }
}
