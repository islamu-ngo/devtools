namespace DevTools.Execution.Policy.Documents;

internal sealed record AuditDocument(string Id, string Configuration, string Profile, string CheckerSha256);
