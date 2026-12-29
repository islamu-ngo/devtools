using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Membership;
using DevTools.Core.Policy;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Documents;

namespace DevTools.Execution.Membership;

internal sealed record MembershipDocument(
    int SchemaVersion, string Repository, string Generation, string Producer, ProjectedClaim[] Claims, MemberDocument[] Members)
{
    internal static MembershipDocument From(RepositoryPolicy declarations, ProducerKey producer, MembershipComparison observations)
    {
        ResourceCatalog catalog = declarations.Catalog;
        var claims = catalog.Configurations.Values
            .Where(row => row.Operation is OperationKey.Test or OperationKey.Verify)
            .OrderBy(row => row.Key.Value, StringComparer.Ordinal)
            .Select(row => new ProjectedClaim(Configuration: row.Key.Value, Kind: row.Operation == OperationKey.Test ? "suite" : "capability",
                Claim: row.Subject.Id, IsDefault: row.IsDefault,
                Ambiguous: catalog.Find(row.Subject.Kind, row.Subject.ShortName).Length > 1,
                Omissions: [.. declarations.Requirements.Omissions[row.Subject].Order(StringComparer.Ordinal)],
                Prerequisites: [.. row.Prerequisites.Select(key => key.Value).Order(StringComparer.Ordinal)],
                Members: [.. row.Members.Select(key => key.Value).Order(StringComparer.Ordinal)],
                Obligations: Obligations(row, declarations.Requirements)));
        return new MembershipDocument(SchemaVersion: 1, Repository: catalog.Repository.Id,
            Generation: declarations.Digests.Generation.Hex, Producer: producer.Value, Claims: [.. claims],
            Members: [.. MembersFor(observations.Bindings)]);
    }

    // Use the reviewed projection, not the producer's transient UID, display text or discovery order.
    internal static Sha256Digest BindingDigest(IEnumerable<NativeBinding> bindings)
    {
        MemberDocument[] rows = [.. MembersFor(bindings).Take(ResourceCatalog.MaximumEntries + 1)];
        if (rows.Length is 0 or > ResourceCatalog.MaximumEntries)
        {
            throw new InvalidDataException("Invalid selected membership size.");
        }
        return Sha256Digest.Compute(JsonSerializer.SerializeToUtf8Bytes(rows, PolicyJsonContext.Default.MemberDocumentArray));
    }

    private static IEnumerable<MemberDocument> MembersFor(IEnumerable<NativeBinding> bindings) =>
        bindings
            .OrderBy(row => row.Observation.Module.Project.Id, StringComparer.Ordinal)
            .ThenBy(row => row.Observation.Module.Framework.Id, StringComparer.Ordinal)
            .ThenBy(row => row.Observation.Module.Profile.Id, StringComparer.Ordinal)
            .ThenBy(row => row.Observation.Occurrence.Value, StringComparer.Ordinal)
            .SelectMany(Expand);

    private static ProjectedObligation[] Obligations(ConfigurationRow row, RequirementSet requirements) =>
        [.. row.Obligations.OrderBy(edge => edge.Scenario.Id, StringComparer.Ordinal)
            .ThenBy(edge => edge.Module.Project.Id, StringComparer.Ordinal)
            .ThenBy(edge => edge.Module.Framework.Id, StringComparer.Ordinal)
            .ThenBy(edge => edge.Occurrence.Value, StringComparer.Ordinal)
            .Select(edge => new ProjectedObligation(Scenario: edge.Scenario.Id,
                Outcome: requirements.Outcomes[edge.Scenario] == RequiredOutcome.Denial ? "denial" : "positive",
                Project: edge.Module.Project.Id, Framework: edge.Module.Framework.Id,
                Profile: edge.Module.Profile.Id, Occurrence: edge.Occurrence.Value))];

    private static IEnumerable<MemberDocument> Expand(NativeBinding binding)
    {
        ConfiguredModule module = binding.Observation.Module;
        foreach (ResourceKey scenario in binding.Secondary.Prepend(binding.Primary))
        {
            yield return new MemberDocument(Project: module.Project.Id, Framework: module.Framework.Id, Profile: module.Profile.Id,
                Claim: binding.Claim, Scenario: scenario.Id, Occurrence: binding.Observation.Occurrence.Value,
                Namespace: binding.Method.Namespace, Type: binding.Method.Type, Method: binding.Method.Method,
                Secondary: scenario != binding.Primary);
        }
    }

    internal static MembershipDocument Read(ReadOnlyMemory<byte> bytes, string repository) =>
        Read(bytes, repository, out _);

    internal static MembershipDocument Read(ReadOnlyMemory<byte> bytes, string repository, out MembershipComparison observations)
    {
        var document = PolicyDocument.Read(bytes, PolicyJsonContext.Default.MembershipDocument);
        var keys = new DeclarationKeys(repository);
        if (document.SchemaVersion != 1 || document.Repository != repository ||
            !Sha256Digest.TryParse(document.Generation, out _) || !ProducerKey.TryCreate(document.Producer, out _) ||
            document.Claims.Length == 0 || document.Members.Length == 0)
        {
            throw new InvalidDataException("Invalid membership identity.");
        }
        var configurations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ProjectedClaim claim in document.Claims)
        {
            if (!configurations.Add(claim.Configuration) || !IdentifierRules.IsIdentifier(claim.Configuration) ||
                claim.Kind is not ("suite" or "capability") || !IdentifierRules.IsQualified(claim.Claim) ||
                !ValidNames(claim.Omissions) || !ValidNames(claim.Prerequisites) || !ValidNames(claim.Members) ||
                claim.Obligations.Any(edge => !IdentifierRules.IsQualified(edge.Scenario) ||
                    !IdentifierRules.IsIdentifier(edge.Project) || !IdentifierRules.IsIdentifier(edge.Framework) ||
                    !IdentifierRules.IsIdentifier(edge.Profile) || !IdentifierRules.IsIdentifier(edge.Occurrence) ||
                    edge.Outcome is not ("positive" or "denial")) ||
                claim.Obligations.Distinct().Count() != claim.Obligations.Length)
            {
                throw new InvalidDataException("Invalid membership claim.");
            }
        }
        observations = new MembershipComparison();
        foreach (var group in document.Members.GroupBy(item => (item.Project, item.Framework, item.Profile, item.Occurrence)))
        {
            var module = new ConfiguredModule(Project: keys.Resource(ResourceKind.Project, group.Key.Project),
                Framework: keys.Resource(ResourceKind.Framework, group.Key.Framework),
                Profile: keys.Resource(ResourceKind.Profile, group.Key.Profile));
            if (group.Count(item => !item.Secondary) != 1)
            {
                throw new InvalidDataException("A binding needs exactly one primary scenario.");
            }
            MemberDocument primary = group.Single(item => !item.Secondary);
            if (group.Any(item => item with { Scenario = primary.Scenario, Secondary = false } != primary))
            {
                throw new InvalidDataException("Conflicting shared binding.");
            }
            observations.Add(new NativeBinding
            {
                Observation = new Core.Selection.ObservationKey(module, DeclarationKeys.Occurrence(primary.Occurrence)),
                Primary = keys.Resource(ResourceKind.Scenario, primary.Scenario),
                Claim = primary.Claim, Method = new MethodIdentity(primary.Namespace, primary.Type, primary.Method),
                Secondary = [.. group.Where(item => item.Secondary).Select(item => keys.Resource(ResourceKind.Scenario, item.Scenario))],
            });
        }
        return document;
    }

    private static bool ValidNames(string[] names) => names.All(item => IdentifierRules.IsIdentifier(item)) &&
        names.Distinct(StringComparer.Ordinal).Count() == names.Length;
}
