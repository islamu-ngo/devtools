using DevTools.Core.Catalog;

namespace DevTools.Core.Selection;

/// <summary>Recover the portable selection graph from its own transcript, never from a newer checkout.</summary>
internal sealed class CommittedSelection(ResourceKey subject, OperationKey operation)
{
    private readonly Dictionary<ConfigurationKey, ConfigurationRow> _rows = [];
    private readonly ResourceSpellings _spellings = new();
    private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<ConfigurationAxes> _axes = [];
    private readonly HashSet<ResourceKey> _defaults = [];
    private readonly List<(ConfigurationKey Parent, ConfigurationKey Child)> _members = [];
    private readonly List<(ConfigurationKey Parent, ConfigurationKey Child)> _prerequisites = [];
    private readonly HashSet<ProofEdge> _edges = [];

    internal IEnumerable<ConfigurationRow> Rows => _rows.Values;
    internal IEnumerable<ProofEdge> Edges => _edges;

    internal ConfigurationRow? Read(string transcript, ConfigurationKey selected, ResourceKey? buildSolution)
    {
        // Unlike the owner axes on every edge, a build solution need not occur in the claim graph.
        if (buildSolution is { } solution && (solution.Kind != ResourceKind.Solution ||
            solution.Repository != subject.Repository || !_spellings.Accept(solution)))
        {
            return null;
        }
        foreach (string line in transcript.Split('\n'))
        {
            // Header, ordering, effects and exact field spellings are checked by canonical re-encoding.
            if (line.StartsWith("row|", StringComparison.Ordinal) && !AddRow(line.Split('|')) ||
                line.StartsWith("edge|", StringComparison.Ordinal) && !AddEdge(line.Split('|')) ||
                line.StartsWith("member|", StringComparison.Ordinal) && !AddLink(line.Split('|'), _members) ||
                line.StartsWith("prerequisite|", StringComparison.Ordinal) && !AddLink(line.Split('|'), _prerequisites))
            {
                return null;
            }
        }
        if (!WorkPlan.SupportsLocalRows(operation, _rows.Count) ||
            !_rows.TryGetValue(selected, out var root) || root.Subject != subject || _edges.Count == 0)
        {
            return null;
        }
        var members = _members.ToLookup(link => link.Parent, link => link.Child);
        var prerequisites = _prerequisites.ToLookup(link => link.Parent, link => link.Child);
        var obligations = _edges.ToLookup(edge => edge.Source, edge => new RequiredOccurrence(
            Scenario: edge.Scenario, Module: edge.Observation.Module, Occurrence: edge.Observation.Occurrence));
        var required = new HashSet<ConfigurationKey>();
        foreach (var key in _rows.Keys.ToArray())
        {
            var row = _rows[key] with
            {
                Members = [.. members[key]], Prerequisites = [.. prerequisites[key]], Obligations = [.. obligations[key]],
            };
            if (row.Members.IsEmpty ? row.Project is null || row.Obligations.IsEmpty :
                row.Project is not null || !row.Obligations.IsEmpty)
            {
                return null;
            }
            _rows[key] = row;
            required.UnionWith(row.Dependencies);
        }
        // Acyclic, with exactly one source: every row must be reachable from the selected root.
        return !required.Contains(selected) && required.Count == _rows.Count - 1 &&
            ConfigurationGraph.Validate(_rows) == CatalogError.None ? _rows[selected] : null;
    }

    private bool AddRow(string[] fields)
    {
        if (fields is not [_, var id, _, var name, var solution, var project, var profile, var framework, "", "", "0" or "1"] ||
            !ConfigurationKey.TryCreate(id, out var key) || !_names.Add(id) ||
            !Resource(subject.Kind, name, out var claim) ||
            !Resource(ResourceKind.Profile, profile, out var profileKey) ||
            !Optional(ResourceKind.Solution, solution, out var solutionKey) ||
            !Optional(ResourceKind.Project, project, out var projectKey) ||
            !Optional(ResourceKind.Framework, framework, out var frameworkKey))
        {
            return false;
        }
        var row = new ConfigurationRow
        {
            Key = key, Subject = claim, Operation = operation, Profile = profileKey, Solution = solutionKey,
            Project = projectKey, Framework = frameworkKey, IsDefault = fields[^1] == "1",
        };
        return (!row.IsDefault || _defaults.Add(claim)) && _axes.Add(ConfigurationAxes.From(row)) && _rows.TryAdd(key, row);
    }

    private bool Resource(ResourceKind kind, string value, out ResourceKey key) =>
        ResourceKey.TryCreate(subject.Repository, kind, value, out key) && _spellings.Accept(key);

    private bool Optional(ResourceKind kind, string value, out ResourceKey? key)
    {
        key = Resource(kind, value, out var parsed) ? parsed : null;
        return value.Length == 0 || key.HasValue;
    }

    private bool AddEdge(string[] fields)
    {
        if (fields is not [_, var source, var scenario, var module, var profile, var framework, "", "", var occurrence] ||
            !ConfigurationKey.TryCreate(source, out var key) || !_rows.TryGetValue(key, out var row) ||
            !Resource(ResourceKind.Scenario, scenario, out var scenarioKey) ||
            !Resource(ResourceKind.Project, module, out var projectKey) ||
            profile != row.Profile.Id ||
            !Resource(ResourceKind.Framework, framework, out var frameworkKey) ||
            !OccurrenceKey.TryCreate(occurrence, out var occurrenceKey))
        {
            return false;
        }
        var owner = row.Owner(project: projectKey, framework: frameworkKey, runtime: null);
        return _edges.Add(new ProofEdge(Source: key, Scenario: scenarioKey,
            Observation: new ObservationKey(Module: owner, Occurrence: occurrenceKey)));
    }

    private static bool AddLink(string[] fields, List<(ConfigurationKey Parent, ConfigurationKey Child)> links)
    {
        if (fields is not [_, var parent, var child] || !ConfigurationKey.TryCreate(parent, out var from) ||
            !ConfigurationKey.TryCreate(child, out var to))
        {
            return false;
        }
        links.Add((from, to));
        return true;
    }
}
