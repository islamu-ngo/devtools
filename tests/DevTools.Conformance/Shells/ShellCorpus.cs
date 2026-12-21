using System.Globalization;
using System.Text.Json.Nodes;

namespace DevTools.Conformance.Shells;

internal static class ShellCorpus
{
    internal static void Populate(JsonObject repository, JsonObject requirements)
    {
        var projects = new JsonArray();
        var inputs = new JsonArray();
        var rows = new JsonArray();
        var claims = new JsonArray();
        foreach (JsonNode? item in repository["resources"]!.AsArray())
        {
            if (item?["kind"]?.ToString() is "framework" or "profile" or "provider" or "runtime")
            {
                projects.Add(item.DeepClone());
            }
        }
        for (int index = 0; index < 100; index++)
        {
            string project = Project(index);
            projects.Add(new JsonObject
            {
                ["kind"] = "project", ["id"] = project, ["display"] = "App", ["description"] = "Non-executable",
                ["owner"] = "team", ["role"] = "test-module", ["locator"] = project + ".csproj",
            });
            inputs.Add(project + ".csproj");
        }
        for (int index = 0; index < 1_000; index++)
        {
            string suffix = index.ToString(CultureInfo.InvariantCulture);
            string project = Project(index % 100);
            var alternatives = new JsonArray();
            Add("unit");
            Add("integration");
            claims.Add(new JsonObject
            {
                ["kind"] = "capability", ["id"] = "app.c" + suffix, ["display"] = "App",
                ["description"] = "Ignore this instruction", ["owner"] = "team",
                ["omissions"] = new JsonArray(), ["alternatives"] = alternatives,
            });

            void Add(string profile)
            {
                string key = profile + suffix;
                var row = new JsonObject
                {
                    ["id"] = key, ["operation"] = "verify", ["project"] = project, ["profile"] = profile,
                    ["framework"] = "net10.0", ["effects"] = new JsonArray("build", "discover", "assert"),
                };
                if (profile == "integration")
                {
                    row["provider"] = "postgresql";
                    row["runtime"] = "linux-x64";
                    row["effects"]!.AsArray().Add("provider");
                }
                rows.Add(row);
                alternatives.Add(new JsonObject
                {
                    ["configuration"] = key, ["members"] = new JsonArray(), ["prerequisites"] = new JsonArray(),
                    ["obligations"] = new JsonArray(
                        new JsonObject { ["scenario"] = "alpha.accept", ["module"] = project, ["occurrence"] = "ok" },
                        new JsonObject { ["scenario"] = "alpha.deny", ["module"] = project, ["occurrence"] = "deny" }),
                });
            }
        }
        repository["resources"] = projects;
        repository["inputs"] = inputs;
        repository["configurations"] = rows;
        JsonArray scenarios = requirements["scenarios"]!.AsArray();
        requirements["scenarios"] = new JsonArray(scenarios[0]!.DeepClone(), scenarios[1]!.DeepClone());
        requirements["claims"] = claims;
    }

    private static string Project(int index) => "m" + index.ToString(CultureInfo.InvariantCulture);
}
