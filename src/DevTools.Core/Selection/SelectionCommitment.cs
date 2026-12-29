using System.Text;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;

namespace DevTools.Core.Selection;

/// <summary>Version 1 uses only validated ASCII identifiers, so no field can inject a delimiter.</summary>
public sealed record SelectionCommitment(string Transcript)
{
    public static SelectionCommitment Capture(ResolvedRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        WorkPlan plan = request.Plan;
        return Encode(root: plan.Selected, strength: request.Strength, generation: request.Generation,
            rows: [.. plan.Rows.OrderBy(row => row.Key.Value, StringComparer.Ordinal)],
            edges: plan.Edges, effects: plan.Effects);
    }

    // Catalog keys are unique across operations, including case aliases. Match the whole delimited key.
    public bool ContainsRow(ConfigurationKey key) =>
        key.IsValid && Transcript.Contains($"\nrow|{key.Value}|", StringComparison.OrdinalIgnoreCase);

    /// <summary>Only claim alternatives declare defaults. An owner build is always an explicit row.</summary>
    public static bool MatchesModule(SelectionReference reference, SelectionGeneration generation,
        ConfigurationKey configuration, ConfiguredModule owner, ResourceKey? solution)
    {
        var root = new ConfigurationRow
        {
            Key = configuration, Operation = OperationKey.Build, Subject = owner.Profile, Profile = owner.Profile,
            Project = owner.Project, Framework = owner.Framework, Solution = solution,
        };
        return generation.IsValid && configuration.IsValid && owner.Provider is null && owner.Runtime is null &&
            Encode(root: root, strength: SelectionStrength.Verified, generation: generation, rows: [root],
                edges: [], effects: WorkPlan.EffectsFor(root)).Digest() == reference.Digest;
    }

    private static SelectionCommitment Encode(ConfigurationRow root, SelectionStrength strength, SelectionGeneration generation,
        ConfigurationRow[] rows, IEnumerable<ProofEdge> edges, IEnumerable<PlannedEffect> effects)
    {
        var records = new StringBuilder(Header(root.Subject, root.Key, root.Operation, strength, generation));

        foreach (ConfigurationRow row in rows)
        {
            Append($"row|{row.Key.Value}|{Operation(row.Operation)}|{row.Subject.Id}|{row.Solution?.Id}|{row.Project?.Id}|" +
                $"{row.Profile.Id}|{row.Framework?.Id}|{row.Provider?.Id}|{row.Runtime?.Id}|{(row.IsDefault ? "1" : "0")}");
        }

        foreach (ConfigurationRow row in rows)
        {
            foreach (ConfigurationKey member in row.Members.OrderBy(key => key.Value, StringComparer.Ordinal))
            {
                Append($"member|{row.Key.Value}|{member.Value}");
            }
            foreach (ConfigurationKey prerequisite in row.Prerequisites.OrderBy(key => key.Value, StringComparer.Ordinal))
            {
                Append($"prerequisite|{row.Key.Value}|{prerequisite.Value}");
            }
        }

        foreach (string edge in edges.Select(EncodeEdge).Order(StringComparer.Ordinal))
        {
            Append(edge);
        }
        foreach (string effect in effects.Select(Effect).Order(StringComparer.Ordinal))
        {
            Append($"effect|{effect}");
        }

        return new SelectionCommitment(records.ToString());

        void Append(string record) => records.Append(record).Append('\n');
    }

    internal static Sha256Digest Compute(ResolvedRequest request) => Capture(request).Digest();

    // The sealed transcript commits the rows, links and effects as well as the edge multiset.
    // Reconstruct the latter from the actual configured peers, not from the asserted coverage count.
    public bool MatchesVerified(SelectionReference reference, SelectionGeneration generation,
        ResourceKey subject, ConfigurationKey configuration, IEnumerable<ProofEdge> observations,
        int ownerCount, (ConfiguredModule Owner, ResourceKey? Solution)? onlyBuild = null)
    {
        ArgumentNullException.ThrowIfNull(observations);
        if (!generation.IsValid || !configuration.IsValid || subject.Kind is not (ResourceKind.Capability or ResourceKind.Suite) ||
            Digest() != reference.Digest)
        {
            return false;
        }
        OperationKey operation = subject.Kind == ResourceKind.Capability ? OperationKey.Verify : OperationKey.Test;
        var selection = new CommittedSelection(subject, operation);
        if (selection.Read(Transcript, configuration, onlyBuild?.Solution) is not { } root ||
            selection.Edges.Select(edge => edge.Observation.Module).Distinct().Count() != ownerCount)
        {
            return false;
        }
        var canonical = Encode(root: root, strength: SelectionStrength.Verified, generation: generation,
            rows: [.. selection.Rows.OrderBy(row => row.Key.Value, StringComparer.Ordinal)],
            edges: selection.Edges, effects: selection.Rows.SelectMany(WorkPlan.EffectsFor).Distinct());
        if (canonical != this)
        {
            return false;
        }
        // A stopped invocation may not have reached all owners. Check the exact edge slice for
        // each recorded build, and the complete multiset again at the assertion barrier.
        var expected = selection.Edges.Where(edge => onlyBuild is not { } build || edge.Observation.Module == build.Owner).ToHashSet();
        if (expected.Count == 0)
        {
            return false;
        }
        return observations.All(expected.Remove) && expected.Count == 0;
    }

    private Sha256Digest Digest() => Sha256Digest.Compute(Encoding.UTF8.GetBytes(Transcript));

    private static string Header(ResourceKey subject, ConfigurationKey configuration, OperationKey operation,
        SelectionStrength strength, SelectionGeneration generation) =>
        $"selection-v1\nrepository|{subject.Repository}\ndeclarations|{generation.Declarations.Hex}\npolicy|{generation.Policy.Hex}\n" +
        $"intent|{Operation(operation)}|{Strength(strength)}|{subject.Id}|{configuration.Value}\n";

    private static string EncodeEdge(ProofEdge edge) =>
        $"edge|{edge.Source.Value}|{edge.Scenario.Id}|{EncodeOwner(edge.Observation.Module)}|{edge.Observation.Occurrence.Value}";

    private static string EncodeOwner(ConfiguredModule owner) =>
        $"{owner.Project.Id}|{owner.Profile.Id}|{owner.Framework.Id}|{owner.Provider?.Id}|{owner.Runtime?.Id}";

    private static string Operation(OperationKey operation) => operation switch
    {
        OperationKey.Build => "build",
        OperationKey.Test => "test",
        OperationKey.Verify => "verify",
        OperationKey.Audit => "audit",
        _ => throw new ArgumentOutOfRangeException(nameof(operation)),
    };

    private static string Strength(SelectionStrength strength) => strength switch
    {
        SelectionStrength.Verified => "verified",
        SelectionStrength.Advisory => "advisory",
        _ => throw new ArgumentOutOfRangeException(nameof(strength)),
    };

    private static string Effect(PlannedEffect effect) => effect switch
    {
        PlannedEffect.Assert => "assert",
        PlannedEffect.Audit => "audit",
        PlannedEffect.Build => "build",
        PlannedEffect.Discover => "discover",
        PlannedEffect.Provider => "provider",
        _ => throw new ArgumentOutOfRangeException(nameof(effect)),
    };
}
