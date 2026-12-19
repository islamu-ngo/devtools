using System.Text.Json;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Producer.Expectations;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Producer;

internal static class ProducerTrial
{
    internal static async Task VerifyAsync(RepositoryLayout layout, QualificationBaseline baseline)
    {
        string path = Path.Combine(layout.LabDirectory.FullName, "Producer", "ExpectedHistories.json");
        using FileStream stream = File.OpenRead(path);
        ExpectedHistories expected = JsonSerializer.Deserialize(
            utf8Json: stream, jsonTypeInfo: ConformanceJsonContext.Default.ExpectedHistories)
            ?? throw new InvalidDataException("Missing independent history controls.");
        if (!baseline.FixtureModules.SequenceEqual([expected.Module, expected.Membership.Module]))
        {
            throw new InvalidDataException("Unexpected native fixture owners.");
        }

        FixtureModule alpha = await FixtureModule.BindAsync(
            fixtures: layout.Fixtures, module: expected.Module, framework: baseline.TargetFramework);
        FixtureModule beta = await FixtureModule.BindAsync(
            fixtures: layout.Fixtures, module: expected.Membership.Module, framework: baseline.TargetFramework);

        VerifyOutputControls(expected);
        await new HistoryTrial(module: alpha, expected: expected).VerifyAsync();
        await new SelectionTrial(module: beta, expected: expected.Membership).VerifyAsync(expected.Reordering);
    }

    private static void VerifyOutputControls(ExpectedHistories expected)
    {
        foreach (JsonElement configuration in expected.RefusedConfiguration)
        {
            RequireRejection(fileName: $"{expected.Module}.testconfig.json", content: configuration.GetRawText());
        }

        RequireRejection(fileName: expected.RefusedManifest, content: "{}");
        RequireRejection(fileName: "Microsoft.Testing.Extensions.HtmlReport.dll", content: "conflicting reporter marker");
    }

    private static void RequireRejection(string fileName, string content)
    {
        if (Path.GetFileName(fileName) != fileName)
        {
            throw new InvalidDataException("Unsafe synthetic control name.");
        }

        DirectoryInfo directory = Directory.CreateTempSubdirectory("devtools-settings-");
        File.WriteAllText(path: Path.Combine(directory.FullName, fileName), contents: content);
        if (FixtureModule.AcceptsOutput(directory))
        {
            throw new InvalidDataException("Unreviewed native extension or configuration accepted.");
        }
    }
}
