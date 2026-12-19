using System.Reflection;
using System.Text.Json;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Producer;

internal sealed record FixtureModule(string Name, FileInfo Assembly, string FullName)
{
    internal static async Task<FixtureModule> BindAsync(DirectoryInfo fixtures, string module, string framework)
    {
        DirectoryInfo owner = fixtures.EnumerateDirectories().Single(child => child.Name == module);
        FileInfo project = owner.EnumerateFiles("*.csproj").Single();
        SdkObservation evaluation = await Sdk.SdkProbe.ObserveAsync(command: SdkCommand.InspectModule(project));
        using JsonDocument document = NativeJson.Parse(evaluation.RequireSuccess());
        JsonElement properties = document.RootElement.GetProperty("Properties");
        var assembly = new FileInfo(properties.Text("TargetPath"));
        if (properties.Text("AssemblyName") != module || properties.Text("TargetFramework") != framework ||
            properties.Text("OutputType") != "Exe" || properties.Text("Configuration") != "Release" ||
            !Repository.BuildEvaluation.IsLocalSource(directory: owner, path: assembly.FullName))
        {
            throw new InvalidDataException("Unexpected fixture build identity.");
        }

        AssemblyName identity = AssemblyName.GetAssemblyName(assembly.FullName);
        if (identity.Name != module || assembly.Directory is not DirectoryInfo directory ||
            !AcceptsOutput(directory))
        {
            throw new InvalidDataException("Unreviewed module identity, test configuration or reporter.");
        }

        return new FixtureModule(Name: module, Assembly: assembly, FullName: identity.FullName);
    }

    internal static bool AcceptsOutput(DirectoryInfo directory) =>
        !directory.EnumerateFiles().Any(file =>
            file.Name.EndsWith("testconfig.json", StringComparison.OrdinalIgnoreCase) ||
            file.Name.EndsWith(".testingplatformextensions.json", StringComparison.OrdinalIgnoreCase) ||
            file.Name.Equals("Microsoft.Testing.Extensions.HtmlReport.dll", StringComparison.OrdinalIgnoreCase));
}
