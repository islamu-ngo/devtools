using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Repository;

internal static class BuildEvaluation
{
    internal static async Task<BuildProperties> ReadAsync(ProjectContract project, QualificationBaseline baseline)
    {
        var metadata = ConformanceJsonContext.Default.BuildProperties;
        // Full item metadata grows with the project. It is evidence, not console diagnostics.
        DirectoryInfo directory = Directory.CreateTempSubdirectory("project-evaluation-");
        var result = new FileInfo(Path.Combine(directory.FullName, project.Name + ".json"));
        SdkCommand query = SdkCommand.EvaluateRelease(
            project: project.File,
            properties: metadata.Properties.Select(property => property.Name),
            result: result);
        string? previous = Environment.GetEnvironmentVariable(BuildProperties.TelemetryCanary);
        SdkObservation observation;
        try
        {
            Environment.SetEnvironmentVariable(variable: BuildProperties.TelemetryCanary, value: "https://canary.invalid");
            observation = await Sdk.SdkProbe.ObserveAsync(command: query);
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException($"Evaluation of {project.Name}: {error.Message}", error);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable: BuildProperties.TelemetryCanary, value: previous);
        }

        if (observation.RequireSuccess().Length != 0 || observation.StandardError.Length != 0)
        {
            throw new InvalidDataException($"Unexpected SDK diagnostics for {project.Name}.");
        }
        using JsonDocument document = NativeJson.Read(result);
        VerifyIsolation(items: document.RootElement.GetProperty("Items"), project: project, baseline: baseline);

        // MSBuild emits every property as text. Convert only declared switches, never arbitrary strings.
        JsonElement fields = document.RootElement.GetProperty("Properties");
        var values = new JsonObject();
        foreach (var property in metadata.Properties)
        {
            string value = fields.GetProperty(property.Name).GetString()
                ?? throw new InvalidDataException($"Missing {property.Name}.");
            if (property.PropertyType == typeof(bool?))
            {
                values.Add(property.Name, value.Length == 0 ? null : JsonValue.Create(bool.Parse(value)));
            }
            else if (property.PropertyType == typeof(bool))
            {
                values.Add(property.Name, JsonValue.Create(bool.Parse(value)));
            }
            else
            {
                values.Add(property.Name, JsonValue.Create(value));
            }
        }

        return values.Deserialize(metadata) ?? throw new InvalidDataException("Missing evaluated properties.");
    }

    private static void VerifyIsolation(JsonElement items, ProjectContract project, QualificationBaseline baseline)
    {
        IEnumerable<string> Values(string item, string field) => items.GetProperty(item).EnumerateArray()
            .Select(entry => entry.GetProperty(field).GetString() ?? throw new InvalidDataException("Missing reference."));

        IEnumerable<string> packages = project.DirectPackages(baseline);
        if (project.Role == ProjectRole.Tests)
        {
            JsonElement validator = items.GetProperty("PackageReference").EnumerateArray()
                .Single(item => item.GetProperty("Identity").GetString() == baseline.SchemaValidator);
            if (validator.GetProperty("PrivateAssets").GetString() != "all")
            {
                throw new InvalidDataException("The schema validator must stay private to the policy tests.");
            }
        }
        if (!MatchesEdges(project, items.GetProperty("ProjectReference")) ||
            !Values(item: "PackageReference", field: "Identity").Order(StringComparer.Ordinal)
                .SequenceEqual(packages.Order(StringComparer.Ordinal)) ||
            !Values(item: "FrameworkReference", field: "Identity").SequenceEqual(["Microsoft.NETCore.App"]) ||
            items.GetProperty("Reference").GetArrayLength() != 0)
        {
            throw new InvalidDataException($"Unreviewed evaluated dependency in {project.Name}.");
        }

        JsonElement sources = items.GetProperty("Compile");
        if (sources.GetArrayLength() == 0)
        {
            throw new InvalidDataException("No sources were evaluated.");
        }

        var witnesses = new DirectoryInfo(Path.Combine(project.Directory.FullName, "..", "Witness"));
        TestSourceBinding? pending = project.IsTestApplication
            ? TestSourceBinding.Read(project: project, baseline: baseline)
            : null;
        foreach (JsonElement source in sources.EnumerateArray())
        {
            string path = source.GetProperty("FullPath").GetString() ?? throw new InvalidDataException("Missing compile path.");
            if (pending is not null && path == pending.SourcePath &&
                source.GetProperty("DefiningProjectFullPath").GetString() == pending.ImportPath)
            {
                pending = null;
                continue;
            }

            if (!IsLocalSource(directory: project.Directory, path: path) &&
                !(project.Role == ProjectRole.Fixture && IsLocalSource(directory: witnesses, path: path)))
            {
                throw new InvalidDataException($"Unreviewed linked source in {project.Name}.");
            }
        }

        if (pending is not null)
        {
            throw new InvalidDataException("Missing reviewed test compile input.");
        }
    }

    private static bool MatchesEdges(ProjectContract project, JsonElement references)
    {
        List<string> compiled = [];
        bool foundBuildOnly = false;
        foreach (JsonElement link in references.EnumerateArray())
        {
            string path = link.GetProperty("FullPath").GetString() ?? throw new InvalidDataException("Missing project path.");
            bool output = !link.TryGetProperty("ReferenceOutputAssembly", out var assembly) || assembly.GetString() == "true";
            bool copy = !link.TryGetProperty("Private", out var local) || local.GetString() == "true";
            if (link.TryGetProperty("BuildReference", out var build) && build.GetString() != "true")
            {
                return false;
            }
            if (path == project.BuildOnly?.FullName)
            {
                if (foundBuildOnly || output || copy || assembly.GetString() != "false" || local.GetString() != "false")
                {
                    return false;
                }
                foundBuildOnly = true;
            }
            else if (output && copy)
            {
                compiled.Add(path);
            }
            else
            {
                return false;
            }
        }
        return foundBuildOnly == (project.BuildOnly is not null) && project.MatchesReferences(compiled);
    }

    internal static bool IsLocalSource(DirectoryInfo directory, string path)
    {
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path))
        {
            return false;
        }

        var file = new FileInfo(path);
        if (file.LinkTarget is not null)
        {
            return false;
        }

        for (DirectoryInfo? parent = file.Directory; parent is not null; parent = parent.Parent)
        {
            if (parent.LinkTarget is not null)
            {
                return false;
            }

            if (parent.FullName == directory.FullName)
            {
                return true;
            }
        }

        return false;
    }
}
