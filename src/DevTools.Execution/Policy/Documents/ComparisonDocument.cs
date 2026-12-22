namespace DevTools.Execution.Policy.Documents;

internal sealed record ComparisonDocument(string Domain, bool Initial, Dictionary<string, string> Packages);
