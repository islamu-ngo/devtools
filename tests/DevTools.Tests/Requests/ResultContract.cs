using Corvus.Text.Json.Validator;

namespace DevTools.Tests.Requests;

internal static class ResultContract
{
    private static readonly JsonSchema _schema = JsonSchema.FromText(
        text: File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "schemas", "result.schema.json")),
        options: new JsonSchema.Options(alwaysAssertFormat: true, allowFileSystemAndHttpResolution: false),
        refreshCache: true);

    internal static bool Accepts(string document) => _schema.Validate(json: document);
}
