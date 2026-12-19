namespace DevTools.Conformance.Workflow;

internal enum WorkflowViolation
{
    None,
    UnexpectedWorkflow,
    Trigger,
    Permissions,
    Concurrency,
    Job,
    StepInventory,
    Action,
    Command,
}
