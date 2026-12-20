using System.Security.Cryptography;
using System.Text;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;

namespace DevTools.Core.Selection;

/// <summary>Version 1 uses only validated ASCII identifiers, so no field can inject a delimiter.</summary>
internal static class SelectionCommitment
{
    internal static Sha256Digest Compute(ResolvedRequest request)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        WorkPlan plan = request.Plan;
        ConfigurationRow root = plan.Selected;
        Append("selection-v1");
        Append($"repository|{root.Subject.Repository}");
        Append($"declarations|{request.Generation.Declarations.Hex}");
        Append($"policy|{request.Generation.Policy.Hex}");
        Append($"intent|{Operation(root.Operation)}|{Strength(request.Strength)}|{root.Subject.Id}|{root.Key.Value}");

        ConfigurationRow[] rows = [.. plan.Rows.OrderBy(row => row.Key.Value, StringComparer.Ordinal)];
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

        foreach (string edge in plan.Edges.Select(EncodeEdge).Order(StringComparer.Ordinal))
        {
            Append(edge);
        }
        foreach (string effect in plan.Effects.Select(Effect).Order(StringComparer.Ordinal))
        {
            Append($"effect|{effect}");
        }

        return Sha256Digest.FromHash(hash.GetHashAndReset());

        void Append(string record)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(record));
            hash.AppendData("\n"u8);
        }
    }

    private static string EncodeEdge(ProofEdge edge)
    {
        ConfiguredModule owner = edge.Observation.Module;
        return $"edge|{edge.Source.Value}|{edge.Scenario.Id}|{owner.Project.Id}|{owner.Profile.Id}|{owner.Framework.Id}|" +
            $"{owner.Provider?.Id}|{owner.Runtime?.Id}|{edge.Observation.Occurrence.Value}";
    }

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
