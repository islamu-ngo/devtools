namespace DevTools.Execution.Evidence;

internal sealed record ProducerReport(int SchemaVersion, string AssemblyName, string TunitVersion, string RuntimeVersion,
    string PublicationGeneration, string Timestamp, string MachineName, string OperatingSystem, double TotalDurationMs,
    ReportCounters Summary, ReportGroup[] Groups, ReportSpan[] Spans);
