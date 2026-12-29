using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Execution.Policy.Documents;

namespace DevTools.Execution.Policy;

internal sealed class CatalogReader
{
    private readonly List<ResourceDescriptor> _resources = [];
    private readonly Dictionary<ResourceKey, RequiredOutcome> _outcomes = [];
    private readonly Dictionary<ResourceKey, ImmutableArray<string>> _omissions = [];
    private readonly HashSet<string> _locators = new(StringComparer.OrdinalIgnoreCase);
    private readonly DeclarationKeys _keys;

    private CatalogReader(string repository) => _keys = new DeclarationKeys(repository);

    internal static RepositoryPolicy Read(ReadOnlyMemory<byte> repository, ReadOnlyMemory<byte> requirements)
    {
        RepositoryDocument declarations = PolicyDocument.Read(
            bytes: repository, contract: PolicyJsonContext.Default.RepositoryDocument);
        RequirementsDocument obligations = PolicyDocument.Read(
            bytes: requirements, contract: PolicyJsonContext.Default.RequirementsDocument);
        if (declarations.SchemaVersion != 1 || obligations.SchemaVersion != 1 ||
            declarations.Repository != obligations.Repository || declarations.Resources.IsDefaultOrEmpty)
        {
            throw new JsonException("Incompatible declaration versions or identities.");
        }

        var digest = new DeclarationDigests(
            Repository: Sha256Digest.Compute(repository.Span),
            Requirements: Sha256Digest.Compute(requirements.Span));
        return new CatalogReader(declarations.Repository).Bind(declarations, obligations, digest);
    }

    private RepositoryPolicy Bind(RepositoryDocument repository, RequirementsDocument requirements, DeclarationDigests digest)
    {
        var traits = new TraitMapping
        {
            Claim = repository.Traits.Claim,
            Scenario = repository.Traits.Scenario,
            Occurrence = repository.Traits.Occurrence,
            Secondary = repository.Traits.Secondary,
        };
        var limits = new ResourceLimits(
            MemoryMiB: repository.Limits.MemoryMiB,
            Timeout: TimeSpan.FromSeconds(repository.Limits.TimeoutSeconds));
        if (!traits.HasValidKeys() || !limits.IsValid)
        {
            throw new JsonException("Invalid traits or limits.");
        }

        _resources.Add(new ResourceDescriptor
        {
            Key = _keys.Resource(kind: ResourceKind.Repository, id: repository.Repository),
            DisplayName = repository.Repository,
            Description = repository.Repository,
            OwnerRole = DeclarationKeys.Owner(repository.Owner),
        });
        ImmutableArray<RepositoryInput> inputs = ReadInputs(repository.Inputs);
        var inputSet = inputs.Select(input => input.Value).ToFrozenSet(StringComparer.Ordinal);
        foreach (ResourceDocument resource in repository.Resources)
        {
            _resources.Add(ReadResource(document: resource, inputs: inputSet));
        }

        var configurations = new ConfigurationReader(_keys);
        configurations.Declare(repository.Configurations);
        foreach (ScenarioDocument scenario in requirements.Scenarios)
        {
            AddScenario(scenario);
        }
        foreach (ClaimDocument claim in requirements.Claims)
        {
            ResourceKey key = AddClaim(claim);
            configurations.Bind(subject: key, claim: claim);
        }

        ResourceCatalog catalog = configurations.Complete(_resources);
        if (!catalog.Configurations.Values.SelectMany(row => row.Obligations)
            .Select(edge => edge.Scenario).ToHashSet().SetEquals(_outcomes.Keys))
        {
            throw new JsonException("A declared scenario has no obligation.");
        }

        return new RepositoryPolicy
        {
            Catalog = catalog,
            Requirements = new RequirementSet(Outcomes: _outcomes.ToFrozenDictionary(), Omissions: _omissions.ToFrozenDictionary()),
            Traits = traits,
            Inputs = inputs,
            Limits = limits,
            Effects = configurations.Effects,
            Digests = digest,
        };
    }

