using System.Collections.Immutable;
using DevTools.Core.Catalog;
using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Core.Selection;
using DevTools.Execution.Builds;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Documents;

namespace DevTools.Execution.Journal;

/// <summary>Individually sealed evidence. A valid settlement is not necessarily a successful build.</summary>
internal sealed record RecoveredRun(RunKey Key, ConfigurationKey Configuration, SelectionReference Selection,
    SelectionGeneration Generation, RunIntent Intent, RunReceipt Receipt, (Guid Boot, int Pid, ulong StartTicks) Launcher,
    ExecutionCompletion Completion, ExecutionOutcome Outcome, Sha256Digest Output)
{
    internal ConfiguredModule? Owner { get; init; }
    internal ResourceKey? Solution { get; init; }
    internal IReadOnlyList<DiscoveredOccurrence>? Rows { get; init; }
    internal ComparisonRecovery? Comparison { get; init; }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    internal static RecoveredRun? Bind(RunKey key, RunIntent intent, LaunchReceipt launch, RunReceipt receipt)
    {
        if (intent.SchemaVersion != 1 || launch.SchemaVersion != 1 || receipt.SchemaVersion != 1 ||
            intent.Run != key.Value || launch.Run != key.Value || receipt.Run != key.Value ||
            launch.Pid <= 0 || launch.StartTicks == 0 || launch.Boot == Guid.Empty)
        {
            return null;
        }
        // Standalone builds and module operations use the same pinned worker environment.
        if (intent.Build is { } build &&
            (build.ToolRuntime != Environment.Version.ToString() || build.WorkingDirectory != SdkBuild.Source))
        {
            return null;
        }
        if (!ConfigurationKey.TryCreate(intent.Configuration, out var configuration) ||
            !SelectionReference.TryParse(intent.Selection, out var selection) ||
            !Sha256Digest.TryParse(intent.Declarations, out var declarations) ||
            !Sha256Digest.TryParse(intent.Policy, out var policy) || !Sha256Digest.TryParse(intent.Root, out _) ||
            !Sha256Digest.TryParse(intent.Sandbox, out _) || !ProducerKey.TryCreate(intent.Producer, out _) ||
            !IdentifierRules.IsIdentifier(intent.Repository) || !IdentifierRules.IsIdentifier(intent.Profile) ||
            !intent.HasValidBindings() || receipt.SupportsSeal(intent) is not { } decision)
        {
            return null;
        }
        var run = new RecoveredRun(Key: key, Configuration: configuration, Selection: selection,
            Generation: new SelectionGeneration(Declarations: declarations, Policy: policy),
            Intent: intent, Receipt: receipt, Launcher: (launch.Boot, launch.Pid, launch.StartTicks),
            Completion: decision.Completion, Outcome: decision.Outcome, Output: decision.Output);
        // Standalone builds and audits resolve against their captured declarations in JournalReader.
        if (intent.Build is null or { Packages.Count: 0 })
        {
            return run;
        }
        return run.TryGetOwner(out var owner, out var solution) ? run with { Owner = owner, Solution = solution } : null;
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    internal bool MatchesDeclaration(RepositoryPolicy declarations)
    {
        var catalog = declarations.Catalog;
        if (catalog.Repository.Id != Intent.Repository || declarations.Digests.Generation != Generation.Declarations ||
            (Intent.Discovery is { } discovery && discovery.Mapping != declarations.Traits) ||
            !catalog.Configurations.TryGetValue(Configuration, out var row) || row.Profile.Id != Intent.Profile ||
            !SubjectSelector.TryCreate(row.Operation, row.Subject.Id, out var subject))
        {
            return false;
        }
        var request = new SelectionRequest
        {
            Subject = subject, Strength = SelectionStrength.Verified,
            Constraints = new SelectionConstraints
            {
                Project = row.Project, Solution = row.Solution, Framework = row.Framework, Runtime = row.Runtime,
            },
        };
        var resolver = new SelectionResolver(catalog, Generation);
        if (resolver.Resolve(request) is not ResolvedRequest { Plan.Rows.Length: 1 } resolved ||
            resolved.Plan.Selected.Key != Configuration || resolved.Reference != Selection)
        {
            return false;
        }
        var effects = declarations.Effects[Configuration];
        if (Intent.Build is not { } build)
        {
            return row.Operation == OperationKey.Audit && row.Subject.Id == Intent.Audit && effects.SetEquals([PlannedEffect.Audit]);
        }
        return MatchesBuild(declarations, resolved, build);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    private bool MatchesBuild(RepositoryPolicy declarations, ResolvedRequest resolved, BuildIntent build)
    {
        var row = resolved.Plan.Selected;
        var effects = declarations.Effects[Configuration];
        var registration = BuildRegistration.Bind(new BuildDocument(Configuration: Configuration.Value,
            SdkVersion: build.ConsumerSdk, FrameworkMoniker: build.Moniker, OutputType: build.OutputType,
            Inputs: build.Inputs.ToImmutableDictionary(StringComparer.Ordinal)));
        return row.Operation == OperationKey.Build && row.Project?.Id == build.Module && row.Framework?.Id == build.Framework &&
            row.Runtime?.Id == build.Runtime && row.Solution?.Id == build.Solution &&
            (build.Packages.Count == 0 ? effects.SetEquals([PlannedEffect.Build]) :
                effects.SetEquals([PlannedEffect.Build, PlannedEffect.Discover])) &&
            SdkBuild.Describe(declarations, resolved.Plan, registration)?.Project == build.Project;
    }

    private bool TryGetOwner(out ConfiguredModule owner, out ResourceKey? solution)
    {
        owner = default;
        solution = null;
        if (Intent.Build is not { Runtime: null } build ||
            !DiscoveryProfile.Supports(build.ConsumerSdk, build.Moniker, build.OutputType))
        {
            return false;
        }
        if (!ResourceKey.TryCreate(Intent.Repository, ResourceKind.Project, build.Module, out var project) ||
            !ResourceKey.TryCreate(Intent.Repository, ResourceKind.Framework, build.Framework, out var framework) ||
            !ResourceKey.TryCreate(Intent.Repository, ResourceKind.Profile, Intent.Profile, out var profile))
        {
            return false;
        }
        if (build.Solution is not null)
        {
            if (!ResourceKey.TryCreate(Intent.Repository, ResourceKind.Solution, build.Solution, out var key))
            {
                return false;
            }
            solution = key;
        }
        var module = new ConfiguredModule(Project: project, Framework: framework, Profile: profile);
        if (Intent is { Authorization: { } parent, Discovery: null, Assertion: null } &&
            (parent.Commitment.ContainsRow(Configuration) || Intent.Obligations is not { } labels ||
                !parent.Covers(Intent, labels.Select(label => label.Bind(module)), onlyBuild: (module, solution))))
        {
            return false;
        }
        owner = module;
        return SelectionCommitment.MatchesModule(reference: Selection, generation: Generation,
            configuration: Configuration, owner: owner, solution: solution);
    }

    internal bool IsFrozenFor(RunIntent successor, FrozenDiscovery peer) =>
        SameInvocation(successor) && Completion == ExecutionCompletion.DiscoveryInspected &&
        Outcome == ExecutionOutcome.Passed && Receipt.Finished <= successor.Created &&
        Output.Hex == peer.Digest && Intent.Discovery?.RuntimeDigest == peer.RuntimeDigest;

    internal bool IsSourceFor(RecoveredRun discovery) =>
        discovery.Intent.Discovery is { } link && Key.Value == link.BuildRun && Intent.Discovery is null && Intent.Assertion is null &&
        Launcher.Boot == discovery.Launcher.Boot && Launcher.StartTicks <= discovery.Launcher.StartTicks &&
        Receipt.Finished <= discovery.Intent.Created && Completion == ExecutionCompletion.BuildInspected &&
        Outcome == ExecutionOutcome.Passed && Output.Hex == link.RuntimeDigest && SameModule(discovery.Intent);

    internal bool IsDiscoveryFor(RunIntent assertion) =>
        assertion.Assertion is { } link && Key.Value == link.DiscoveryRun && Intent.Discovery is { Final: false } &&
        Intent.Authorization is { } authorized && authorized.Reference == link.Selection &&
        Completion == ExecutionCompletion.DiscoveryInspected &&
        Outcome == ExecutionOutcome.Passed && Output.Hex == link.DiscoveryDigest && SameModule(assertion);

    private bool SameInvocation(RunIntent other) =>
        Intent.Origin == other.Origin && Intent.Authorization == other.Authorization && Intent.Comparison == other.Comparison;

    private bool SameModule(RunIntent other) =>
        SameInvocation(other) && Intent.Profile == other.Profile &&
        (Intent.Obligations ?? []).SequenceEqual(other.Obligations ?? []) &&
        Configuration.Value == other.Configuration && Selection.ToString() == other.Selection &&
        Intent.Build is { } source && other.Build is { } requested && source.Matches(requested);
}
