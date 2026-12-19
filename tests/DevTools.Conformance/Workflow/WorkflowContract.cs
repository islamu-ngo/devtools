using System.Text.Json.Nodes;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Workflow;

/// <summary>Interpret only the reviewed JSON-compatible subset of workflow YAML.</summary>
internal sealed class WorkflowContract(WorkflowExpectation expected)
{
    internal const string Path = ".github/workflows/_build-test.yml";

    internal WorkflowViolation Inspect(JsonObject workflow)
    {
        if (workflow.Count != 5 || workflow["name"]?.GetValue<string>() != expected.Name)
        {
            return WorkflowViolation.UnexpectedWorkflow;
        }

        var push = new JsonObject { ["branches"] = new JsonArray(expected.Branch) };
        if (!JsonNode.DeepEquals(workflow["on"], new JsonObject { ["push"] = push }))
        {
            return WorkflowViolation.Trigger;
        }

        if (!JsonNode.DeepEquals(workflow["permissions"], new JsonObject { ["contents"] = "read" }))
        {
            return WorkflowViolation.Permissions;
        }

        var queue = new JsonObject { ["group"] = "devtools-required-${{ github.sha }}", ["cancel-in-progress"] = false };
        if (!JsonNode.DeepEquals(workflow["concurrency"], queue))
        {
            return WorkflowViolation.Concurrency;
        }

        if (workflow["jobs"] is not JsonObject { Count: 1 } jobs ||
            jobs[expected.Job] is not JsonObject { Count: 4 } job ||
            job["name"]?.GetValue<string>() != expected.Check ||
            job["runs-on"]?.GetValue<string>() != expected.Host ||
            job["timeout-minutes"]?.GetValue<int>() != 15 ||
            job["steps"] is not JsonArray steps)
        {
            return WorkflowViolation.Job;
        }

        return InspectSteps(steps);
    }

    private WorkflowViolation InspectSteps(JsonArray steps)
    {
        var actions = new[]
        {
            new JsonObject
            {
                ["name"] = "Checkout", ["uses"] = expected.Checkout,
                ["with"] = new JsonObject { ["persist-credentials"] = false },
            },
            new JsonObject
            {
                ["name"] = "Install SDK", ["uses"] = expected.SetupDotnet,
                ["with"] = new JsonObject { ["global-json-file"] = RepositoryLayout.SdkPin },
            },
        };
        if (expected.Steps.IsDefaultOrEmpty || steps.Count != actions.Length + expected.Steps.Length)
        {
            return WorkflowViolation.StepInventory;
        }

        for (int index = 0; index < actions.Length; index++)
        {
            if (!JsonNode.DeepEquals(steps[index], actions[index]))
            {
                return WorkflowViolation.Action;
            }
        }

        foreach (var (index, step) in expected.Steps.Index())
        {
            var required = new JsonObject { ["name"] = step.Name, ["run"] = step.Run };
            if (!JsonNode.DeepEquals(steps[actions.Length + index], required))
            {
                return WorkflowViolation.Command;
            }
        }

        return WorkflowViolation.None;
    }
}