    private ResourceDescriptor ReadResource(ResourceDocument document, FrozenSet<string> inputs)
    {
        ResourceKind kind = document.Kind switch
        {
            "solution" => ResourceKind.Solution,
            "project" => ResourceKind.Project,
            "profile" => ResourceKind.Profile,
            "framework" => ResourceKind.Framework,
            "provider" => ResourceKind.Provider,
            "runtime" => ResourceKind.Runtime,
            "audit" => ResourceKind.Audit,
            _ => throw new JsonException("Unknown repository resource."),
        };
        bool located = kind is ResourceKind.Project or ResourceKind.Solution;
        if (located != (document.Locator is not null) ||
            (document.Locator is string path && (!inputs.Contains(path) || !_locators.Add(path))) ||
            (kind == ResourceKind.Solution ? document.Projects.IsDefaultOrEmpty : !document.Projects.IsDefault) ||
            (kind != ResourceKind.Project && !document.RelatedProjects.IsDefault))
        {
            throw new JsonException("Invalid topology or undeclared locator.");
        }

        return new ResourceDescriptor
        {
            Key = _keys.Resource(kind: kind, id: document.Id),
            DisplayName = document.Display,
            Description = document.Description,
            OwnerRole = DeclarationKeys.Owner(document.Owner),
            Locator = document.Locator,
            Projects = Projects(document.Projects),
            RelatedProjects = Projects(document.RelatedProjects),
            Role = document.Role switch
            {
                null => null,
                "product" => ProjectRole.Product,
                "test-module" => ProjectRole.TestModule,
                "build-only" => ProjectRole.BuildOnly,
                "helper" => ProjectRole.Helper,
                _ => throw new JsonException("Invalid project role."),
            },
        };
    }

    private void AddScenario(ScenarioDocument scenario)
    {
        ResourceKey key = _keys.Resource(kind: ResourceKind.Scenario, id: scenario.Id);
        RequiredOutcome outcome = scenario.Outcome switch
        {
            "positive" => RequiredOutcome.Positive,
            "denial" => RequiredOutcome.Denial,
            _ => throw new JsonException("Invalid expected outcome."),
        };
        if (!_outcomes.TryAdd(key, outcome))
        {
            throw new JsonException("Duplicate scenario.");
        }
        _resources.Add(new ResourceDescriptor
        {
            Key = key, DisplayName = scenario.Display, Description = scenario.Description,
            OwnerRole = DeclarationKeys.Owner(scenario.Owner),
        });
    }

    private ResourceKey AddClaim(ClaimDocument claim)
    {
        ResourceKind kind = claim.Kind switch
        {
            "capability" => ResourceKind.Capability,
            "suite" => ResourceKind.Suite,
            _ => throw new JsonException("Invalid claim type."),
        };
        ResourceKey key = _keys.Resource(kind: kind, id: claim.Id);
        if (claim.Omissions.Any(value => !IdentifierRules.IsIdentifier(value)) ||
            claim.Omissions.Distinct(StringComparer.Ordinal).Count() != claim.Omissions.Length ||
            !_omissions.TryAdd(key, claim.Omissions))
        {
            throw new JsonException("Duplicate claim or invalid omissions.");
        }
        _resources.Add(new ResourceDescriptor
        {
            Key = key, DisplayName = claim.Display, Description = claim.Description,
            OwnerRole = DeclarationKeys.Owner(claim.Owner),
        });
        return key;
    }

    private ImmutableArray<ResourceKey> Projects(ImmutableArray<string> projects) =>
        projects.IsDefault ? [] : [.. projects.Select(id => _keys.Resource(kind: ResourceKind.Project, id: id))];

    private static ImmutableArray<RepositoryInput> ReadInputs(ImmutableArray<string> paths)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var inputs = ImmutableArray.CreateBuilder<RepositoryInput>(paths.Length);
        foreach (string path in paths)
        {
            if (!RepositoryInput.TryCreate(value: path, input: out var input) || !names.Add(path))
            {
                throw new JsonException("Invalid or aliased input.");
            }
            inputs.Add(input);
        }

        return inputs.Count > 0 ? inputs.MoveToImmutable() : throw new JsonException("Missing inputs.");
    }
}
