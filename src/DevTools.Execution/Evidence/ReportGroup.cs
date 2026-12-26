namespace DevTools.Execution.Evidence;

internal sealed record ReportGroup(string Namespace, string ClassName, ReportCounters Summary, ReportRow[] Tests);
