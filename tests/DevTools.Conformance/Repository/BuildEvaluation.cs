using System.Text.Json;
using System.Text.Json.Nodes;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Repository;

internal static class BuildEvaluation
{
    internal static async Task<BuildProperties> ReadAsync(RepositoryLayout layout)
    {
        var metadata = ConformanceJsonContext.Default.BuildProperties;
        SdkCommand query = SdkCommand.EvaluateRelease(
            project: layout.Laboratory,
            properties: metadata.Properties.Select(property => property.Name));
        string? previous = Environment.GetEnvironmentVariable(BuildProperties.TelemetryCanary);
        SdkObservation observation;
        try
        {
            Environment.SetEnvironmentVariable(variable: BuildProperties.TelemetryCanary, value: "https://canary.invalid");
            observation = await Sdk.SdkProbe.ObserveAsync(command: query);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable: BuildProperties.TelemetryCanary, value: previous);
        }

        using JsonDocument document = JsonDocument.Parse(
            json: observation.RequireSuccess(), options: new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 });
        VerifyIsolation(items: document.RootElement.GetProperty("Items"), directory: layout.LabDirectory);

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

    private static void VerifyIsolation(JsonElement items, DirectoryInfo directory)
    {
        foreach (string reference in new[] { "ProjectReference", "PackageReference", "Reference" })
        {
            if (items.GetProperty(reference).GetArrayLength() != 0)
            {
                throw new InvalidDataException($"Unexpected {reference} in the independent laboratory.");
            }
        }

        JsonElement sources = items.GetProperty("Compile");
        if (sources.GetArrayLength() == 0)
        {
            throw new InvalidDataException("No independent sources were evaluated.");
        }

        foreach (JsonElement source in sources.EnumerateArray())
        {
            string path = source.GetProperty("FullPath").GetString() ?? "";
            if (!IsLocalSource(directory: directory, path: path))
            {
                throw new InvalidDataException("The independent laboratory must not import linked source.");
            }
        }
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
