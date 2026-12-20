using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Selection;
using DevTools.Execution.Policy.Documents;

namespace DevTools.Execution.Policy;

/// <summary>Join requirements to declared configurations exactly once, without inventing combinations.</summary>
internal sealed class ConfigurationReader(DeclarationKeys keys)
{
    private readonly Dictionary<ConfigurationKey, ConfigurationDocument> _unclaimed = [];
    private readonly Dictionary<ConfigurationKey, FrozenSet<PlannedEffect>> _effects = [];
    private readonly List<ConfigurationRow> _rows = [];

    internal FrozenDictionary<ConfigurationKey, FrozenSet<PlannedEffect>> Effects => _effects.ToFrozenDictionary();

    internal void Declare(ImmutableArray<ConfigurationDocument> declarations)
    {
        if (declarations.IsDefaultOrEmpty)
        {
            throw new JsonException("No configurations declared.");
        }

        foreach (ConfigurationDocument document in declarations)
        {
            ConfigurationKey key = DeclarationKeys.Configuration(document.Id);
            FrozenSet<PlannedEffect> effects = document.Effects.Select(Effect).ToFrozenSet();
            if (effects.Count == 0 || effects.Count != document.Effects.Length || !_effects.TryAdd(key, effects))
            {
                throw new JsonException("Duplicate row or invalid effects.");
            }

            if ((document.Operation == "audit") != (document.Audit is not null))
            {
                throw new JsonException("Only audit rows may name a registered audit.");
            }

            switch (document.Operation)
            {
                case "verify" or "test":
                    _unclaimed.Add(key, document);
                    break;
                case "build" when document.Project is not null || document.Solution is not null:
                    ResourceKey profile = keys.Resource(kind: ResourceKind.Profile, id: document.Profile);
                    _rows.Add(Row(document: document, operation: OperationKey.Build, subject: profile));
                    break;
                case "audit":
                    ResourceKey audit = keys.Resource(kind: ResourceKind.Audit, id: document.Audit ?? throw new JsonException());
                    _rows.Add(Row(document: document, operation: OperationKey.Audit, subject: audit));
                    break;
                default:
                    throw new JsonException("Unknown operation or missing build root.");
            }
        }
    }

    internal void Bind(ResourceKey subject, ClaimDocument claim)
    {
        if (claim.Alternatives.IsDefaultOrEmpty ||
            (claim.Default is not null && !claim.Alternatives.Any(row => row.Configuration == claim.Default)))
        {
            throw new JsonException("Missing alternative or undeclared default.");
        }

        foreach (AlternativeDocument alternative in claim.Alternatives)
        {
            ConfigurationKey key = DeclarationKeys.Configuration(alternative.Configuration);
            if (!_unclaimed.Remove(key, out ConfigurationDocument? document))
            {
                throw new JsonException("Missing or repeated configuration binding.");
            }

            OperationKey operation = document.Operation == "verify" ? OperationKey.Verify : OperationKey.Test;
            ConfigurationRow row = Row(document: document, operation: operation, subject: subject);
            _rows.Add(row with
            {
                IsDefault = alternative.Configuration == claim.Default,
                Prerequisites = [.. alternative.Prerequisites.Select(DeclarationKeys.Configuration)],
                Members = [.. alternative.Members.Select(DeclarationKeys.Configuration)],
                Obligations = [.. alternative.Obligations.Select(edge => Obligation(row: row, edge: edge))],
            });
        }
    }

    internal ResourceCatalog Complete(IEnumerable<ResourceDescriptor> declarations)
    {
        if (_unclaimed.Count != 0)
        {
            throw new JsonException("An unbound test configuration would disappear.");
        }

        if (!ResourceCatalog.TryCreate(declarations: declarations, rows: _rows, catalog: out var catalog, error: out var error))
        {
            throw new JsonException($"Catalog rejected: {error}.");
        }

        return catalog;
    }

    private ConfigurationRow Row(ConfigurationDocument document, OperationKey operation, ResourceKey subject) => new()
    {
        Key = DeclarationKeys.Configuration(document.Id),
        Subject = subject,
        Operation = operation,
        Profile = keys.Resource(kind: ResourceKind.Profile, id: document.Profile),
        Solution = keys.Optional(kind: ResourceKind.Solution, id: document.Solution),
        Project = keys.Optional(kind: ResourceKind.Project, id: document.Project),
        Framework = keys.Optional(kind: ResourceKind.Framework, id: document.Framework),
        Provider = keys.Optional(kind: ResourceKind.Provider, id: document.Provider),
        Runtime = keys.Optional(kind: ResourceKind.Runtime, id: document.Runtime),
    };

    private RequiredOccurrence Obligation(ConfigurationRow row, ObligationDocument edge) => new(
        Scenario: keys.Resource(kind: ResourceKind.Scenario, id: edge.Scenario),
        Module: new ConfiguredModule(
            Project: keys.Resource(kind: ResourceKind.Project, id: edge.Module),
            Framework: keys.Optional(kind: ResourceKind.Framework, id: edge.Framework) ?? row.Framework
                ?? throw new JsonException("Missing owner framework."),
            Profile: row.Profile,
            Provider: row.Provider,
            Runtime: keys.Optional(kind: ResourceKind.Runtime, id: edge.Runtime) ?? row.Runtime),
        Occurrence: DeclarationKeys.Occurrence(edge.Occurrence));

    internal static PlannedEffect Effect(string name) => name switch
    {
        "build" => PlannedEffect.Build,
        "discover" => PlannedEffect.Discover,
        "assert" => PlannedEffect.Assert,
        "audit" => PlannedEffect.Audit,
        "provider" => PlannedEffect.Provider,
        _ => throw new JsonException("Unknown declared effect."),
    };
}
