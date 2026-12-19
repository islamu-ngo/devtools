using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DevTools.Conformance.Workflow;

internal static class WorkflowTrial
{
    internal static void Verify(WorkflowExpectation expected)
    {
        VerifyAdapter(path: "eng/ci-worker.sh", expectedDigest: expected.WorkerDigest);
        VerifyAdapter(path: "eng/provision-linters.sh", expectedDigest: expected.ProvisionerDigest);
        VerifyDocumentation(check: expected.Check);

        using FileStream stream = File.OpenRead(WorkflowContract.Path);
        JsonObject workflow = JsonNode.Parse(
            utf8Json: stream, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 })
            ?.AsObject() ?? throw new InvalidDataException("Missing workflow.");
        var contract = new WorkflowContract(expected);
        WorkflowViolation violation = contract.Inspect(workflow);
        if (violation != WorkflowViolation.None)
        {
            throw new InvalidDataException($"Required workflow rejected: {violation}.");
        }

        VerifyMutations(workflow: workflow, contract: contract, jobName: expected.Job);
    }

    private static void VerifyAdapter(string path, string expectedDigest)
    {
        using FileStream stream = File.OpenRead(path);
        string actual = Convert.ToHexStringLower(SHA256.HashData(stream));
        if (actual != expectedDigest)
        {
            throw new InvalidDataException($"Unreviewed worker adapter: {path}.");
        }
    }

    private static void VerifyDocumentation(string check)
    {
        const string Prefix = "[required-check]: ";
        static string ReadLink(string path) => File.ReadLines(path)
            .Single(line => line.StartsWith(Prefix, StringComparison.Ordinal))[Prefix.Length..];

        string engineering = ReadLink("docs/internal/TESTING.md");
        string consumer = ReadLink("docs/public/verification-and-trust.md");
        string required = $"../../{WorkflowContract.Path} \"{check}\"";
        bool Paired(string internalLink, string publicLink) => internalLink == required && publicLink == required;
        if (!Paired(internalLink: engineering, publicLink: consumer) ||
            Paired(internalLink: engineering, publicLink: "advisory") ||
            Paired(internalLink: "advisory", publicLink: consumer))
        {
            throw new InvalidDataException("Required check references disagree or drift was accepted.");
        }
    }

    private static void VerifyMutations(JsonObject workflow, WorkflowContract contract, string jobName)
    {
        int rejected = 0;
        JsonObject Job(JsonObject input) => input["jobs"]?[jobName]?.AsObject()
            ?? throw new InvalidDataException("Missing job in mutation fixture.");
        JsonArray Steps(JsonObject input) => Job(input)["steps"]?.AsArray()
            ?? throw new InvalidDataException("Missing steps in mutation fixture.");

        void Reject(WorkflowViolation expected, Action<JsonObject> mutate)
        {
            JsonObject changed = workflow.DeepClone().AsObject();
            mutate(changed);
            WorkflowViolation actual = contract.Inspect(changed);
            if (actual != expected)
            {
                throw new InvalidDataException($"Expected workflow refusal {expected}, observed {actual}.");
            }

            rejected++;
        }

        Reject(expected: WorkflowViolation.Trigger, mutate: w => w["on"]!["push"]!["paths"] = new JsonArray("src/**"));
        Reject(expected: WorkflowViolation.Job, mutate: w => Job(w)["continue-on-error"] = true);
        Reject(expected: WorkflowViolation.Job, mutate: w => Job(w)["if"] = "false");
        Reject(expected: WorkflowViolation.Permissions, mutate: w => w["permissions"]!["contents"] = "write");
        Reject(expected: WorkflowViolation.Concurrency, mutate: w => w["concurrency"]!["cancel-in-progress"] = true);

        foreach (var (index, step) in Steps(workflow).Index())
        {
            JsonNode At(JsonObject input) => Steps(input)[index] ?? throw new InvalidDataException("Missing step.");
            bool action = step?["uses"] is not null;
            WorkflowViolation reason = action ? WorkflowViolation.Action : WorkflowViolation.Command;
            Reject(expected: WorkflowViolation.StepInventory, mutate: w => Steps(w).RemoveAt(index));
            Reject(expected: reason, mutate: w => At(w)["name"] = "other");
            Reject(expected: reason, mutate: w => At(w)["if"] = "false");
            Reject(expected: reason, mutate: w => At(w)["continue-on-error"] = true);
            if (action)
            {
                Reject(expected: reason, mutate: w => At(w)["uses"] = "mutable");
                continue;
            }

            Reject(expected: reason, mutate: w => At(w)["run"] = "true");
            Reject(expected: reason, mutate: w => At(w)["run"] += " || true");
            Reject(expected: reason, mutate: w => At(w)["run"] += " -p:RunAnalyzers=false");
        }

        Console.WriteLine($"Rejected {rejected} workflow mutations and both documentation mismatches.");
    }
}
