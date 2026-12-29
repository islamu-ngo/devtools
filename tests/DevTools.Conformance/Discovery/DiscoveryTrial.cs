using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Sdk;

namespace DevTools.Conformance.Discovery;

/// <summary>No fixture identifiers or product references. Only literal protocol values and caller choices.</summary>
[SupportedOSPlatform("linux")]
internal static class DiscoveryTrial
{
    internal static async Task VerifyAsync(RepositoryLayout layout, QualificationBaseline baseline)
    {
        await StaticWitness.VerifySensorAsync();
        ProjectContract cli = layout.Projects(baseline).Single(project => project.Role == ProjectRole.Cli);
        BuildProperties build = await BuildEvaluation.ReadAsync(project: cli, baseline: baseline);
        RuntimeTrial.Verify(project: cli, build: build, baseline: baseline);
        var fixture = new DirectoryInfo(Path.Combine(layout.Fixtures.FullName, "Inspection"));
        var session = new DiscoverySession(fixture: fixture, entry: build.TargetPath);
        SdkObservation first = await session.QueryAsync("list");
        JsonElement inventory = DiscoveryReply.Read(first, purpose: "list");
        var binding = DiscoveryReply.Bind(inventory);
        if (!inventory.GetProperty("complete").GetBoolean() ||
            !inventory.GetProperty("kinds").EnumerateArray().Any(kind => kind.GetString() == "capabilities"))
        {
            throw new InvalidDataException("No complete capability inventory.");
        }
        binding.Challenge(first);
        JsonElement usage = DiscoveryReply.Read(
            await session.QueryAsync("@" + StaticWitness.ResponseFile), purpose: "usage", exit: 2);
        if (usage.GetProperty("reasons").EnumerateArray().Single().GetString() != "invalid-request" ||
            usage.TryGetProperty("repository", out _) || usage.TryGetProperty("selectionRef", out _))
        {
            throw new InvalidDataException("Response-file syntax did not stop at the grammar boundary.");
        }
        JsonElement verify = inventory.GetProperty("commands").EnumerateArray().Single(item => item.Text("name") == "verify");
        var options = verify.GetProperty("options").EnumerateArray().ToDictionary(item => item.Text("name"), StringComparer.Ordinal);
        if (options["--plan"].GetProperty("required").GetBoolean() || options["--expect-selection"].Text("type") != "string" ||
            !options["--fast"].TryGetProperty("requires", out var dependency) || dependency.GetString() != "--plan" ||
            !options.ContainsKey("--project") || !options.ContainsKey("--profile") || verify.Text("effect") != "verify")
        {
            throw new InvalidDataException("Cannot discover a safe preview.");
        }

        var claims = await CollectAsync(session, binding, ["list", "capabilities"]);
        var collision = claims.GroupBy(resource => resource.Text("shortName"), StringComparer.Ordinal).Single(group => group.Count() > 1);
        string name = collision.Key;
        JsonElement refusal = binding.Require(await session.QueryAsync("verify", name, "--plan"), purpose: "plan", exit: 2);
        if (refusal.GetProperty("reasons").EnumerateArray().Single().GetString() != "ambiguous-resource" ||
            refusal.TryGetProperty("selectionRef", out _))
        {
            throw new InvalidDataException("Unresolved shorthand acquired a selection.");
        }

        var (project, profile) = session.AskCaller();
        var choices = await CollectAsync(session, binding, ["describe", "capability", name, "--project", project]);
        JsonElement subject = choices.Single();
        string id = subject.Text("id");
        JsonElement selected = subject.GetProperty("combinations").EnumerateArray()
            .Single(row => row.Text("project") == project && row.Text("profile") == profile);
        if (!collision.Any(resource => resource.Text("id") == id) || selected.Text("subject") != id)
        {
            throw new InvalidDataException("Caller intent does not select a discovered claim.");
        }
        JsonElement plan = binding.Require(
            await session.QueryAsync("verify", name, "--project", project, "--profile", profile, "--plan"), purpose: "plan");
        JsonElement explanation = binding.Require(
            await session.QueryAsync("explain", "verify", id, "--profile", profile, "--project", project), purpose: "explain");
        OwnerSummary.Require(plan);
        OwnerSummary.Require(explanation);
        string reference = plan.Text("selectionRef");
        if (!reference.StartsWith("v1:", StringComparison.Ordinal) || explanation.Text("selectionRef") != reference ||
            plan.Text("scope") != id || plan.GetProperty("requiredRows").EnumerateArray().Single().Text("id") != selected.Text("id") ||
            plan.Text("readiness") != "blocked" || plan.GetProperty("reasons")[0].GetString() != "missing-approval")
        {
            throw new InvalidDataException("The selected claim, reference or authority changed.");
        }
        DiscoveryReply.Digest(reference[3..]);

        // Select the synthetic aggregate by its declared structure, never by a fixture name.
        JsonElement aggregate = claims.Single(claim => claim.GetProperty("combinations").EnumerateArray()
            .Any(row => row.GetProperty("members").GetArrayLength() > 1));
        string aggregateId = aggregate.Text("id");
        JsonElement combined = binding.Require(await session.QueryAsync("verify", aggregateId, "--plan"), purpose: "plan");
        if (combined.Text("scope") != aggregateId ||
            combined.GetProperty("edges").GetArrayLength() <= combined.GetProperty("requiredObservations").GetInt32())
        {
            throw new InvalidDataException("The aggregate did not exercise a shared observation.");
        }
        OwnerSummary.Require(combined);
        OwnerSummaryControls.Verify(combined);
        Console.WriteLine("Independent static discovery, caller refinement and refusal controls passed.");
    }

    private static async Task<List<JsonElement>> CollectAsync(DiscoverySession session, DiscoveryReply binding, string[] query)
    {
        var resources = new List<JsonElement>();
        HashSet<string> cursors = new(StringComparer.Ordinal);
        string[] args = query;
        while (true)
        {
            JsonElement page = binding.Require(await session.QueryAsync(args), query[0]);
            JsonElement rows = page.GetProperty("resources");
            if (rows.GetArrayLength() == 0 || resources.Count + rows.GetArrayLength() > 100_000)
            {
                throw new InvalidDataException("Incomplete discovery inventory.");
            }
            foreach (JsonElement row in rows.EnumerateArray())
            {
                if (row.Text("kind") != "capability" ||
                    (resources.Count != 0 && string.CompareOrdinal(resources[^1].Text("id"), row.Text("id")) >= 0))
                {
                    throw new InvalidDataException("Mixed or out-of-order discovery.");
                }
                resources.Add(row);
            }
            if (page.GetProperty("complete").GetBoolean())
            {
                return resources;
            }
            string cursor = page.Text("nextCursor");
            if (!cursors.Add(cursor))
            {
                throw new InvalidDataException("Repeated cursor.");
            }
            args = [.. query, "--cursor", cursor];
        }
    }
}
