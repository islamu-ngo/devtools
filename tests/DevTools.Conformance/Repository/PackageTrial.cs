using System.Collections.Frozen;
using System.Text.Json;
using DevTools.Conformance.Contracts;

namespace DevTools.Conformance.Repository;

internal static class PackageTrial
{
    internal static void Verify(RepositoryLayout layout, QualificationBaseline baseline)
    {
        FrozenSet<string> blocked = baseline.BlockedPackages.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
        using JsonDocument graph = ReadDocument(layout.LockPath);
        JsonElement packages = ReadPackages(graph: graph.RootElement, baseline: baseline);
        if (FindExclusions(packages: packages, blocked: blocked).Count != 0)
        {
            throw new InvalidDataException("Excluded dependency in the laboratory lock.");
        }

        if (packages.EnumerateObject().Any())
        {
            throw new InvalidDataException("Unexpected dependency in the standalone laboratory lock.");
        }

        using JsonDocument assets = ReadDocument(layout.AssetsPath);
        JsonElement targets = assets.RootElement.GetProperty("targets");
        if (targets.EnumerateObject().Count() != 1 ||
            targets.GetProperty(baseline.TargetFramework).EnumerateObject().Any() ||
            assets.RootElement.GetProperty("libraries").EnumerateObject().Any())
        {
            throw new InvalidDataException("Unexpected resolved bootstrap dependency.");
        }

        using JsonDocument adverse = ReadDocument(layout.AdverseLockPath);
        JsonElement counterexamples = ReadPackages(graph: adverse.RootElement, baseline: baseline);
        HashSet<string> refused = FindExclusions(packages: counterexamples, blocked: blocked);
        if (!refused.SetEquals(blocked) || refused.Count != counterexamples.EnumerateObject().Count())
        {
            throw new InvalidDataException("Missing, repeated or unclassified exclusion control.");
        }

        Console.WriteLine($"Verified empty package closure and {blocked.Count} exclusion controls.");
    }

    internal static void VerifyFixtures(RepositoryLayout layout, QualificationBaseline baseline)
    {
        var blocked = baseline.BlockedPackages.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
        foreach (string module in baseline.FixtureModules)
        {
            DirectoryInfo directory = layout.Fixtures.EnumerateDirectories().Single(child => child.Name == module);
            using JsonDocument graph = ReadDocument(Path.Combine(directory.FullName, RepositoryLayout.LockFile));
            JsonElement packages = ReadPackages(graph: graph.RootElement, baseline: baseline);
            if (FindExclusions(packages: packages, blocked: blocked).Count != 0 ||
                packages.EnumerateObject().Count() != baseline.FixturePackages.Count)
            {
                throw new InvalidDataException("Unreviewed fixture dependency.");
            }

            using JsonDocument assets = ReadDocument(Path.Combine(directory.FullName, "obj", "project.assets.json"));
            JsonElement libraries = assets.RootElement.GetProperty("libraries");
            if (libraries.EnumerateObject().Count() != baseline.FixturePackages.Count)
            {
                throw new InvalidDataException("Unexpected resolved fixture library.");
            }

            foreach (var (name, version) in baseline.FixturePackages)
            {
                JsonElement dependency = packages.GetProperty(name);
                JsonElement resolved = libraries.GetProperty($"{name}/{version}");
                if (dependency.GetProperty("resolved").GetString() != version.ToString() ||
                    dependency.GetProperty("contentHash").GetString() != resolved.GetProperty("sha512").GetString())
                {
                    throw new InvalidDataException("Fixture restore differs from its reviewed lock.");
                }
            }
        }
    }

    private static JsonDocument ReadDocument(string path) =>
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
